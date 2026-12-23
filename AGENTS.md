# Agent instructions

This is the .NET MAUI Community Toolkit Markup library (a sibling of [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui), "CTM"): one NuGet package (`CommunityToolkit.Maui.Markup`) of C# fluent extension methods for building .NET MAUI UIs in code, with no XAML. It lives in `src/`, next to its source generators (`CommunityToolkit.Maui.Markup.SourceGenerators`, which ships in the package, and `.SourceGenerators.Internal`, which runs only on Markup's own build), its analyzer and code fixes (`CommunityToolkit.Maui.Markup.Analyzers`, `.Analyzers.CodeFixes`), unit tests (`CommunityToolkit.Maui.Markup.UnitTests`, `.SourceGenerators.UnitTests` and `.Analyzers.UnitTests`) and benchmarks. A sample app is in `samples/`. There are no device tests, platform handlers, Camera or MediaElement here.

## Keep the guidance in sync with CommunityToolkit.Maui

* These guidance files (`AGENTS.md`, `CLAUDE.md`, `CONTRIBUTING.md`, `.editorconfig`, `.github/copilot-instructions.md`, `.github/instructions/*`, `.github/prompts/*`, the PR template and the issue forms) must always stay in sync with [CommunityToolkit.Maui's](https://github.com/CommunityToolkit/Maui). CTM is the source and is usually ahead.
* Before you change one, compare it with CTM's `main` and pull in what changed there. Keep CTM's structure and wording where it applies, so later syncs are small diffs.
* A rule you add here must also be added to CTM, unless it is specific to Markup's C# extension methods ("Markup API conventions" below).
* The same goes for the Claude rules: [CLAUDE.md](CLAUDE.md) and each maintainer's local Claude memory and rules for this repo follow CTM's. Markup-only additions go back to CTM unless they are Markup-specific.

## Build and test

* Solution: `src/CommunityToolkit.Maui.Markup.slnx`. Pinned SDK: `global.json`.
* Build the library: `dotnet build src/CommunityToolkit.Maui.Markup/CommunityToolkit.Maui.Markup.csproj -c Release`
* Unit tests: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests` (NUnit on the Microsoft Testing Platform, as CI runs them; `dotnet test` doesn't work here). For code that touches strings, numbers or cultures also run them under Turkish: `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8 dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests`. There is no CLI culture switch; inside a test use NUnit `[SetCulture("tr-TR")]` and `[SetUICulture("tr-TR")]`.
* Generator tests: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests`, and the same command under `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8`. CI runs all three test projects.
* Analyzer and code fix tests: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.Analyzers.UnitTests` (NUnit and `Microsoft.CodeAnalysis.Testing`; under Turkish, set `LANG` and `LC_ALL` as above). Run them when you change an analyzer, its code fix or the typed `Bind` overloads, and when you add or change a Markup method.
* Code coverage: run the unit tests in Release with `--coverage --coverage-output-format cobertura --coverage-output "$PWD/artifacts/coverage/ut.cobertura.xml"`, and the generator and analyzer tests the same way with `--project src/CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests` and `ut-generators.cobertura.xml`, and `--project src/CommunityToolkit.Maui.Markup.Analyzers.UnitTests` and `ut-analyzers.cobertura.xml`, then `pwsh eng/coverage-report.ps1 -Report artifacts/coverage` writes `artifacts/coverage-report/summary.md` and `artifacts/coverage-report/report/index.html`. CI's `Code Coverage` job publishes the same report (job summary and the `code-coverage-report` artifact).
* Format: `dotnet format samples/CommunityToolkit.Maui.Markup.Sample.slnx --exclude-diagnostics CS0612 CS0618 CS0672 CS1062 CS1064`. Without the exclusions, `dotnet format` adds `[Obsolete]` to every member that uses or overrides an obsolete API.

## Trimming and NativeAOT are required

Every change to `CommunityToolkit.Maui.Markup` must keep it fully trim-safe and NativeAOT-safe. The trim, AOT and single-file analyzers run in every library build (`IsAotCompatible` and `TrimMode=full`), every `IL2xxx`, `IL3xxx` and `IL4xxx` warning is an error, and a guard fails the build with `CTMTRIM001-004` if an analyzer is ever off or `IsAotCompatible` is not `true`. Do not use reflection on unannotated types or string-path bindings, and do not add `[RequiresUnreferencedCode]`, `[RequiresDynamicCode]` or trim or AOT (`IL`) warning suppressions. Use expression-based (typed) bindings. Read [.github/instructions/trimming-aot.instructions.md](.github/instructions/trimming-aot.instructions.md) before changing code, and check your change with `pwsh eng/trim-audit/run.ps1` (packs the library, builds the Sample with NativeAOT or full trimming and prints PASS or FAIL).

## Markup API conventions

Specific to this library's extension methods; they stay here and do not go back to CTM.

* **MCTM003 and MCTM007.** Both analyzers have to know which property a method sets. A method that isn't named after the one property it sets needs a line in `MarkupMethodProperties`: see [CONTRIBUTING.md](CONTRIBUTING.md#communitytoolkitmauimarkupanalyzers-and-communitytoolkitmauimarkupanalyzerscodefixes).
* **Fluent and generic.** An extension method sets one thing and returns the same object, typed as the caller's type, so calls chain without losing it: `public static TBindable FontSize<TBindable>(this TBindable fontElement, double size) where TBindable : BindableObject, ITextStyle`. A non-generic return type is only for a type that can't share a constraint (`Span`, `SearchHandler`), as a separate overload.
* **Extend the most general type.** Constrain to the most general interface or base type that every control with the property shares (`ITextStyle`, `IText`, `Element`, `BindableObject`) instead of writing one method per control. Check the existing constraint before adding a method for a single control.
* **Name the property, not the action.** No `Set` or `With` prefix: `Text`, `FontSize`, `Bold`, `Row`, `Bind`, `TextCenter`. One method per property, plus overloads for common combinations (`Text(text, textColor)`).
* **Typed bindings.** `Bind` and `BindCommand` take an `Expression<Func<TBindingContext, TSource>>` getter, or a `Func` getter plus `handlers` that name the properties to watch, so the expression getter is compile-checked. They build .NET MAUI's `TypedBinding<TSource, TProperty>` in `SetTypedBinding`. Each `handlers` entry names one property to watch and returns the object that owns it: one entry per level of a nested path. The multi-bind methods take `BindingBase` arguments plus `Func` converters. The string-path overloads in `BindableObjectExtensions.Obsolete.cs` and `StringGesturesExtensions.cs` carry `[RequiresUnreferencedCode]`, not `[Obsolete]`: do not add more, and do not call them from new code. The analyzer for MCTM001 and MCTM002 reads the typed overloads' `getter`, `source`, `parameterGetter` and `parameterSource` parameters and their `TBindingContext`, `TCommandBindingContext` and `TParameterBindingContext` type parameters by name: keep them, or update the analyzer (a test fails when one changes).
* **Collections as spans.** Methods that add items take `params ReadOnlySpan<T>` (`Effects`, `FormattedText`).
* **Return the same instance.** Return the object you were given. Hand-written methods don't null-check the object they extend. Delegate arguments they store or call get `ArgumentNullException.ThrowIfNull` (`Invoke`, `Bind`, `BindCommand`), or go to a MAUI constructor that throws (`TapGesture`, `ItemTemplate`), and the generated text-alignment methods also check the control. A setter that is hand-written because its value must not be null checks that value too (`RowDefinitions` with a collection or text).
* **XML docs on every public member.** `CS1591` and the other XML-doc warnings are errors in `Directory.Build.props`. Include `typeparam`, `param` and `returns`.
* **Generated setters.** A setter for one MAUI property is not hand-written. Add an `[assembly: MarkupSetter(...)]` row to `MarkupSetters.cs` (for every property of a type, `[assembly: GenerateMarkupExtensions(typeof(...))]`); the build generates the method and its XML docs. Combined setters, value shortcuts and setters that extend an interface stay hand-written. So does a setter whose parameter must not be null although .NET MAUI's property has no nullable annotation, such as `RowDefinitions` on `Grid`: MAUI ignores a null collection and keeps the old rows, and the generated parameter would be nullable.
  * Method, receiver and parameter names are public API. Set them on the row where they differ from the property's, and never change them after they ship.
  * A hand-written class that gets generated methods is `partial`.
  * After you add a row, add a call for each new method to the generator tests' `Snapshots/CallShapes.txt` and update `GeneratedMethodTests`: the method counts and, when the row needs them, a derived class in `CreateElement` for a new control type, a value in `CreateNewValue` for a new parameter type, and an entry in `renamedProperties` for a method that isn't named after its property.
* **Generated text alignment.** The methods for MAUI's controls are public in the DLL: `TextStart`, `TextEnd`, `TextTop`, `TextBottom`, `TextCenter`, `TextCenterHorizontal`, `TextCenterVertical` and `TextJustify` in `<Type>Extensions`, and `TextLeft` and `TextRight` in `<Type>TextAlignmentExtensions`, which exists only in the `CommunityToolkit.Maui.Markup.LeftToRight` and `.RightToLeft` namespaces, with opposite mappings, like `ViewExtensions`' `Left` and `Right`. To change them, edit `TextAlignmentEmitter`.
  * For the 9.0.0 class names (`TextAlignmentExtensions_Label`, ...) an app gets `[Obsolete]` forwarders only when its code names one; they are not extension methods.
  * For each app class that implements `ITextAlignment` directly, the packed generator emits `TextAlignmentExtensions_<ClassName>`, `public` when other assemblies can see the app class and `internal` otherwise. App classes with the same simple name each get a class named after their full name (`TextAlignmentExtensions_Demo_Lists_Badge`). It never emits for a subclass of such a class, nor for a class that generated code can't use: private, protected, file-local, or nested in a generic class. It leaves out the methods for an alignment property that has no setter generated code can use. For an unsealed generic class such as `Box<T>`, each method also has a version that takes and returns `Box<T>`, so calls need no type arguments.
  * Both generators run in the developer's culture, so everything they emit is invariant. Do not hand-write these methods.
* **Tests.** Every new method has a unit test in `src/CommunityToolkit.Maui.Markup.UnitTests` that checks the property is set with `TestPropertiesSet` (`BaseMarkupTestFixture`), plus a `SupportDerivedFrom<Control>` test that chains the calls on a subclass. `GeneratedMethodTests` covers the generated setters.
* **Call binding.** Every new public Markup method needs a call in the generator tests' `Snapshots/CallShapes.txt`, or `CallShapes_CoverEveryPublicMethod` fails. `UPDATE_MARKUP_SNAPSHOTS=1` rewrites the snapshots; review the diff before committing it.

## Mark OS-version limits with [SupportedOSPlatform]

When a feature needs a newer OS version than the library's minimum for that platform, mark every public way in with `[SupportedOSPlatform("<platform><version>")]`. The library targets only `net11.0`, so there is no `#if`. A `[SupportedOSPlatform]` list makes the API unsupported on every platform it does not name, so also name every other platform it supports, without a version (`ios`, `maccatalyst`, `windows`). Keep the runtime check and its documented failure, document the minimum in the XML docs, and add no CA1416 suppressions. Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#mark-os-version-limits-with-supportedosplatform).

## Naming

* A name explains itself: a developer understands what it is or does from the name alone, without reading its code or XML docs. In public API, read each new name as an app developer sees it in IntelliSense: expose one fact, not two members whose values always go together (`State`, not `OldIsExpanded` + `NewIsExpanded`), use an `enum` when a `bool` reads well for only one of its values (`LoadState.Failed`, not `IsLoaded == false`), and name pairs the same way (`ExpandingLength`/`CollapsingLength`).
* Methods, `Action`s and `Func`s are verbs that say the action and the result: `GetOrCreate`, not `For`. Past tense is only for events. A method that handles an event keeps the .NET `On<EventName>` form (`OnRegexPropertyChanged`); a callback parameter is a verb (`handleFrame`). Markup's fluent extension methods are the exception: they are named for the property they set ("Markup API conventions").
* Name every delegate for what calling it does, wherever it is stored, even in a field, property or local: `runTest`, `getExpectedHeight`, not `test`, `height`. One that returns a `bool` asks a question: `isRowExpanded(index)`, not `rowsAreOpen`.
* A method that returns a `bool` to say whether it succeeded starts with `Try` and returns any other result through a `[NotNullWhen(true)] out` parameter. A method that only answers a question, such as `IsLatest`, is not a `Try` method. Exception: an async `Try<Verb>Async` method can't have an `out` parameter. It returns `Task<<Success>Or<Failure>>`, a union such as `PopupResultOrException`, instead of `bool` + `out`. It never throws for the operation's own failures, and it still throws `ArgumentNullException` (at the call) for invalid arguments.
* Properties, fields and locals are nouns; a `bool` is a question (`DidAnimationComplete`). A `Task` ends with `Task` and a `TaskCompletionSource` with `Source` (`peakReachedTask`, `animationEndedSource`).
* A union (C# 15) is named like any other type: a noun for what its cases share (`Pet`), never a `Union` suffix. For a result and its failure where the success case has the concept's name, use `<Success>Or<Failure>` (`PopupResultOrException`). Never start a type name with `Try`. `Try` is reserved for methods: Try-Parse methods, and async Try methods that return a result-or-failure union.
* A test method's name states the behavior it checks and the result it expects (`Bold_DerivedLabel_SetsFontAttributes`).
* Apply this to code you add or change. Don't rename code you aren't otherwise changing. Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#naming-conventions).

## Code style

* Never use the empty property pattern `is { }` to check for a non-null value, also not nested (`{ Parent: { } parent }`). Use a type pattern with the expression's exact type (`someColor is Color color`), or `is not null` when nothing is bound. Full rules: [.github/instructions/codestyle.instructions.md](.github/instructions/codestyle.instructions.md).
* Await every `Task` and `ValueTask`, so that no task can fault without anyone knowing. Never discard one (`_ = Task.Run(...)`) or pass an `async` lambda where an `Action` is expected. Returning a task, or keeping it in a local and awaiting it later, is fine; from code that can't await, use `SafeFireAndForget`, in library code with a handler that takes `Exception`. Full rules, with the few exceptions: [CONTRIBUTING.md](CONTRIBUTING.md#await-every-task-and-valuetask).
* Keep view hierarchies flat. Never add a layout or `ContentView` level only to wrap a view, for example to clip, animate or pad it: every level adds its own measure and arrange to each layout pass, which costs most in lists. Use the view or layout that is already there (its own properties, Grid rows, a custom `ILayoutManager`). Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#keep-view-hierarchies-flat).
* Comments say why, never what. Name things well, or extract a method, instead.
* Use `Ordinal` or `Invariant` casing, comparison and formatting for machine strings, and test Turkish (`tr-TR`). Full rules: [.github/instructions/culture.instructions.md](.github/instructions/culture.instructions.md).

## Realistic scenarios

* Fix, test and review the flows real apps hit. A far-fetched edge case is never a blocker: report it at most once, as Low and optional, and never ask for guards stacked on guards. Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#focus-on-what-real-apps-do).

## Tests

* Every test method is split into three parts marked with the comments `// Arrange`, `// Act` and `// Assert`, in that order. With nothing to arrange, still mark `// Act` and `// Assert`; when acting and asserting interleave, label each step (`// Act`, `// Assert`, `// Act`, `// Assert`). A step with its own setup starts with `// Arrange`; an act that runs inside the assertion (`Assert.Throws`) is marked `// Act & Assert`. Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#added-features-should-have-tests-a-sample-and-documentation).

## Pull requests

* **Title.** The PR title becomes the squash-merge commit message and the PR's line in the release notes. It must say what the PR actually changes, starting with a verb (`Add Typed Binding Overloads for SearchHandler`), not repeat the bug report. When a PR's scope changes, update its title and description with it. When you review a PR, flag a title that doesn't describe the diff. Full rules: [CONTRIBUTING.md](CONTRIBUTING.md#pr-titles-say-what-the-pr-does).
* **Linked issues.** Scan the open issues and list every one the PR fixes as a `- Fixes #N` line in the PR template's issue section, so GitHub closes it on merge. A partial fix gets `Related to #N`, with no closing keyword.
* **Documentation.** Every PR that changes public API or behavior gets a PR in [MicrosoftDocs/CommunityToolkit](https://github.com/MicrosoftDocs/CommunityToolkit) (pages under `docs/maui/markup/`), opened as a draft and kept draft until the release ships. Check the PR template's documentation line and link the docs PR. Update the docs PR when the API changes. Docs: https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/markup
* **Breaking changes.** A PR that breaks the public API gets the `breaking change` label and ships only in a new major version of the library. A PR that changes only behavior may need the label too: a maintainer decides, based on the impact on existing apps and on whether it is a bug fix that only affects apps that used the library incorrectly. Both kinds of PR have a "Breaking changes and release notes" section in their body that says what changes, who is affected and how to migrate.
* **`[Obsolete]`.** An obsolete API names its replacement and says in the `[Obsolete]` message that it will be removed in the next .NET major release. Obsolete APIs are removed only in the .NET major upgrade, with their tests, sample usage and docs mentions, and listed under breaking changes. Never in a minor or patch release.

## Releases

* To publish a release or write release notes, use the `maui-toolkit-release` skill in [.claude/skills/maui-toolkit-release/](.claude/skills/maui-toolkit-release/SKILL.md). The team process, with every repo-specific rule, is in [.github/release-profile.md](.github/release-profile.md). Never create a release, post or comment without the releasing maintainer's go-ahead.

## Proposals

* A new feature or API change starts as a Discussion; once it's approved, open a Proposal issue with the form `.github/ISSUE_TEMPLATE/open-a-new-feature-proposal.yml`. Use its exact field headings, in order, and meet every required field and checkbox. The form sets the `new` and `proposal` labels and adds the issue to the [CommunityToolkit project 15](https://github.com/orgs/CommunityToolkit/projects/15); check both.
* Blank issues are off. `gh issue create` skips the form, so a CLI-filed issue must still use the form's exact field headings in order, pass the form's labels (`--label new,proposal`), start the title with `[Proposal] `, and be added to project 15 (`gh project item-add 15 --owner CommunityToolkit --url <issue>`). Bugs use `bug_report_template.yml`.
* Open a PR only after the Proposal is championed and approved (README, Submitting a New Feature). Link the Proposal with `Fixes #N`.

## Instructions

* [.github/copilot-instructions.md](.github/copilot-instructions.md): general rules for contributors and agents
* [.github/instructions/trimming-aot.instructions.md](.github/instructions/trimming-aot.instructions.md): trimming and NativeAOT
* [.github/instructions/codestyle.instructions.md](.github/instructions/codestyle.instructions.md): C# style
* [.github/instructions/async.instructions.md](.github/instructions/async.instructions.md): asynchronous code
* [.github/instructions/culture.instructions.md](.github/instructions/culture.instructions.md): culture-safe code and Turkish tests
* [.github/instructions/mobile-memory-leaks.instructions.md](.github/instructions/mobile-memory-leaks.instructions.md): memory leaks on mobile
* [CONTRIBUTING.md](CONTRIBUTING.md): contribution process
