# Overview
This document provides guidelines for using GitHub Copilot to contribute to the .NET MAUI Community Toolkit Markup library (C# fluent extension methods for building .NET MAUI UIs in C#). It includes instructions on setting up your environment, writing code, and following best practices specific to .NET MAUI.

## Prerequisites
1.	Install the latest stable [.NET SDK](https://dotnet.microsoft.com/en-us/download).
2.	Install .NET MAUI workloads (we recommend using Visual Studio installer).

## Setting Up GitHub Copilot
1.	Ensure you have GitHub Copilot installed and enabled in Visual Studio.
2.	Familiarize yourself with the basic usage of GitHub Copilot by reviewing the [official documentation](https://docs.github.com/en/copilot).

## Writing Code with GitHub Copilot
### General Guidelines
* Use GitHub Copilot to assist with code completion, documentation, and generating boilerplate code.
* Always review and test the code suggested by GitHub Copilot to ensure it meets the project's standards and requirements.
* When reviewing a pull request, don't comment on member order or formatting: the nightly formatting bot fixes them. They never block a pull request or cost another review round.

### Specific to .NET MAUI
* Ensure that any UI components or controls are compatible with .NET MAUI.
* Avoid using Xamarin.Forms-specific code unless there is a direct .NET MAUI equivalent.
* Follow the project's coding style and best practices as outlined in the [contributing](https://github.com/CommunityToolkit/Maui.Markup/blob/main/CONTRIBUTING.md) document.

### .NET and .NET MAUI Versions
* We don't guarantee backwards compatibility beyond the .NET version the library targets, and that includes its C# version: no code, tests, docs or release notes for older .NET versions or older `LangVersion` settings. Full rules: [CONTRIBUTING.md](https://github.com/CommunityToolkit/Maui.Markup/blob/main/CONTRIBUTING.md#supported-net-and-c-versions).
* The library targets `net11.0` (`NetVersion` in `Directory.Build.props`) and pins the .NET SDK in `global.json` (11.0.100).
* It builds and tests against the .NET MAUI version in `MauiPackageVersion` in `Directory.Build.props`, and the unit tests reference the released `CommunityToolkit.Maui` package (`MauiCommunityToolkitPackageVersion`).
* Raise a pinned version only when a bug fix or a feature requires it.

### Trimming and NativeAOT
* `CommunityToolkit.Maui.Markup` must stay fully trim-safe and NativeAOT-safe: every `IL2xxx`, `IL3xxx` and `IL4xxx` warning is a build error. Never add reflection on unannotated types, new string-path bindings, or `[RequiresUnreferencedCode]`/`[RequiresDynamicCode]` on a new public API. A trim or AOT (`IL`) warning suppression needs maintainer approval and proof; an `eng/trim-audit/allow.tsv` line needs maintainer approval and a reason that names the issue or upstream blocker.
* The rules, the local checks and the platform support table are in [.github/instructions/trimming-aot.instructions.md](https://github.com/CommunityToolkit/Maui.Markup/blob/main/.github/instructions/trimming-aot.instructions.md). Read it before changing package code, MSBuild files or the source generator, and flag violations when reviewing.

### C# File Naming
* Markup has no platform code, so C# files carry no platform suffix. Name a file after its class, and a partial file after the class plus what it adds (`BindableObjectExtensions.Obsolete.cs`).

## Best Practices
* Use **Trace.WriteLine()** for debug logging instead of **Debug.WriteLine()**.
* Include a **CancellationToken** as a parameter for methods returning **Task** or **ValueTask**.
* Use **is** for null checking and type checking.
* Use file-scoped namespaces to reduce code verbosity.
* Write comments only to explain **why** (a non-intuitive decision, a platform quirk or workaround, code that looks out of scope); never to explain **what** the code does. Use descriptive names instead.
* Avoid using the **!** null forgiving operator.
* Keep view hierarchies flat: never add a layout or `ContentView` level only to wrap a view, for example to clip, animate or pad it. Every level adds its own measure and arrange to each layout pass. Full rules: [CONTRIBUTING.md](https://github.com/CommunityToolkit/Maui.Markup/blob/main/CONTRIBUTING.md#keep-view-hierarchies-flat).
* Split every test method into three parts marked with the comments `// Arrange`, `// Act` and `// Assert`, in that order. A test with nothing to arrange still marks `// Act` and `// Assert`; when acting and asserting interleave, label each step (`// Act`, `// Assert`, `// Act`, `// Assert`). A step that needs its own setup starts with `// Arrange`. When the act runs inside the assertion, such as `Assert.Throws`, mark it `// Act & Assert`.
* Follow the Naming Conventions section below, and the naming guidelines for enums and property names.
* Code that reads or formats with **CurrentCulture** or takes a **CultureInfo** must be tested in Turkish (tr-TR, az-Latn-AZ) and the other notorious cultures; see `.github/instructions/culture.instructions.md`.
* Source generators follow the C# team's guidelines and our own rules: find code through a marker attribute with `ForAttributeWithMetadataName`, never by scanning classes for an interface or a base type; pass only comparable values (`record`s, `EquatableArray<T>`) through the pipeline, never symbols, syntax nodes, locations or compilations; write plain text, without `NormalizeWhitespace`; report diagnostics in a separate analyzer; and test that an unrelated edit reuses every cached output. Don't copy an existing generator without checking it: [#621](https://github.com/CommunityToolkit/Maui.Markup/issues/621) lists the ones that don't follow the rules yet. See `.github/instructions/source-generators.instructions.md`.
* Every pattern that an analyzer reports, and every similar pattern that it must not report, needs a test, with `tr-TR` and `az-Latn-AZ` cases for what the analyzer and its code fixes emit.

### Sample pages

Every new or changed Sample page starts with a header: a first `Label` that says in one to three short sentences what the page demonstrates and how to use it. A page that only lists other pages describes that list.

### Mark OS-version limits with [SupportedOSPlatform]
* Markup targets `net11.0` and has no platform-specific API today. If a feature ever needs a newer OS version than the library's minimum for that platform, mark every public way in with `[SupportedOSPlatform("<platform><version>")]` in lowercase, also name every other platform the API supports without a version (`ios`, `maccatalyst`, `windows`; a list makes the API unsupported on every platform it does not name), keep the runtime check and the documented failure, and state the minimum in the XML docs.
* Add no CA1416 warnings or suppressions. Full rules: CONTRIBUTING.md, "Mark OS-version limits with [SupportedOSPlatform]".

### Element Positioning
Write new and modified C# code in this order: by kind (fields, constructors, finalizers, delegates, events, enums, interfaces, extension blocks, properties, indexers, conversion operators, operators, methods, nested types), then by access level, static before instance, readonly fields first (StyleCop rules SA1201, SA1202, SA1204, SA1214 and SA1215). Full order, with the exceptions: [Element Positioning](instructions/codestyle.instructions.md#element-positioning).

The nightly bot runs `eng/format.ps1`, which formats the code and puts members in order, and opens a pull request with the result. No project references StyleCop.

### Debug Logging
* Always use `Trace.WriteLine()` instead of `Debug.WriteLine` for debug logging because `Debug.WriteLine` is removed by the compiler in Release builds

### Methods Returning Task and ValueTask
* Always include a `CancellationToken` as a parameter to every method returning `Task` or `ValueTask`
* If the method is public, provide a the default value for the `CancellationToken` (e.g. `CancellationToken token = default`)
* If the method is not public, do not provide a default value for the `CancellationToken`
* If the method is used outside of a .net MAUI control, Use `CancellationToken.ThrowIfCancellationRequested()` to verify the `CancellationToken`, as it is not possible to catch exceptions in XAML.

### Await every Task and ValueTask
Await every `Task` and `ValueTask`, so that no task can fault without anyone knowing. This applies to tests too: an unobserved fault hides a failing test.

**Allowed:**

* `await` the task where it starts, return it so the caller awaits it, or keep it in a local and await it later in the same method, for example with `Task.WhenAll`.
* Rarely, keep it in a field and await it later, for example in the next call or in `DisposeAsync`. Await the old task before anything overwrites the field.
* From code that can't await, such as a synchronous callback, call the internal `SafeFireAndForget` extension. It awaits the task and hands any fault to `onException`. Library code passes a handler that takes `Exception`, never the `SafeFireAndForget<TException>` overload: a fault that no handler takes crashes the app. Markup has no copy yet: add an internal one when needed.
* Skip the `await` only for a task that can't fault or be canceled: `Task.Delay` without a token or with `CancellationToken.None`, `Task.CompletedTask`, `Task.FromResult`, and a `TaskCompletionSource` task that our code completes only with `SetResult` or `TrySetResult`. Every other task must be awaited, also when it loses a `Task.WhenAny`.
* In a test that proves a method throws before it returns its task, discard the task inside `Assert.Throws`: `Assert.Throws<ArgumentNullException>(() => { _ = LoadAsync(null!); })`. NUnit's `Assert.Throws` takes a void delegate, so the `_ =` makes the discard explicit; `Assert.ThrowsAsync` can't tell a throw at the call from a faulted task. For a `ValueTask`, discard its `AsTask()`.

**Never:**

* Discard a task (`_ = Task.Run(...)`, `_ = LoadAsync()`) or start one that nothing keeps. CS4014 is an error, but a discard hides the task from it, and outside an `async` method it only checks calls to `async` methods of the same project.
* Pass an `async` lambda where an `Action` is expected, as in `MainThread.BeginInvokeOnMainThread(async () => ...)`: it becomes `async void`. Await the awaitable version instead (`await MainThread.InvokeOnMainThreadAsync(async () => ...)`), or use `SafeFireAndForget`.
* Use `ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)`: it swallows every fault, also when passed to `SafeFireAndForget`. The one valid use is on a `Task.Delay` with a token, where it replaces a `try`/`catch (OperationCanceledException)`, for example after you cancel a `Task.Delay` that lost a `Task.WhenAny`: `await Task.Delay(delay, token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);`. Like `ConfigureAwait(false)`, it doesn't return to the captured context, so code that must stay on the UI thread adds `| ConfigureAwaitOptions.ContinueOnCapturedContext`. Any other use needs a comment that explains in full why every fault of that task is safe to ignore.

**Two exceptions,** only where the code can't await and `SafeFireAndForget` doesn't fit. They are a code smell, so add a comment that says why. Each handles the fault the way a `catch` block would: log, report or rethrow it; ignoring one exception type you expect, such as `OperationCanceledException`, is fine. Reading `Exception` only to mark the fault observed (`_ = task.Exception;`) doesn't handle it.

* After the task has completed, read its `Exception` and handle the fault. Checking `IsFaulted` alone leaves the fault unobserved.
* A `ContinueWith` whose continuation reads the task's `Exception`, logs or reports it, and can't throw. The task that `ContinueWith` returns then can't fault, so it may be discarded (`_ = task.ContinueWith(...)`).

**Traps:**

* `Task.WhenAny` returns the first task to finish without observing it: await that task too.
* Await a `ValueTask` exactly once; to use it twice, call `AsTask()` once and keep the `Task`. CA2012 warns about some misuse.
* `Task.Run(() => resource.DisposeAsync())` returns a `Task<ValueTask>`, and awaiting it doesn't await the `ValueTask`. Write `Task.Run(async () => await resource.DisposeAsync())`.
* Pass `TaskScheduler.Default` to `ContinueWith` and `Task.Factory.StartNew`, unless the work must run on another scheduler on purpose. Without one, they use the scheduler of whichever task is running at the call, which isn't always the thread pool. CA2008 warns when no scheduler is passed.

e.g.

```csharp
// Avoid - if DisposeAsync faults, nobody knows
_ = Task.Run(() => resource.DisposeAsync());

// Avoid - this awaits the Task<ValueTask>, not the ValueTask, so its fault is lost
await Task.Run(() => resource.DisposeAsync());

// Prefer - start it now, await it later
var disposeTask = Task.Run(async () => await resource.DisposeAsync());
// ...
await disposeTask;

// Prefer - from a synchronous callback that can't await
LoadImageAsync(source).SafeFireAndForget(static ex => Trace.WriteLine(ex));
```

### Enums
* Always use `Unknown` at index 0 for return types that may have a value that is not known
* Always use `Default` at index 0 for option types that can use the system default option
* Follow naming guidelines for number (singular, not plural)... `SensorSpeed` not `SensorSpeeds`
* Assign values (0,1,2,3) for all enums, if not marked with a `Flags` attribute. This is to ensure that the enum can be serialized and deserialized correctly across platforms.

### Naming Conventions

Names tell the story of the code, so it needs no comment that says *what* it does. Apply these rules to code you add or change. Don't rename code you aren't otherwise changing.

* **A name explains itself.** A developer understands what it is or does from the name alone, without reading its code or XML docs. Reviewers flag a name that needs its code or docs to be understood.
* **Methods, `Action`s and `Func`s are verbs** that describe both the action they do and the result they return.
  * `GetOrCreate(view, property)`, not `For(view, property)`
  * `StartAnimationAndGetOriginalValue(currentValue)`, not `Start(currentValue)`
  * A method that handles an event keeps the .NET `On<EventName>` form, such as `OnRegexPropertyChanged`. A callback passed as a parameter is still a verb: `handleFrame`, not `onFrame`.
  * Name every delegate for what calling it does, wherever it is stored (parameter, field, property or local): `runTest`, `getExpectedHeight`, `cancelTheLatestTransition`, not `test`, `height`, `cancellation`. A delegate is a verb even where other fields, properties and locals are nouns.
  * A delegate that returns a `bool` asks a question, like the method `IsLatest(animationId)`: `isRowExpanded(index)`, not `rowsAreOpen`.
* **Public extension methods are the exception.** They are named after the property they set, not with a verb (see Markup API conventions): `FontSize`, not `SetFontSize`. A method that adds an event handler is named `On<Event>`, after the event: `OnClicked`.
* **Past tense is only for events.** A method that records that something happened still starts with a verb.
  * `RecordHandOverToApp(animationId)`, not `HandedOverToApp(animationId)`
* **A method that returns a `bool` to say whether it succeeded follows the [Try-Parse pattern](https://learn.microsoft.com/dotnet/standard/design-guidelines/exceptions-and-performance#try-parse-pattern).**
  * Start its name with `Try` and return `true` on success.
  * Return any other result through an `out` parameter. The parameter is `null` when the method returns `false`, and `[NotNullWhen(true)]` tells the compiler it isn't `null` when the method returns `true`.
  * A method that only answers a question, such as `IsLatest(animationId)`, is not a `Try` method.
  * Exception: an async `Try<Verb>Async` method can't have an `out` parameter. It returns `Task<<Success>Or<Failure>>`, a union such as `PopupResultOrException`, instead of `bool` + `out`. It never throws for the operation's own failures, and it still throws `ArgumentNullException` (at the call) for invalid arguments.

  ```csharp
  public bool TryGetTracker(VisualElement view, [NotNullWhen(true)] out AnimatedPropertyTracker? tracker)
  ```

* **Properties, fields and local variables are nouns.** A `bool` is a question.
  * `public bool DidAnimationComplete { get; private set; }`
  * `var wasTranslationInterrupted = ...`, not `var translationWasInterrupted = ...`
  * A `Task` or `TaskCompletionSource` ends with what it is: `peakReachedTask` and `animationEndedSource`, not `peakReached` and `animationEnded`.
* **Events say when they are raised:** past tense after a change (`TextChanged`, `ExpandedChanged`), the -ing form just before one, paired with its past-tense event (`ExpandedChanging`). Never use a `Before` or `After` prefix.
  * `ExpandedChanging`, then `ExpandedChanged`
* **Union types (C# 15) are named like any other type.**
  * Use a noun for what the cases have in common, such as `Pet`. Never add a `Union` suffix.
  * When the cases are a result and its failure, and the success case already has the concept's name, use `<Success>Or<Failure>`, such as `PopupResultOrException`.
  * Never start a type name with `Try`. `Try` is reserved for methods: Try-Parse methods, and async Try methods that return a result-or-failure union.
* **In public API, read each new name the way an app developer sees it in IntelliSense.**
  * Expose one fact, not two members whose values always go together or follow from each other: `ExpandedChangingEventArgs.State`, not `OldIsExpanded` and `NewIsExpanded`, which always hold opposite values.
  * When a `bool` reads well for only one of its values, use an `enum` that names each case: `ExpanderState.Collapsing`, not `IsExpanding == false`.
  * Members that belong together read the same way: `ExpandingLength` and `CollapsingLength`, not `ExpandingLength` and `CollapseLength`.
* **A test method's name states the behavior it checks and the result it expects.**
  * `ControllerThatThrows_EndsInTheNewStateAndReportsTheFault`, not `ControllerExceptionTest`

### Property Names
* Include units only if one of the platforms includes it in their implementation. For instance HeadingMagneticNorth implies degrees on all platforms, but PressureInHectopascals is needed since platforms don't provide a consistent API for this.

### Units
* Use the standard units and most well accepted units when possible. For instance Hectopascals are used on UWP/Android and iOS uses Kilopascals so we have chosen Hectopascals.

### Comments
* Never write a comment that explains what the code does: the names of types, members and variables carry that. When code seems to need a "what" comment, rename it or extract a well-named method instead.
* Write a comment only when it explains why: a non-intuitive decision, a platform quirk or workaround (with the issue link), an ordering or timing constraint, or code that looks unexpected or out of scope.
* Keep XML documentation comments on public APIs: they document the contract for callers.

e.g.

```csharp
// Avoid - the comment repeats the code
// Check whether the user can retry
if (attempts < 3 && !isCancelled)
{
}

// Prefer - the name says what the code does
var canRetry = attempts < maximumAttempts && !isCancelled;
if (canRetry)
{
}

// Prefer - a comment that explains why
// AVPlayerItem reports an indefinite duration until its asset has loaded, so wait for ReadyToPlay before reading it
await readyToPlaySource.Task.WaitAsync(token);
```

### Pattern matching
#### Null checking
* Prefer using `is` when checking for null instead of `==`.

e.g.

```csharp
// null
if (something is null)
{

}

// or not null
if (something is not null)
{
   
}
```

* Avoid using the `!` [null forgiving operator](https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/operators/null-forgiving) to avoid the unintended introduction of bugs.

#### Type checking
* Prefer `is` when checking for types instead of casting.

e.g.

```csharp
if (something is Bucket bucket)
{
   bucket.Empty();
}
```

#### Property patterns (non-null checks)
* Never use the empty property pattern `is { }` (e.g. `x is { } value`, or nested: `{ Parent: { } parent }`) to check for a non-null value: it doesn't read well.
* Use a **type pattern** (`x is Type value`) instead, with the expression's exact type (for a nullable value type `Size?`, `is Size size`).
* For a pure non-null check with no binding, use `is not null`.

e.g.

```csharp
// Avoid
if (someColor is { } color && color != Colors.Transparent)
{
}

// Prefer
if (someColor is Color color && color != Colors.Transparent)
{
}
```

### Use collection initializers or expressions
* Use [Use collection initializers or expressions](https://learn.microsoft.com/en-gb/dotnet/fundamentals/code-analysis/style-rules/ide0028) Use collection initializers or expressions.

e.g.

```csharp
List<int> list = [1, 2, 3];
List<int> list = [];
```

### File Scoped Namespaces
* Use [file scoped namespaces](https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/proposals/csharp-10.0/file-scoped-namespaces) to help reduce code verbosity.

e.g.

```csharp
namespace CommunityToolkit.Maui.Markup;

using System;

static class SomeExtensions
{
}
```

### Braces
Please use `{ }` after `if`, `for`, `foreach`, `do`, `while`, etc.

e.g.

```csharp
if (something is not null)
{
   ActOnIt();
}
```

### `NotImplementedException`
* Please avoid adding new code that throws a `NotImplementedException`. According to the [Microsoft Docs](https://docs.microsoft.com/dotnet/api/system.notimplementedexception), we should only "throw a `NotImplementedException` exception in properties or methods in your own types when that member is still in development and will only later be implemented in production code. In other words, a NotImplementedException exception should be synonymous with 'still in development.'"
In other words, `NotImplementedException` implies that a feature is still in development, indicating that the Pull Request is incomplete.

### Bug Fixes
If you're looking for something to fix, please browse [open issues](https://github.com/CommunityToolkit/Maui.Markup/issues).

Follow the style used by the [.NET Foundation](https://github.com/dotnet/runtime/blob/master/docs/coding-guidelines/coding-style.md), with two primary exceptions:

* We do **not** use the `private` keyword as it is the default accessibility level in C#.
* We will **not** use `_` or `s_` as a prefix for internal or private field names
* We will use `camelCaseFieldName` for private and protected fields, both instance and static, and `PascalCaseFieldName` for public and internal fields, constants included

Read and follow our [Pull Request template](https://github.com/CommunityToolkit/Maui.Markup/blob/main/.github/PULL_REQUEST_TEMPLATE.md)

## Tests
* Analyzer and code fix tests live in `src/CommunityToolkit.Maui.Markup.Analyzers.UnitTests` (NUnit and `Microsoft.CodeAnalysis.Testing`). "Best Practices" above says which patterns need a test. A new Markup method that isn't named after the one property it sets needs a line in `MarkupMethodProperties`, which MCTM003 and MCTM007 use (see CONTRIBUTING.md).
* Markup has no platform code, so there are no device tests. Everything else is covered by NUnit unit tests in `src/CommunityToolkit.Maui.Markup.UnitTests`, which derive from `BaseTestFixture` or `BaseMarkupTestFixture<TBindable>`.
* Name test files after the class under test (`LabelExtensionsTests.cs`) and add right-to-left variants (`...RightToLeftTests.cs`) for layout-direction behavior.
* Run them with `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests` (`dotnet test` doesn't work here); also run them under Turkish: `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8 dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests`.
* The generators have their own tests, which CI runs too: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests`, and the same command under `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8`.
* Every new public Markup method needs a call in the generator tests' `Snapshots/CallShapes.txt`, or `CallShapes_CoverEveryPublicMethod` fails. The generated `On<Event>` methods are the exception: all events have the same overloads, so the file has one event of each kind, and `EventMethodTests` runs every method. `UPDATE_MARKUP_SNAPSHOTS=1` rewrites the snapshots; review the diff before committing it.

## Failing and Flaky Tests
* A failed CI run blocks a release. Keep every unit-test check green.
* Fixing a flaky test is welcome: find the race (in the test, the library or the platform), prove it with evidence (logs, stacks, repeated runs) and fix the cause.
* Never delete, skip, weaken or blanket-retry a valid test to get green. Improve the test instead.
* Retry only a proven infrastructure failure (a runner or feed outage), never a test failure.

## Realistic Scenarios
* Review, fix and test the flows that real app developers write and their users hit.
* A far-fetched edge case that no developer would run into in a real app is never a blocker. Examples: app code (an event handler, a property-changed handler, a converter delegate) that changes the same control again, or throws, while the control is still handling a change; several handlers writing the same state; values no app would use.
* Report such a case at most once, as Low and optional, and never ask for guards stacked on guards. Don't raise it again in later reviews unless new commits caused it.
* A bug reported from a real app is always realistic. Full rules: [CONTRIBUTING.md](https://github.com/CommunityToolkit/Maui.Markup/blob/main/CONTRIBUTING.md#focus-on-what-real-apps-do).

## Pull Request Titles
* The title becomes the squash-merge commit message and the pull request's line in the release notes, so it must say what the pull request actually changes.
* Start it with a verb, for example `Add FontFamily Overloads to the Label Extension Methods`. Describe the change, not the symptom from the bug report.
* When the scope of a pull request changes, update its title and description with it.
* When reviewing a pull request, flag a title that doesn't describe the diff, such as one that still describes the original bug or misses the main change, and suggest a title that does.

## Documentation and Samples in Every Pull Request
* Every pull request that adds, changes or removes public API or behavior has a docs pull request in [MicrosoftDocs/CommunityToolkit](https://github.com/MicrosoftDocs/CommunityToolkit), under `docs/maui/markup/` (published at https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/markup).
* Open the docs pull request as a **draft** and leave it a draft until the release ships. Link it in the PR template's checklist line ("Documentation created or updated").
* Add or update the matching usage in the sample app (`samples/CommunityToolkit.Maui.Markup.Sample`) and tests for the change. If either is omitted, the description says why.
* The docs are organized by what developers look for: one page per control, layout and page type (`controls/button.md`), plus general pages (`bindings.md`, `events.md`, `styles.md`). A method that many controls have is on its general page and on the pages of the controls where developers look for it. Never add a page for a class that only holds extension methods, such as `LabelExtensions`. The pages, their format and the rules for samples and text: [docs.instructions.md](instructions/docs.instructions.md).
* Never use the null-forgiving operator (`!`) in documentation, except to show what not to do: docs pages, XML docs, the wiki, READMEs and release notes, code samples included. Developers copy our samples. Use the element's name (`SaveButton.IsEnabled = false`), a type pattern (`sender is Button button`) or a null check. When you review a pull request, flag it.
* When reviewing, flag a change to public API or behavior that has no docs pull request link, unless the PR checklist gives a correct reason why no page changes.
* When reviewing, check the linked docs pull request too, by the list at the end of [docs.instructions.md](instructions/docs.instructions.md). It also says what to do when you can't read the docs pull request.

## Breaking Changes, Release Notes and Obsolete APIs
* A pull request that breaks the public API gets the `breaking change` label. One that changes only behavior may need the label too: a maintainer decides, based on the impact on existing apps and on whether it is a bug fix that only affects apps that used the library incorrectly. When reviewing, point out the behavior change and leave the decision to the maintainer. Both kinds have a "Breaking changes and release notes" section in their description: what changed, who is affected and how to migrate.
* Breaking changes ship in a new major version of the library, which can come at any time of year. The yearly .NET major upgrade is always one such major version.
* When obsoleting an API, name its replacement in the `[Obsolete]` message and say it will be removed in the next .NET major release.
* Remove `[Obsolete]` APIs only in the .NET major upgrade, never in a minor or patch release. Delete each one together with its tests, sample usage and docs mentions, and list it under breaking changes in the pull request and release notes.
* Link every open issue a pull request fixes, one `- Fixes #N` line per issue in the PR template's issue section. A partial fix gets "Related to #N" instead. Scan the open issues before opening the pull request and again after a push that changes its scope.

## Proposals
* A new feature or API change starts as a Discussion; once it's approved, open a Proposal issue with the repository's form, `.github/ISSUE_TEMPLATE/open-a-new-feature-proposal.yml`. Use its exact field headings in order, meet every required field and checkbox, and keep its labels (`new`, `proposal`) and its project (`CommunityToolkit/projects/15`). Blank issues are disabled; never bypass the form.
* Bugs use `.github/ISSUE_TEMPLATE/bug_report_template.yml` the same way.
* Open a PR only after the Proposal is championed and approved (README, Submitting a New Feature). A pull request for a feature links its Proposal; flag one without it.

## Markup API Conventions
Derived from the library's source in `src/CommunityToolkit.Maui.Markup`. Follow them for new extension methods and flag deviations when reviewing.
* **Extension methods return the instance they were called on, with the same type,** so calls chain: `public static TLabel FormattedText<TLabel>(this TLabel label, params ReadOnlySpan<Span> spans) where TLabel : Label`. The type parameter is named after the constraint (`TLabel`, `TView`, `TBindable`).
* **Null.** A parameter is nullable when null clears something or is left out, and non-null when it throws, crashes later or does nothing. A null for a non-null parameter is an MCTM018 error, so a missing `?` stops working code from building, and a wrong one lets a null through that crashes the app. Check .NET MAUI's source, not its annotations. A new list method takes null items only where .NET MAUI accepts or ignores them.
* **Extend the most general interface or base type that every control with the property shares,** not each control. `FontSize<TBindable>(this TBindable fontElement, double size) where TBindable : BindableObject, ITextStyle` covers every control with a font size. Add a control-specific overload only when the property exists on that control alone.
* **Name a method after the property or the effect, without a `Set` or `With` prefix:** `FontSize`, `Bold`, `Italic`, `TextColor`, `Font`, `Start`, `CenterHorizontal`, `Bind`, `BindCommand`.
* **Prefer typed bindings** (`TypedBindingExtensions`: `Bind` and `BindCommand` take an `Expression<Func<TBindingContext, TSource>>` getter, or a `Func` getter plus `handlers` that name the properties to watch) over string paths. `Bind` reads, and writes only through the `setter` you pass. `BindTwoWay` reads and writes the property that its `sourceProperty` lambda names, such as `static (MyViewModel vm) => vm.Name`; it is always two-way, and it throws for a lambda that names no property or field. They build .NET MAUI's `TypedBinding<TSource, TProperty>` in `SetTypedBinding`. Each `handlers` entry names one property to watch and returns the object that owns it: one entry per level of a nested path. The multi-bind methods take `BindingBase` arguments plus `Func` converters. `Bind` on a `DataTemplate` takes only a `BindingBase`: in a lambda template, the typed `Bind` already works. String-path overloads (`BindableObjectExtensions.Obsolete.cs`, `StringGesturesExtensions.cs`) exist only for compatibility and carry `[RequiresUnreferencedCode]` (not `[Obsolete]`): never add more. The analyzer for MCTM001 and MCTM002 reads the typed overloads' `getter`, `sourceProperty`, `source`, `parameterGetter` and `parameterSource` parameters and their `TBindingContext`, `TCommandBindingContext` and `TParameterBindingContext` type parameters by name: keep them, or update the analyzer (a test fails when one changes). MCTM008, MCTM010, MCTM012 and MCTM013 also read `setter`, `parameterSetter`, `mode`, `commandBindingMode`, `parameterBindingMode`, `convert`, `convertBack`, `converter`, `targetProperty`, `TBindable` and `TDest` by name. Hand-written methods don't null-check the object they extend. Delegate arguments they store or call get `ArgumentNullException.ThrowIfNull` (`Invoke`, `Bind`, `BindTwoWay`, `BindCommand`), or go to a constructor that throws (`TapGesture`, `ItemTemplate`, `ItemTemplateSelector`), and the generated text-alignment methods also check the control. A setter that is hand-written because its value must not be null checks that value too (`RowDefinitions` with a collection or text).
* **Accept logic in every binding.** Every binding method accepts logic in each getter and setter it has: `Bind`, `BindCommand`, `BindTapGesture`, `BindSwipeGesture`, their parameter getters and setters, and every binding method that a pull request adds or changes. Example: `BindCommand(static (CustomerViewModel vm) => vm.IsVip ? vm.VipCommand : vm.OrderCommand)`. Never add a method or an overload that takes only a plain property path, or a check that refuses logic. Test each of these getters and setters with logic. When reviewing, flag a new or changed binding method that breaks this. Exceptions: the `sourceProperty` lambda of `BindTwoWay` names the property that Markup reads and writes, so it takes no logic; a getter that returns the item itself takes no setter; and C# refuses `?.`, `is` patterns and `switch` expressions in an expression getter. String-path overloads and overloads that take `BindingBase` objects have no getter, so the rule doesn't apply to them. Until the pull request for Proposal #560 is merged, an expression getter with logic or a method call still throws, also in a new method or overload: don't flag that, and don't ask for a test with logic. Full rules: [CONTRIBUTING.md](https://github.com/CommunityToolkit/Maui.Markup/blob/main/CONTRIBUTING.md#logic-in-every-binding).
* **Public parameter and generic names are descriptive** (`fontElement`, `bindable`), and every public member has XML docs with `<returns>` saying what the fluent call returns.
* **Direction helpers.** `Left` and `Right` (and the generated `TextLeft` and `TextRight`) come in `CommunityToolkit.Maui.Markup.LeftToRight` and `.RightToLeft` namespaces with opposite meanings. Test both, as the `...LeftToRightTests` and `...RightToLeftTests` files do.
* **Don't hand-write a setter for one MAUI property.** It is a `[assembly: MarkupSetter(...)]` row in `MarkupSetters.cs` (or `[assembly: GenerateMarkupExtensions(typeof(...))]` for every property of a type), which the generator in `CommunityToolkit.Maui.Markup.SourceGenerators.Internal` turns into a public method. An attached property is an `[assembly: MarkupAttached(...)]` row there: its method calls the owner's `Set<Name>` method and is named after the owner, without a trailing `Properties`, and the property (`HandlerDisconnectPolicy`). Combined setters, value shortcuts and setters that extend an interface stay hand-written. So does a setter whose parameter must not be null although .NET MAUI's property is nullable or has no nullable annotation, such as `RowDefinitions` on `Grid` (MAUI ignores a null collection and keeps the old rows), `DefaultFile` on `HybridWebView` (null crashes the app when the page loads) or `ItemsLayout` (null crashes .NET MAUI): the generated parameter would be nullable. The same goes for a setter for which .NET MAUI declares the wrong type, such as `Shadow` (null removes it, but MAUI declares it as never null) and `ToolTipText` (a string, but `ToolTipProperties.SetText` takes an object).
  * Method, receiver and parameter names are public API and never change after they ship. A hand-written class that gets generated methods is `partial`.
  * A `Color` or `Brush` property of an `Element` type also gets a `(light, dark)` method that follows the app's theme: once per property, without a row of its own, and also where a hand-written method sets the property (`Label.TextColor`). An attached color or brush gets one too when its row's receiver is an `Element` (`NavigationPageIconColor`). Its parameters accept null where the one-value method's parameter does. A `MarkupSkip` row leaves out the `(light, dark)` method too. `LightDarkMethodTests` finds and tests all of them. A type that isn't an `Element`, such as `SearchHandler`, gets none, because .NET MAUI never tells it that the theme changed.
  * After you add a row, add a call for each new method to the generator tests' `Snapshots/CallShapes.txt` and, when the row needs them, update `GeneratedMethodTests`: a derived class in `CreateElement` for a new control type, a value in `CreateNewValue` for a new parameter type, and an entry in `renamedProperties` for a method that isn't named after its property. For a property that apps shouldn't set, such as one that a MAUI update adds to a type that is generated whole, add a `MarkupSkip` row with the reason instead.
* **Values work in every setter.** `OnPlatform`, `OnIdiom` and `StaticResource<T>` in `MarkupValues` return a plain value. Don't add an overload of a setter, or a method per property, for a platform, an idiom or a resource key.
* **Templates.** A method for a `DataTemplate` or `ControlTemplate` property comes in two forms: one takes the template, one takes a `Func<object>` and has `[OverloadResolutionPriority(-1)]`. The generator writes both for a generated setter, also for an app's own controls; a hand-written method needs both too. `ItemTemplateSelector` is different: on an `ItemsView` it takes only a function that chooses a template, and on a layout it takes only a `DataTemplateSelector`. A new .NET MAUI template property needs a row in `TemplateProperty.cs`, so MCTM014 can check what its template creates. MCTM016 warns when a selector lambda creates its templates itself, because the list can then never reuse its rows.
* **Generated events.** An `On<Event>` method is not hand-written. `[assembly: MarkupEvents]` in `MarkupEvents.cs` makes the build generate the methods for every public event of .NET MAUI's bindable types, except gesture recognizers' events, obsolete or hidden events, and the few events of generic types that no method can take. A handler takes nothing, the event args (when they have a property to read), or the control and the event args, and each form also takes an async handler unless the event's row says otherwise. Only `Shell`'s async `OnNavigating` methods (`ShellExtensions.cs`) and the typed `OnBindingContextChanged` methods (`BindableObjectExtensions.Events.cs`) are hand-written.
  * Add an `[assembly: MarkupEvent(...)]` row for what the event's declaration doesn't say: `HasAsyncMethods = false` when .NET MAUI uses what the handler sets as soon as it returns, `IsWeak = true` when .NET MAUI keeps the handlers in a `WeakEventManager`, and `Remarks` for the XML docs.
  * An async handler for an `On<Event>` method without async overloads is an MCTM011 error. A hand-written async overload goes in the same `<Type>Extensions` class (`ShellExtensions`), because the analyzer looks for it there.
  * When a .NET MAUI upgrade adds an event, `EventMethodTests` fails and names it. Read what .NET MAUI does right after it raises the event, and add a row if it needs one. Check that .NET MAUI passes the control as the sender: the generated methods cast it, and the tests can't see it, because they raise the event themselves. Then update the lists and the count in `EventMethodTests` and, after `HasAsyncMethods = false`, the list in `AsyncEventHandlerAnalyzerTests`.
  * When .NET MAUI makes an event obsolete or hides it, its generated methods go away, and `EventMethodTests` names it too. If they have shipped, keep them by hand in the `<Type>Extensions` class, marked `[Obsolete]`, until the next .NET major version.
* **Don't hand-write the text alignment extensions.** `TextAlignmentEmitter` emits them for MAUI's controls and `SearchHandler` into the DLL: `TextJustify`, `TextStart`, `TextEnd`, `TextTop`, `TextBottom`, `TextCenter`, `TextCenterHorizontal` and `TextCenterVertical` in `<Type>Extensions`, and `TextLeft` and `TextRight` in `<Type>TextAlignmentExtensions`, only in the `LeftToRight` and `RightToLeft` namespaces. For app classes that implement `ITextAlignment` directly (not through a base class that already does) and that generated code can use, the packed generator emits `TextAlignmentExtensions_<ClassName>` (or, for classes with the same simple name, one named after each full name), `public` when other assemblies can see the class and `internal` otherwise, and, only in a project whose code names one of the 9.0.0 class names of MAUI's controls, `[Obsolete]` forwarders for them. It leaves out the methods for an alignment property that has no setter generated code can use. For an unsealed generic class such as `Box<T>`, each method also has a version that takes and returns `Box<T>`, so calls need no type arguments. Each method sets `HorizontalTextAlignment` and/or `VerticalTextAlignment` and returns the control. The generated code must stay culture-invariant and trim-safe.
* **Tests:** `TestPropertiesSet` (`BaseMarkupTestFixture`) checks the property, and a `SupportDerivedFrom<Control>` test chains the calls on a subclass.
* **Code style is enforced in the build** (`EnforceCodeStyleInBuild`) and the library is AOT-compatible: new code adds no analyzer warning.

## Keep These Guidance Files in Sync with CommunityToolkit.Maui
* [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui) (CTM) is the source of these guidance files and is usually ahead: `CONTRIBUTING.md`, `AGENTS.md`, `CLAUDE.md`, `.editorconfig`, `.github/copilot-instructions.md`, `.github/instructions/*`, `.github/prompts/*`, the PR template and the issue forms.
* Before changing any of them, compare with CTM's `main` and pull in what changed there. Adapt names and paths, and drop what can't apply to Markup (device tests, platform handlers, Camera, MediaElement).
* A rule added in Markup must also be added to CTM, unless it is specific to Markup's C# extension methods (for example "Markup API Conventions" above).
* Flag a pull request that changes these files in Markup without that comparison. The same applies to the Claude rules: `CLAUDE.md` and each maintainer's local Claude memory for this repository follow CTM's, and Markup-only additions go back to CTM unless they are Markup-specific.

## Submitting Contributions
1.	Fork the repository and create a new branch for your changes.
2.	Implement your changes using GitHub Copilot as needed.
3.	Ensure your changes include tests, samples, and documentation (a draft docs pull request).
4.	Open a pull request whose title says what it changes (see Pull Request Titles) and follow the [Pull Request template](https://github.com/CommunityToolkit/Maui.Markup/blob/main/.github/PULL_REQUEST_TEMPLATE.md).

## Additional Resources
* [GitHub Copilot Documentation](https://docs.github.com/en/copilot)
* [.NET MAUI Documentation](https://learn.microsoft.com/en-us/dotnet/maui/)
* [Markup documentation](https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/markup)

By following these guidelines, you can effectively use GitHub Copilot to contribute to the .NET MAUI Community Toolkit Markup library. Thank you for your contributions!
