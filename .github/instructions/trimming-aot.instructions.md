---
description: 'Trimming and NativeAOT are required: every change to the CommunityToolkit.Maui.Markup package and its source generator must stay fully trim-safe and NativeAOT-safe. Rules for code, MSBuild and generators, and how to check'
applyTo: '**/*.cs,**/*.csproj,**/*.props,**/*.targets,**/*.xml,**/*.yml,**/.editorconfig,**/*.globalconfig,**/.globalconfig,.github/workflows/*.yml,eng/trim-audit/**'
---

# Trimming and NativeAOT Are Required

The `CommunityToolkit.Maui.Markup` NuGet package must stay fully trim-safe and NativeAOT-safe (issue [#552](https://github.com/CommunityToolkit/Maui.Markup/issues/552)). This file is the single source of truth for contributors, coding agents and code reviewers (including Copilot). It follows `trimming-aot.instructions.md` in CommunityToolkit.Maui (CTM); only the parts that apply to Markup are here.

## The requirement

* Every change to the package keeps it trim-safe and NativeAOT-safe. Apps that publish trimmed or with `PublishAot=true` must get no warning from Markup.
* The trim, AOT and single-file analyzers run in every library build (`IsAotCompatible=true`).
* Every `IL2xxx`, `IL3xxx` and `IL4xxx` warning is an error (`WarningsAsErrors` in `Directory.Build.props`, all configurations). Never remove codes from that list.
* A guard target in `Directory.Build.targets` fails the build with `CTMTRIM001` (trim analyzer), `CTMTRIM002` (AOT analyzer) or `CTMTRIM003` (single-file analyzer) when an analyzer is off, and with `CTMTRIM004` when `IsAotCompatible` is not `true`. It selects the package project by name, not by `IsAotCompatible`, so removing that property cannot skip it. Fix the cause. Never disable or weaken the guard.
* `CommunityToolkit.Maui.Markup.csproj` sets `<TrimMode>full</TrimMode>`. Why: `Microsoft.Maui.Controls` turns the trim analyzer off in library builds unless `TrimMode` is `full` ([xamarin/xamarin-macios#21351](https://github.com/xamarin/xamarin-macios/pull/21351)). `TrimMode` only changes analysis and feature-switch defaults in a library build; none of it reaches the package, so keep the line.
* Never pass a global `-p:TrimMode=<not full>`: it overrides the project value and breaks every build that compiles the library through `ProjectReference`, such as the Sample, the unit tests or the benchmarks (`CTMTRIM001`). Package consumers are not affected.
* Never add `IL` codes to `NoWarn` or `WarningsNotAsErrors`, and never lower their severity in `.editorconfig` or `.globalconfig`.
* Never set `EnableTrimAnalyzer`, `EnableAotAnalyzer` or `EnableSingleFileAnalyzer` to `false` anywhere.

## Rules for code

Fix a warning in this order, and stop at the first step that works:

1. Remove the reflection (a direct call, a typed binding, a generic).
2. Annotate with `[DynamicallyAccessedMembers]` (DAM) so the trimmer keeps what is needed.
3. Ask a maintainer. Do not go further on your own.

Never:

* Use reflection on a type that is not annotated (`GetType().GetProperty(...)`, `Activator.CreateInstance(Type)`, `Type.GetType(string)`, `MakeGenericType`, `Enum.GetValues(Type)`).
* Add a string-path binding (`new Binding("Path")`, `SetBinding(property, "Path")`) or a new `Bind(..., string path, ...)` overload. They reflect over the source at run time. Use `BindingBase.Create(static (T s) => s.Path, ...)`, the `SetBinding` lambda overloads, or `TypedBinding`. The string-path overloads in `BindableObjectExtensions.Obsolete.cs` and `StringGesturesExtensions.cs` keep their `[RequiresUnreferencedCode]`; do not add more. This includes every member of `Binding`, such as `Binding.DoNothing`: the whole class is `[RequiresUnreferencedCode]`. `TypedBinding` handles a converter's `DoNothing` itself.
* Add `[RequiresUnreferencedCode]` or `[RequiresDynamicCode]` to a new public API.
* Add `[UnconditionalSuppressMessage]`, `[SuppressMessage]` or `#pragma warning disable` for an `IL` code without maintainer approval and proof that the code is safe (a trimmed and a NativeAOT run).
* Serialize JSON with reflection. Use `System.Text.Json` with a source-generated `JsonSerializerContext`.
* Add a line to `eng/trim-audit/allow.tsv` without maintainer approval. Each line needs a reason that names the issue or the upstream blocker. Delete it when the warning is fixed.
* Add a loose `linker.xml` under `build/`: nothing reads it. Only an embedded `ILLink.Descriptors.xml`, or a `TrimmerRootDescriptor` item from a package `.targets` file, reaches the trimmer.

Do:

* Use `Enum.GetValues<T>()` and `Enum.GetNames<T>()`, not the `Type` overloads.
* Keep the DAM annotations that MAUI APIs need. Removing one reintroduces an `IL` warning in apps.
* Generated code must be culture-invariant (`FormattableString.Invariant`, `ToLowerInvariant`). Generators run in the developer's culture; see `.github/instructions/culture.instructions.md`.

## Check locally

Run these before opening a PR that touches the library, MSBuild files or the source generator.

1. Build the library in Release (the analyzers run on every build):
   `dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Release`.
2. Pack the library and build the Sample against the package with NativeAOT (macOS, Linux) or full trimming (Windows), then gate on Markup warnings. One command does it all and prints a PASS or FAIL verdict; see [eng/trim-audit/README.md](../../eng/trim-audit/README.md):

   ```bash
   pwsh eng/trim-audit/run.ps1                                       # every platform this machine can build (macOS and Linux run the gate's own tests first)
   pwsh eng/trim-audit/run.ps1 -DryRun                               # the plan only
   pwsh eng/trim-audit/run.ps1 -Platform android -Mode full          # one platform, full trimming
   pwsh eng/trim-audit/run.ps1 -Feed <folder-with-the-nupkg>         # a package that is already packed
   ```

   Exit 0 means no Markup warning outside `allow.tsv`. `-Mode aot` is NativeAOT (`aotroot`), `-Mode full` is full trimming with all Markup code analyzed (`rootlibs`). On Windows, `-Mode aot` only reports until [dotnet/maui#39053](https://github.com/dotnet/maui/issues/39053) is fixed. Without Python 3 it stops before any build with exit 4. The internal scripts (`audit.sh`, `audit-win.ps1`) and their flags are listed in the README.

   In CI, the job summary and the `GATE-EXIT` and `AUDIT-EXIT` log lines always carry the verdict. Annotations may not appear: GitHub keeps 50 per job, and earlier steps can use them all.

   `eng/trim-audit/allow.tsv` lines are `code<TAB>member pattern (glob)<TAB>reason[<TAB>scope]`. The optional scope is a comma separated list of globs over the leg name `<platform>-<variant>` (for example `android-*,ios-aot*`); without it the line applies to every leg. A scope glob that matches no leg makes the gate fail with exit 2.
3. CI runs the same command (`pwsh eng/trim-audit/run.ps1 -Feed auto -CI`) in the `Build Library` job of `.github/workflows/dotnet-build.yml` (the job that packs the NuGet). It builds the Sample against the just-packed package, with NativeAOT (`aotroot`, iOS and Android) on the macOS leg and full trimming (`rootlibs`) on the Windows leg, and fails on any Markup warning that `eng/trim-audit/allow.tsv` does not list. Warnings of MAUI, CommunityToolkit.Maui, CommunityToolkit.Mvvm and the Sample itself are listed, never failed.

## Platform support

| Platform | Full trimming | NativeAOT |
|---|---|---|
| iOS | Supported | Supported |
| Mac Catalyst | Supported | Supported |
| Android | Supported | Experimental in .NET 11 |
| Windows | Supported | Not available: blocked in MAUI by [dotnet/maui#39053](https://github.com/dotnet/maui/issues/39053) |

Notes: NativeAOT always trims fully. The iOS simulator does not trim by default. Windows apps are not trimmed unless they set `PublishTrimmed=true`.

**Agents: if you notice that dotnet/maui#39053 is closed or fixed, tell the maintainers** (open an issue, or mention it in your PR or review). Windows NativeAOT can then be enabled in the Windows leg of the CI step, which now runs full trimming.

## Code review guidance (Copilot and humans)

Flag a change that:

* adds reflection, a string-path binding, `[RequiresUnreferencedCode]`, `[RequiresDynamicCode]` or any suppression of an `IL` warning;
* removes a `[DynamicallyAccessedMembers]` annotation that a MAUI API needs;
* disables an analyzer, removes an `IL` code from `WarningsAsErrors`, removes `TrimMode` or `IsAotCompatible`, or weakens the `CTMTRIM` guard;
* adds a line to `eng/trim-audit/allow.tsv`, puts an `IL` code in `NoWarn`, `WarningsNotAsErrors`, `.editorconfig` or `.globalconfig`, or removes or weakens the `Build Library` trim/AOT step or the gate;
* adds output from the source generator that formats with the current culture;
* adds a `Type`-based `Enum` call, or JSON without a source-generated context.
