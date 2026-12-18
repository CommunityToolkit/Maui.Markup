---
description: 'Trimming and NativeAOT are required: every change to the CommunityToolkit.Maui.Markup package and its source generator must stay trim-safe and NativeAOT-safe. Rules for code and MSBuild, and how to check'
applyTo: '**/*.cs,**/*.csproj,**/*.props,**/*.targets,**/.editorconfig,**/*.globalconfig,**/.globalconfig,.github/workflows/*.yml'
---

# Trimming and NativeAOT Are Required

The `CommunityToolkit.Maui.Markup` NuGet package must stay trim-safe and NativeAOT-safe. This file is the single source of truth for contributors, coding agents and code reviewers (including Copilot). It follows `trimming-aot.instructions.md` in CommunityToolkit.Maui (CTM); only the parts that apply to Markup are here.

## The requirement

* Every change to the package keeps it trim-safe and NativeAOT-safe. Apps that publish trimmed or with `PublishAot=true` must get no warning from Markup's typed API.
* `CommunityToolkit.Maui.Markup.csproj` sets `<IsAotCompatible>true</IsAotCompatible>`, which turns on the AOT and single-file analyzers; the trim analyzer also needs `TrimMode=full` (next bullet). Never remove it.
* The .NET MAUI build targets turn the trim analyzer off in a library build unless `TrimMode` is `full` (CTM sets `<TrimMode>full</TrimMode>` for this reason). Markup's csproj doesn't set it yet, so today's build runs no trim analysis. `-p:TrimMode=full` shows 12 errors (IL2026 in `TypedBindingsExtensions.Handlers.cs`: every typed `Bind` and `BindCommand` overload ends in `SetTypedBinding`, which builds a string-path `Binding` and uses `Binding.DoNothing`; IL2112 in `StringGesturesExtensions.cs`) that are still to be fixed. Until then, check a change with `dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Release -p:TrimMode=full` and add no new IL error.
* Every `IL2xxx` and `IL3xxx` warning is an error (`WarningsAsErrors` in `Directory.Build.props`). Never remove codes from that list.
* Never add `IL` codes to `NoWarn` or `WarningsNotAsErrors`, and never lower their severity in `.editorconfig` or `.globalconfig`.
* Never set `EnableTrimAnalyzer`, `EnableAotAnalyzer` or `EnableSingleFileAnalyzer` to `false`.

## Rules for code

Fix a warning in this order, and stop at the first step that works:

1. Remove the reflection (a direct call, a typed binding, a generic).
2. Annotate with `[DynamicallyAccessedMembers]` (DAM) so the trimmer keeps what is needed.
3. Ask a maintainer. Do not go further on your own.

Never:

* Use reflection on a type that is not annotated (`GetType().GetProperty(...)`, `Activator.CreateInstance(Type)`, `Type.GetType(string)`, `MakeGenericType`, `Enum.GetValues(Type)`).
* Add a string-path binding (`new Binding("Path")`, `SetBinding(property, "Path")`) or a new `Bind(..., string path, ...)` overload. They reflect over the source at run time. Use `BindingBase.Create(static (T s) => s.Path, ...)` or the `SetBinding` lambda overloads. Don't copy `SetTypedBinding`: the typed `Bind` and `BindCommand` overloads still build a string-path `Binding` inside, which is one of the open IL2026 errors. The string-path overloads in `BindableObjectExtensions.Obsolete.cs` and `StringGesturesExtensions.cs` keep their `[RequiresUnreferencedCode]`; do not add more.
* Add `[RequiresUnreferencedCode]` or `[RequiresDynamicCode]` to a new public API.
* Add `[UnconditionalSuppressMessage]`, `[SuppressMessage]` or `#pragma warning disable` for an `IL` code without maintainer approval and proof that the code is safe (a trimmed and a NativeAOT run).
* Serialize JSON with reflection. Use `System.Text.Json` with a source-generated `JsonSerializerContext`.

Do:

* Use `Enum.GetValues<T>()` and `Enum.GetNames<T>()`, not the `Type` overloads.
* Keep the DAM annotations that MAUI APIs need. Removing one reintroduces an `IL` warning in apps.
* Generated code must be culture-invariant (`FormattableString.Invariant`, `ToLowerInvariant`). Generators run in the developer's culture; see `.github/instructions/culture.instructions.md`.

## Check locally

Build the library in Release. The AOT and single-file analyzers run on every build; the trim analyzer runs only with `TrimMode=full`:

```bash
dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Release -p:TrimMode=full
```

Markup has no `eng/trim-audit` gate and no build guard that fails when an analyzer is off yet. Publishing the Sample trimmed or with NativeAOT is the stronger check: do it when a change adds generics, expression trees or anything that reflects.

## Code review guidance (Copilot and humans)

Flag a change that:

* adds reflection, a string-path binding, `[RequiresUnreferencedCode]`, `[RequiresDynamicCode]` or any suppression of an `IL` warning;
* removes a `[DynamicallyAccessedMembers]` annotation that a MAUI API needs;
* disables an analyzer, removes an `IL` code from `WarningsAsErrors`, or removes `IsAotCompatible`;
* puts an `IL` code in `NoWarn`, `WarningsNotAsErrors`, `.editorconfig` or `.globalconfig`;
* adds output from the source generator that formats with the current culture;
* adds a `Type`-based `Enum` call, or JSON without a source-generated context.
