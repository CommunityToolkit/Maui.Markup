# Accepts the public API changes that the build reports. The RS0016 code fix can't do it, because it doesn't see source-generated members.
# After a release, -ShippedVersion moves the accepted lines to PublicAPI.Shipped.txt and makes that release the package validation baseline.
param([string] $ShippedVersion)

$ErrorActionPreference = 'Stop'
$projectDirectory = Join-Path $PSScriptRoot '../src/CommunityToolkit.Maui.Markup'
$projectPath = Join-Path $projectDirectory 'CommunityToolkit.Maui.Markup.csproj'
$shippedPath = Join-Path $projectDirectory 'PublicAPI.Shipped.txt'
$unshippedPath = Join-Path $projectDirectory 'PublicAPI.Unshipped.txt'
$nullableHeader = '#nullable enable'
$removedPrefix = '*REMOVED*'

function Read-ApiLines([string] $path)
{
	$lines = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
	Get-Content $path | Where-Object { $_ -and $_ -ne $nullableHeader } | ForEach-Object { [void] $lines.Add($_) }
	return , $lines
}

function Write-ApiLines([string] $path, [Collections.Generic.HashSet[string]] $lines)
{
	$sortedLines = [string[]] $lines
	[Array]::Sort($sortedLines, [StringComparer]::Ordinal)
	[IO.File]::WriteAllLines($path, [string[]] (@($nullableHeader) + $sortedLines))
}

$shipped = Read-ApiLines $shippedPath
$unshipped = Read-ApiLines $unshippedPath

if ($ShippedVersion)
{
	$projectBytes = [IO.File]::ReadAllBytes($projectPath)
	$project = [IO.File]::ReadAllText($projectPath)
	$baseline = '<PackageValidationBaselineVersion>[^<]*</PackageValidationBaselineVersion>'
	if ($project -notmatch $baseline)
	{
		throw "PackageValidationBaselineVersion isn't in $projectPath."
	}

	foreach ($line in $unshipped)
	{
		if ($line.StartsWith($removedPrefix, [StringComparison]::Ordinal))
		{
			[void] $shipped.Remove($line.Substring($removedPrefix.Length))
		}
		else
		{
			[void] $shipped.Add($line)
		}
	}

	$unshipped.Clear()
	Write-ApiLines $shippedPath $shipped
	Write-ApiLines $unshippedPath $unshipped

	# Writing without the byte order mark that the file has would change its first line too
	$hasByteOrderMark = $projectBytes.Length -ge 3 -and $projectBytes[0] -eq 0xEF -and $projectBytes[1] -eq 0xBB -and $projectBytes[2] -eq 0xBF
	$updatedProject = $project -replace $baseline, "<PackageValidationBaselineVersion>$ShippedVersion</PackageValidationBaselineVersion>"
	[IO.File]::WriteAllText($projectPath, $updatedProject, [Text.UTF8Encoding]::new($hasByteOrderMark))

	Write-Host "Every accepted line is now shipped, and the package validation baseline is $ShippedVersion."
	return
}

# The build output is only parseable in one language and without the terminal logger
$previousLanguage = $env:DOTNET_CLI_UI_LANGUAGE
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
try
{
	$buildOutput = dotnet build $projectPath -c Release --no-incremental -tl:off
	$buildExitCode = $LASTEXITCODE
}
finally
{
	$env:DOTNET_CLI_UI_LANGUAGE = $previousLanguage
}

function Find-Symbols([string] $pattern)
{
	return @($buildOutput | Select-String $pattern | ForEach-Object { $_.Matches[0].Groups[1].Value } | Select-Object -Unique)
}

$missing = Find-Symbols "RS0016: Symbol '(.+)' is not part of the declared public API"
$deleted = Find-Symbols "RS0017: Symbol '(.+)' is part of the declared API"
$restored = Find-Symbols "RS0050: Symbol '(.+)' is marked as removed"

$otherErrors = @($buildOutput | Select-String ': error (?!(RS0016|RS0017|RS0050):)')
if ($otherErrors -or ($buildExitCode -ne 0 -and -not ($missing -or $deleted -or $restored)))
{
	$buildOutput | Write-Host
	throw 'The build has errors that this script does not handle. No API line was changed.'
}

foreach ($symbol in $missing)
{
	[void] $unshipped.Add($symbol)
}

foreach ($symbol in $deleted)
{
	# A method that never shipped has nothing to record as removed
	if (-not $unshipped.Remove($symbol))
	{
		[void] $unshipped.Add($removedPrefix + $symbol)
	}
}

foreach ($symbol in $restored)
{
	[void] $unshipped.Remove($removedPrefix + $symbol)
}

Write-ApiLines $unshippedPath $unshipped
Write-Host "Added $($missing.Count), removed $($deleted.Count) and restored $($restored.Count) API lines. Review the diff of $unshippedPath."
