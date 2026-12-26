<#
.SYNOPSIS
    Formats the repository with dotnet format and puts type members in order, without letting it add [Obsolete] attributes.

.DESCRIPTION
    Runs 'dotnet format' on the samples solution, which includes every project in this repository.

    CS0612, CS0618, CS0672, CS1062 and CS1064 are excluded because, for these compiler warnings, dotnet format applies
    Roslyn's "Add [Obsolete]" code fix: it adds the [Obsolete] attribute to every member that uses (CS0612, CS0618,
    CS1062, CS1064) or overrides (CS0672) an obsolete API (https://github.com/dotnet/format/issues/1230). The exclusion
    only affects dotnet format; the compiler still reports these warnings when building.

    It then puts members in order with StyleCop's SA1201, SA1202, SA1204 and SA1214. StyleCop is referenced only while
    this script runs (eng/member-order.props), and the projects are restored without it at the end. StyleCop's code fix
    moves about one member of a type at a time, so the script repeats it until nothing changes. A pass must only move lines:
    a file in which it adds or removes one (dotnet format can duplicate a member of a file that several target frameworks
    compile) goes back to how it was before that pass, with a warning. The code fix can't move a
    member past a preprocessor directive such as #if or #pragma, so -Verify keeps reporting those members.

    The daily format workflow (.github/workflows/dotnet-format-daily.yml) runs this script and opens a pull request with
    the result. Running it yourself is optional.

.PARAMETER Target
    The solution or project to format. Defaults to samples/CommunityToolkit.Maui.Markup.Sample.slnx.

.PARAMETER Verify
    Changes nothing and fails when a file needs formatting or its members are out of order (dotnet format
    --verify-no-changes).

.EXAMPLE
    pwsh eng/format.ps1

.EXAMPLE
    pwsh eng/format.ps1 -Verify

.EXAMPLE
    pwsh eng/format.ps1 -Target src/CommunityToolkit.Maui/CommunityToolkit.Maui.csproj --verbosity diagnostic
    Arguments the script does not know go to dotnet format unchanged.
#>
[CmdletBinding()]
param(
    [string] $Target = (Join-Path $PSScriptRoot '..' 'samples' 'CommunityToolkit.Maui.Markup.Sample.slnx'),
    [switch] $Verify,
    [Parameter(ValueFromRemainingArguments)] [string[]] $FormatArguments = @()
)

$ErrorActionPreference = 'Stop'

$excludedDiagnostics = @('CS0612', 'CS0618', 'CS0672', 'CS1062', 'CS1064')
$memberOrderDiagnostics = @('SA1201', 'SA1202', 'SA1204', 'SA1214')
# Each pass moves about one member of each type, so a type far out of order needs many passes.
$maximumOrderPasses = 200
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

function Invoke-DotNet([string[]] $Arguments, [string[]] $IncludedFiles) {
    if ($IncludedFiles) {
        # The file names go through standard input because a long list doesn't fit on a Windows command line.
        Write-Host "dotnet $($Arguments -join ' ') --include - ($($IncludedFiles.Count) files)"
        $IncludedFiles | & dotnet @Arguments --include - | Out-Host
    }
    else {
        Write-Host "dotnet $($Arguments -join ' ')"
        & dotnet @Arguments | Out-Host
    }

    return $LASTEXITCODE
}

function Get-SourceFileHashes {
    $paths = (git -C $repositoryRoot ls-files -z --cached --others --exclude-standard -- '*.cs') -split "`0"
    if ($LASTEXITCODE -ne 0) {
        throw "git ls-files failed in $repositoryRoot."
    }

    $hashes = @{}
    foreach ($path in $paths) {
        $fullPath = Join-Path $repositoryRoot $path
        if ($path -and (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
            $hashes[$path] = (Get-FileHash -LiteralPath $fullPath).Hash
        }
    }

    return $hashes
}

function Get-SortedLines([byte[]] $Content) {
    $text = [System.Text.Encoding]::UTF8.GetString($Content).Replace([string][char]0xFEFF, '')
    $lines = [string[]] @($text.Split("`n").Trim() | Where-Object { $_ })
    [System.Array]::Sort($lines, [System.StringComparer]::Ordinal)
    return $lines -join "`n"
}

# The order passes choose their own rules, and after the first pass their own files.
function Remove-Option([string[]] $Arguments, [string[]] $Options) {
    $isRemoving = $false
    foreach ($argument in $Arguments) {
        if ($argument.StartsWith('-')) {
            $isRemoving = ($argument -split '=')[0] -in $Options
        }

        if (-not $isRemoving) {
            $argument
        }
    }
}

$Target = (Resolve-Path -LiteralPath $Target).Path

# Homebrew's pwsh points DOTNET_ROOT at Homebrew's own .NET. With another 'dotnet' on the PATH, dotnet format then loads no
# references and silently skips most of its fixes.
$dotnetCommand = Get-Item -LiteralPath (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
$dotnetFolder = ($dotnetCommand.ResolveLinkTarget($true) ?? $dotnetCommand).DirectoryName
if ($env:DOTNET_ROOT -and (Test-Path (Join-Path $dotnetFolder 'sdk'))) {
    $env:DOTNET_ROOT = $dotnetFolder
}

$arguments = @('format', $Target, '--exclude-diagnostics') + $excludedDiagnostics
if ($Verify) {
    $arguments += '--verify-no-changes'
}
$arguments += $FormatArguments

$formatExitCode = Invoke-DotNet $arguments
# -Verify goes on to check the member order, so that one run reports both.
if ($formatExitCode -ne 0 -and -not $Verify) {
    exit $formatExitCode
}

$orderArguments = @('format', 'analyzers', $Target, '--no-restore', '--diagnostics') + $memberOrderDiagnostics
if ($Verify) {
    $orderArguments += '--verify-no-changes'
}
$firstPassArguments = @(Remove-Option $FormatArguments '--diagnostics', '--no-restore')
$laterPassArguments = @(Remove-Option $firstPassArguments '--include')

$previousCustomProps = $env:CustomAfterDirectoryBuildProps
try {
    $env:CustomAfterDirectoryBuildProps = Join-Path $PSScriptRoot 'member-order.props'

    $exitCode = Invoke-DotNet @('restore', $Target)

    # Null means every file; each later pass only needs the files that the pass before it changed.
    $filesToOrder = $null
    $orderedFiles = @()
    for ($pass = 1; $exitCode -eq 0; $pass++) {
        if ($pass -gt $maximumOrderPasses) {
            throw "Members are still moving after $maximumOrderPasses passes, in:`n$($filesToOrder -join "`n")"
        }

        Write-Host "Member order pass $pass"
        $hashesBeforePass = Get-SourceFileHashes
        $contentsBeforePass = @{}
        foreach ($path in $hashesBeforePass.Keys) {
            $contentsBeforePass[$path] = [System.IO.File]::ReadAllBytes((Join-Path $repositoryRoot $path))
        }

        $passArguments = if ($pass -eq 1) { $firstPassArguments } else { $laterPassArguments }
        $exitCode = Invoke-DotNet ($orderArguments + $passArguments) $filesToOrder

        $hashesAfterPass = Get-SourceFileHashes
        $changedFiles = @($hashesAfterPass.Keys | Where-Object { $hashesAfterPass[$_] -ne $hashesBeforePass[$_] } | Sort-Object)
        $filesToOrder = @(foreach ($path in $changedFiles) {
            $fullPath = Join-Path $repositoryRoot $path
            $linesAfterPass = Get-SortedLines ([System.IO.File]::ReadAllBytes($fullPath))
            if ([string]::Equals((Get-SortedLines $contentsBeforePass[$path]), $linesAfterPass, [System.StringComparison]::Ordinal)) {
                $path
            }
            else {
                [System.IO.File]::WriteAllBytes($fullPath, $contentsBeforePass[$path])
                Write-Warning "Not reordered, because the code fix added or removed lines: $path"
            }
        })
        $orderedFiles += $filesToOrder
        if ($filesToOrder.Count -eq 0) {
            break
        }
    }

    # A moved member can leave a newline at the end of a file that .editorconfig doesn't want there.
    if ($exitCode -eq 0 -and $orderedFiles) {
        $exitCode = Invoke-DotNet @('format', 'whitespace', $Target, '--no-restore') @($orderedFiles | Sort-Object -Unique)
    }
}
finally {
    $env:CustomAfterDirectoryBuildProps = $previousCustomProps
    $restoreExitCode = Invoke-DotNet @('restore', $Target)
}

$failures = @($formatExitCode, $exitCode, $restoreExitCode) -ne 0
exit ($failures ? $failures[0] : 0)
