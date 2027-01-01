# Contributing

Thank you for your interest in contributing to the .NET MAUI Community Toolkit! In this document we'll outline what you need to know about contributing and how to get started.

First and foremost: we're all friends here. Whether you are a first-time contributor or a core team member from one of the associated projects, we welcome any and all people to contribute to our lovely little project. I mean, it is called *community* toolkit after all.

Having that said, if you are a first-timer and you could use some help please reach out to any core member. They will be happy to help you out or find someone who can.

Furthermore, for anyone, we would like you to take into consideration the following guidelines.

## Kindness

### Make an effort to be nice

If you disagree, that's fine. We don't think about everything the same way, be respectful and at some point decide to agree to disagree. If a decision needs to be made, try to involve at least one other person without continuing an endless discussion.

When you disagree with a piece of code that is written, try to be helpful and explain why you disagree or how things can be improved (according to you). Always remember there are numerous ways to solve things, there is not one right way, but it's always good to learn about alternatives.

During a code review try to make a habit out of it to say at least one nice thing. Obviously about something you like in the code. If a change is not that big or so straight-forward that you can't comment nicely on that, find something else to compliment the person. Make an effort to look at their profile of blog and mention something you like, make that persons day a bit better! <3

### Make an effort to see it from their perspective

Remember English is not everyone's native language. Written communication always lacks non-verbal communication. With written communication in a language that is not your native tongue it is even harder to express certain emotions.

Always assume that people mean to do right. Try to read a sentence a couple of times over and take things more literal. Try to place yourself in their shoes and see the message beyond the actual words.

Things might come across different than they were intended, please keep that in mind and always check to see how someone meant it. If you're not sure, pull someone offline in a private channel on Twitter or email and chat about it for a bit. Maybe even jump on a call to collaborate. We're living in the 21st century, all the tools are there, why not use them to get to know each other and be friends?!

Besides language, we understand that contributing to open-source mostly happens in your spare time. Remember that priorities might change and we can only spend our time once. This works as a two-way street: don't expect things to be solved instantly, but also please let us know if you do not have the capacity to finish work you have in progress. There is no shame in that. That way it's clear to other people that they can step in and take over.

### THANK YOU

Lastly, a big thank you for spending your precious time on our project. We appreciate any effort you make to help us with this project.

## Code of Conduct

Please see our [Code of Conduct](https://dotnetfoundation.org/code-of-conduct).

As should be clear by now: we assume everyone tries to do their best, everyone should be treated with respect and equally.

In the unfortunate event that doesn't happen, please feel free to report it to any of the team members or reach out to [Gerald](mailto:gerald.versluis@microsoft.com) directly.

We will take appropriate actions and measures if necessary.

## Prerequisites

1. Install latest stable [.NET SDK](https://dotnet.microsoft.com/en-us/download)
1. Install .NET MAUI workloads (we recommend using Visual Studio installer)

> You will need to complete a Contribution License Agreement before any pull request can be accepted. Complete the CLA at <https://cla.dotnetfoundation.org/>. This will also be triggered whenever you open a PR and the link should guide you through it.

## Reporting a bug

If you found something that looks like a bug don't hesitate in opening an issue reporting it. We strongly recommend you to follow our template, if you don't follow your issue can be closed, and that's because we don't have a lot of resources, so we will focus on issues that have most information that we need to work with. And, we would say, the most important part is the reproduction sample that shows the bug.

### Bug reproduction

We always request a reproduction sample, and that's not to make your life hard or anything like that... The reason of having a reproduction is to save us time to identify and fix the bug. Create a new project; download the CommunityToolkit.Maui.Markup NuGet; write the UI in C#; run it. As you can see it's a lot of timing consuming for us that we could spend fixing the actual issue. So **PLEASE** create a small reproduction project, upload it on GitHub or GitLab and paste the link in the issue.

> We don't accept `.zip` files as reproduction samples, for security reasons. So if you send us a `.zip` file we will kindly ask you to upload it to GitHub or GitLab and share the link

And most important: **Please, help us to help you ❤️**

## Opening a PR process

### TL;DR

* Find an issue/feature, make sure that the issue/feature has been `Approved` and is welcomed (also see [New Features](https://github.com/CommunityToolkit/Maui.Markup#submitting-a-new-feature))
* Fork repository
* Create branch
* Implement
* Open a PR
* We merge
* High-fives all-around

### Please consider

#### Tabs vs. Spaces?

[Tabs](https://www.reddit.com/r/javascript/comments/c8drjo/nobody_talks_about_the_real_reason_to_use_tabs/).

#### Make your changes small, don't keep adding

We love your enthusiasm, but small changes and small PRs are easier to digest. We're all doing this in our spare time, it is easier to review a couple of small things and merge that and iterate from there than to have a PR with 100+ files changed that will sit there forever.

#### PR titles say what the PR does

The PR title becomes the squash-merge commit message and the PR's line in the release notes, so it must say what the PR actually changes. Start with a verb, for example `Add Gesture Extension Methods for Long Presses`. Describe the change, not the bug report: "Bind not working with nested properties" describes a symptom, while "Support Nested Properties in Typed Bindings" describes the PR. When the scope of a PR changes, update its title and description with it.

#### Focus on what real apps do

Fix, test and review the flows that real app developers write and their users hit. Don't spin your wheels on far-fetched edge cases that no developer would run into in a real app, for example:

* app code (an event handler, a property-changed handler, a converter) that changes the same control again, or throws, while the control is still handling a change;
* several handlers writing the same state, or values no app would use.

Reviewers, people and AI alike, report such a case at most once, as a Low and optional finding, never as a blocker, and never ask for guards stacked on guards. Fix one only when the fix is small, safe and breaks no realistic flow. A bug reported from a real app is always realistic.

#### Added features should have tests, a sample and documentation

We like quality as much as the next person, so please provide tests in `src/CommunityToolkit.Maui.Markup.UnitTests`.

Every test method is split into three parts marked with the comments `// Arrange`, `// Act` and `// Assert`, in that order. A test with nothing to arrange still marks `// Act` and `// Assert`. When acting and asserting interleave, such as a sequence of calls that are each checked, use the labels per step: `// Act`, `// Assert`, `// Act`, `// Assert`. A step that needs its own setup starts with `// Arrange`. When the act runs inside the assertion, such as `Assert.Throws`, mark it `// Act & Assert`.

In addition, we would want a new feature or change to be as clear as possible for other developers. Please add a sample to the sample app (`samples/CommunityToolkit.Maui.Markup.Sample`) as part of your PR and also provide a PR to our [documentation repository](https://github.com/MicrosoftDocs/CommunityToolkit).

#### Documentation

Every PR that changes public API or behavior has a docs PR in [MicrosoftDocs/CommunityToolkit](https://github.com/MicrosoftDocs/CommunityToolkit), under `docs/maui/markup/`. A fix after which the code does what the docs already say needs no docs PR: write "not needed" and the reason in the PR checklist.

* **The docs are organized by what developers look for:** one page per control, layout and page type, plus general pages for topics such as bindings, events and styles. Never add a page for a class that only holds extension methods, such as `LabelExtensions`.
* **Say it in both places.** A method that many controls have goes on its general page and on the page of each control where developers look for it.
* **Follow the format.** Control pages use the same headings in the same order, and leave out the ones that don't apply. The page about [`Button`](https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/controls/button) is the model.
* **Compile and run every sample that you add or change,** and check that it does what the text says.
* Open the docs PR as a **draft** and leave it a draft until the release that ships the change is out. Only a PR that corrects the docs of a released version is ready for review right away.
* Link the docs PR in the PR checklist of [the Pull Request template](.github/PULL_REQUEST_TEMPLATE.md).
* When the API changes again, update the docs PR in the same round.
* Reviewers, people and AI alike, review the docs PR together with the code PR.
* Never use the null-forgiving operator (`!`) in documentation, except to show what not to do. This covers every code sample we publish: docs pages, XML docs, the wiki, READMEs and release notes. Developers copy our samples, and the operator hides a warning instead of handling `null`. Use the element's name, a type pattern or a null check:

```csharp
// Don't
((Button)sender!).IsEnabled = false;

// Do - use the name of the element
SaveButton.IsEnabled = false;

// Do - use a type pattern
if (sender is Button button)
{
    button.IsEnabled = false;
}
```

The full rules, with the list of pages, the sections of a page and the rules for samples and text, are in [.github/instructions/docs.instructions.md](.github/instructions/docs.instructions.md).

#### Breaking changes and release notes

A PR that breaks the public API (it removes, renames or changes a public member):

* gets the `breaking change` label, and
* ships in a new major version of the library, which can come at any time of the year.

A PR that changes only behavior may need the label too, and then it also waits for a new major version. A maintainer makes the final decision, based on:

* the impact on existing apps, and
* whether it is a bug fix that only affects apps that used the library incorrectly.

Both kinds of PR have a "Breaking changes and release notes" section in their description that says what changes, who is affected and how to migrate.

#### Link every issue the PR fixes

List each open issue that your PR fixes in the PR description, one `- Fixes #N` line per issue. GitHub then links the issue and closes it when the PR merges. A partial fix gets `Related to #N`, without a closing keyword. An issue in another repository is `Fixes <owner>/<repo>#N`.

#### Sample pages

Every new or changed Sample page starts with a header: a first `Label` that says in one to three short sentences what the page demonstrates and how to use it. A page that only lists other pages describes that list. See [.github/instructions/sample-pages.instructions.md](.github/instructions/sample-pages.instructions.md).

## Where to make your changes?

Everything public lives in `src/CommunityToolkit.Maui.Markup`. Pick the project by what the code is.

### CommunityToolkit.Maui.Markup

The library: C# fluent extension methods for building .NET MAUI UIs in code, with no XAML. Add extension methods, typed bindings, gesture, layout and style helpers here. Group them by what they extend (`LabelExtensions`, `GridExtensions`, `ItemsViewExtensions`, ...), as the existing files do.

### CommunityToolkit.Maui.Markup.SourceGenerators

The source generator that ships in the package and runs in the developer's build, so what it emits must be culture-invariant. It emits:

* a `TextAlignmentExtensions_<ClassName>` class for every app class that implements `ITextAlignment` directly and that generated code can use,
* `internal` Markup methods for every control that `[GenerateMarkupExtensions]` names, and
* `[Obsolete]` forwarders for the text alignment class names of 9.0.0, only in a project whose code names one.

### CommunityToolkit.Maui.Markup.SourceGenerators.Internal

The source generator that runs only on Markup's own build and is never packed. It turns the rows of `MarkupSetters.cs` and `MarkupEvents.cs` into public, documented methods in `CommunityToolkit.Maui.Markup.dll`. It compiles the same `Emitter` files as the packed generator.

### CommunityToolkit.Maui.Markup.Analyzers and CommunityToolkit.Maui.Markup.Analyzers.CodeFixes

The analyzer for MCTM001 and MCTM002, and their code fixes. Both are build errors for a typed `Bind`, `BindTwoWay`, `BindCommand`, `BindTapGesture` or `BindSwipeGesture` whose BindingContext the code proves can never be the type the binding takes, because the binding throws `InvalidOperationException` at run time. The analyzer reports only what the code proves; in doubt it stays silent. MCTM002 checks a `DataTemplate` subclass against the items of each place that uses it when the compilation ends, because the two are usually in different files. Its descriptors carry the `CompilationEnd` tag, and Roslyn lists a tagged ID as build-only for editors, so it has its own ID. The analyzer runs in the developer's build, so its messages and fixes must be culture-invariant. It reads the typed overloads' `getter`, `sourceProperty`, `source`, `parameterGetter` and `parameterSource` parameters and their `TBindingContext`, `TCommandBindingContext` and `TParameterBindingContext` type parameters by name: keep them, or update the analyzer. Tests: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.Analyzers.UnitTests`.

MCTM003 is a warning for a call to a Markup method that sets a property the control hides with `new`. `MarkupMethodProperties` lists the methods that aren't named after the one property they set. When you add such a method, add its line there: `FindSetProperties_EveryMarkupMethodOnEveryMauiType_FindsWhatTheMethodSets` fails until you do.

MCTM008 is for a typed binding call that throws at run time. MCTM010, MCTM012 and MCTM013 are for a typed binding that doesn't write back what its code asks for. `Bind`, `BindCommand` and the gestures write only through the `setter` you pass; `BindTwoWay` writes the property its lambda names.

* MCTM008 (error): the call throws at run time. `BindTwoWay`'s lambda names no property or field; `Bind` or `BindTwoWay` without a `targetProperty` finds no default property that takes the value, unless a referenced project or package that uses Markup could register one; or a getter that returns the item itself comes with a setter, on `Bind`, commands and gestures. In a class library, the two default property cases are a warning, because the app that references it may register one. The Android build of an app is a library for the compiler too, so it gets the warning there.
* MCTM010 (warning): a `Bind` that is asked to write back and has no setter, has a setter and a `convert` without `convertBack`, or has a `convertBack` that takes a type the control's value never is. It is never reported for commands and gestures.
* MCTM012 (warning): `BindTwoWay` can't write the source property, the control gives back text, a bool, a number, a date or a time that the source's type can't take, or `convertBack` takes a type that the control's value never is.
* MCTM013 (warning): the control property can't be bound two-way. Either the user can't change it, so `BindTwoWay` has nothing to write back, or it is read-only, so `BindTwoWay` overwrites the source with the control's value.

`TypedBindingWriteBack` and `TwoWayBindingRules` mirror what Markup does at run time (`ExpressionPathHelpers.CreateSetterOrNull`, `TypedBindingExtensions.TwoWay.cs` and `SetTypedBinding`), so change them together; `TypedBindingWriteBackRunTimeTests` fails when they disagree.

`MauiDefaultBindingModes` holds what the rules know about .NET MAUI: its two-way and one-way-to-source properties, the default property of each control, the one-way properties that the user changes anyway (`OneWayFieldsThatTheUserChanges`), the one-time ones (`OneTimeFields`), the ones that pick an item by position (`IndexFields`), and the major version those lists were made for. Its tests fail when a .NET MAUI update or `DefaultBindableProperties` changes them. MCTM013 doesn't report a one-way property in an app on a newer .NET MAUI major version.

Every diagnostic has a code fix where a change can repair the call. `MakeSetterAccessibleCodeFixProvider` edits the view model, so it has no Fix All.

MCTM007 is a suggestion (`Info`) to use Markup methods instead of an object initializer. The analyzer and its code fix share `InitializerConversionFinder`, so everything it reports has a fix, and the fix never changes the order in which properties are set. It uses a method that sets exactly one property, according to `MarkupMethodProperties`, so most new methods need no change here. A method for a single value, such as `Bold`, needs a line in the finder. A `Grid`'s row and column lists have their own rule, `GridDefinitionsReader`, which writes each new definition as the length that `RowDefinitions` or `ColumnDefinitions` takes. It runs before the general rules for lists and new collections, because a `RowDefinition` doesn't convert to a `GridLength`. A test creates every MAUI control with the initializer and with the calls and compares them, so it fails when a method does more than set its property. A `params` method for a collection needs its own row in `CreateRows` of that test, because the test doesn't create a collection's elements by itself.

MCTM011 is an error for an async handler that is passed to an `On<Event>` method without async overloads, because .NET MAUI uses what the handler sets as soon as the handler returns. The analyzer has no list of events: the missing overloads tell it. `OnEventMethods_WithoutAsyncOverload_AreTheEventsThatNeedTheirAnswerAtOnce` keeps the list. The code fix removes `async` when the handler has nothing to await, or adds the handler with `Invoke` and `+=` when the code sets nothing below its first `await`. It goes by the order of the code, not by what runs after what, so it also offers nothing for two `if` branches that each set a value and await. It offers nothing either when the handler has `#if` code for another platform, because that can hide such a value.

MCTM014 is an error for a template that creates a type its control can't show, because .NET MAUI throws an exception or doesn't show it. It also reports a function or a template given to `Header`, `Footer` or `EmptyView`, which show only its type name or nothing. `TemplateProperty` lists the .NET MAUI properties that take a template and the type each one needs. A test fails when .NET MAUI adds one that has no row. The code fix is offered only when the code says what was meant.

MCTM016 is a warning for a lambda of `ItemTemplateSelector` or `FuncDataTemplateSelector` that creates its templates itself, so the list can never reuse its rows.

MCTM017 is an error for a style that is made for another control, such as a `Style<Label>` on a `Span`. .NET MAUI applies such a style and only logs a warning: a setter for a property that both have usually works, and any other one is ignored or throws. On a `Span` the type is enough, because `Span.Style` is as new as the rule. On a `VisualElement` the style must also set a property that the control doesn't have, because other mismatches, such as a `Style<Entry>` on an `Editor`, work in apps today.

* `StyleForAnotherControlFinder` reads the type from `Style<T>` or `new Style(typeof(...))`, in the call or in the value of a readonly field or a property without a setter in the same project. It stays silent about the rest. MCTM007 uses it too, so its fix never writes a call that MCTM017 reports.
* The code fix never changes a shared style. It creates a copy for the control, without the setters of properties that the control doesn't have, and its title names them. Each fix gives exact text changes, because Fix All makes equal ones only once.
* Add a new setter method of `Style<T>` to `StyleRewriter`, or its styles get no fix, and to `FindMissingPropertyName` when it doesn't take a `BindableProperty`. Keep the style the last parameter of every `Style` method.
* `BindableProperties_OfUnrelatedControls_AreNeverSharedUnderAnotherNameOrType` checks after a .NET MAUI upgrade that a setter which the rule calls useless still is.

MCTM018 is an error for a `null` that is written in a call to Markup, given to a parameter that isn't nullable. The parameter's own type decides, so a new method needs nothing in the analyzer. So declare it right: nullable where null clears something or is left out, non-null where it throws, crashes later or does nothing. Check that in .NET MAUI's source, because its annotations are sometimes wrong and the generator copies them. `GeneratedSetters_ThatDoNotAllowNull_HaveAReason` fails for a generated setter whose parameter takes no null until you add the reason. `HandWrittenMethod_NullForANonNullParameter_ThrowsOrHasAReason` does the same for a hand-written method that doesn't throw for such a null. The code fix removes the call, or puts it into an `Invoke` with an `if` when one side of a condition is null. For such a condition that is the only item of a list method, it chooses between a list with the item and an empty one instead. `NullArgumentFinder` also names what the parameter's type doesn't show. It follows .NET MAUI's conversions to `ShellItem`, `ShellSection` and `ShellContent`, which throw for null, and no other conversion.

MCTM021 is an error for a `StaticResource` call whose resource has a type that the property, or `T`, can never take, because .NET MAUI ignores it or `StaticResource<T>` throws. It reads the keys that the project's C# and XAML define. It stays silent unless the project has an app class, every definition of the key has a known type that can't be used, and at least one of them is outside an element's own resources. `ResourceConversion` must match .NET MAUI's conversions: `CanSetProperty_EveryValueAndPropertyTypeThatMauiConverts_IsTrue` compares it with them, so run it after a .NET MAUI upgrade. The analyzer skips the C# files that .NET MAUI generates from XAML (`*.xsg.cs`), because it reads the XAML files themselves: check after an upgrade that the files still end like that. The analyzer finds the parameters `property` and `key` by name, and `bindable` for the fix that sets a style: keep them, or update the analyzer.

MCTM023 is an error for an item that .NET MAUI can't show in a menu, such as a `ToolbarItem` given to `Items` of a .NET MAUI menu, because the app throws when it builds the menu. It reports only the .NET MAUI types that the code shows are created: an app's own `IMenuElement` can have its own handler. `ControlsTypes_ThatAMenuCannotShow_AreMenuItemToolbarItemAndSwipeItem` keeps the list. The code fix creates a `MenuFlyoutItem` instead, only when the code still compiles and does the same.

MCTM024 is a warning for a class with `[RebuildOnHotReload]` that gets no rebuild after a Hot Reload, with the reason. The class needs a `Content` property and is `partial`, and its constructor, or one `void` method without parameters that doesn't await, sets `Content`. The rebuild runs what builds the UI in the constructor, and a method that sets `Content` as a whole; Release builds ignore the attribute. When the edited UI code throws, the page or view keeps its UI from before the edit and the exception is in the output. The hidden `__PreviousUI` holds what a page needs to get its old UI back. The XML docs of the attribute say what an app developer needs to know: keep them, these lines and the MCTM024 texts in line. The analyzer and the source generator share the files in `src/CommunityToolkit.Maui.Markup.SourceGenerators/HotReload`, so what the generator skips is what the analyzer reports. A partial class with a problem still gets the hidden interface and a `__RebuildContent` that only logs why nothing changes, and a class that inherits its rebuild gets one that calls the base class's. The copy of a class with a problem stays in its generated code without running, because .NET Hot Reload deletes a lambda that is no longer in the code and the views on screen still use it. That copy has to compile for every class, so it leaves out a statement that can't be copied (`RebuildChecks.CanBeCopied`). If it still has an error that the class's own files don't have, the generator leaves out all of its statements (`HasNewError`). Every class with generated code has `__RebuildContent`, `__startValues`, `__GetStartValues` and `__ListValuesOfOtherCode`, whatever the analysis finds. `ValuesOfOtherCode` decides what a new view takes over from the old one: values, children and content that code outside the copy set. A value is never taken over after an edit of the code that sets its start value. So when in doubt, let the edit win: `UiCode` and `ViewSettings` count code that could set the value too, such as a method that gets a layout with the view, and `StartValues` leaves out a property when the value comes from another library. In the library, `RemovedViewBindings` pauses the bindings of the views that leave the page: a `Picker` that loses its list would write `null` into the view model. The generated code has no `extern` method and no explicit interface implementation: .NET Hot Reload refuses an edit that adds or removes these, and then every later edit in the app. No test applies a real edit. So after a change of the generated code, run the Sample with `dotnet watch`, remove a view with an event handler as the first edit, cause and fix MCTM024, and add a page. Start with `RebuildAnalysis.cs`: its remarks name the class for each step, and the summaries in each file say what the file does. A code fix is offered only when its result compiles and gets past the reason, and there is none when moving or changing code would change what the app does.

The same analysis decides which pages run `OnDisappearing` and `OnAppearing` again around the rebuild: those whose `OnAppearing` uses a view that the rebuild creates again, unless running both methods once more would harm the app (`LifecycleMethods`): `OnAppearing` adds a handler to an event that nothing removes, or `OnDisappearing` cancels a `CancellationTokenSource` that the page never replaces. `LifecycleMethods` also finds an `OnSizeAllocated` that uses a new view, which runs right after the rebuild, and an `OnHandlerChanging` that builds the UI and cleans up, which runs instead of the copy, so `ValuesOfOtherCode` reads it as UI code too. Children that `OnAppearing` adds are only taken over when it doesn't run again. `RebuildOnAppearingTests` has one case for each way of using a view, and one for each `OnAppearing` that stays out. `CommunityToolkitMetadataUpdateHandler` decides which pages are on screen, and reads the attribute's arguments at run time.

`MCTM101` isn't an analyzer's. The compiler reports it for the obsolete `AppThemeColorBinding`, and `AppThemeColorBindingCodeFixProvider` renames the call to `AppThemeBinding`. The .NET 12 upgrade removes the method and its code fix.

### CommunityToolkit.Maui.Markup.UnitTests

NUnit tests for the library and the source generators' output: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests`. `EventMethodTests` finds the `On<Event>` methods in the DLL and runs each one, so it tests a new event too. `Mocks/RecordingSynchronizationContext` records what an async handler throws.

`Mocks/MockDeviceInfo` replaces the platform and the idiom for a test. .NET MAUI keeps one for the whole process, so mark the fixture `[NonParallelizable]` and restore it in `TearDown`.

### CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests

NUnit tests for both generators: `dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests`, and the same command under `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8`. `UPDATE_MARKUP_SNAPSHOTS=1` rewrites the checked-in snapshots; review the diff before committing it. `LibraryModeEventTests` runs the events generator against a small fake of a newer MAUI (`LibraryModeHost.RunOnFutureMaui`), and `EventCallErrorTests` checks the compiler errors for wrong `On<Event>` calls.

### CommunityToolkit.Maui.Markup.Benchmarks

BenchmarkDotNet benchmarks. Add one when a change can affect the speed of building or binding a view.

### samples

`samples/CommunityToolkit.Maui.Markup.Sample` is the sample app. Every new or changed feature shows up there.

## Markup API conventions

These come from the existing code in `src/CommunityToolkit.Maui.Markup`. Follow them so new methods feel like the old ones.

* **Fluent and generic.** An extension method takes the control as `this` and returns the same control, typed as the caller's type, so calls chain without a cast:

  ```csharp
  public static TBindable FontSize<TBindable>(this TBindable fontElement, double size) where TBindable : BindableObject, ITextStyle
  ```

* **Extend the most general interface or base type that every control with the property shares** (`ITextStyle`, `IText`, `BindableObject`, `VisualElement`, `ItemsView`), not one control at a time. Add a non-generic overload only for a type that doesn't share the interface, as `Span` and `SearchHandler` do for `FontSize`.
* **No `Set` or `With` prefix.** The method is named after the property it sets (`FontSize`, `Row`, `Column`), so a chain reads like a property list.
* **Typed bindings.** `Bind` and `BindCommand` take an `Expression<Func<TBindingContext, TSource>>` getter, or a `Func` getter plus `handlers` that name the properties to watch. `Bind` reads, and writes only through the `setter` you pass. `BindTwoWay` reads and writes the property that its `sourceProperty` lambda names, such as `static (MyViewModel vm) => vm.Name`; it is always two-way, and it throws for a lambda that names no property or field. They build .NET MAUI's `TypedBinding<TSource, TProperty>` in `SetTypedBinding`. Each `handlers` entry names one property to watch and returns the object that owns it: one entry per level of a nested path. The multi-bind methods take `BindingBase` arguments plus `Func` converters. `Bind` on a `DataTemplate` takes only a `BindingBase`: in a lambda template, the typed `Bind` already works. The string-path overloads carry `[RequiresUnreferencedCode]` because they are not trim safe (they are not `[Obsolete]`); don't add new ones. The analyzer for MCTM001 and MCTM002 reads the typed overloads' `getter`, `sourceProperty`, `source`, `parameterGetter` and `parameterSource` parameters and their `TBindingContext`, `TCommandBindingContext` and `TParameterBindingContext` type parameters by name: keep them, or update the analyzer (a test fails when one changes). MCTM008, MCTM010, MCTM012 and MCTM013 also read `setter`, `parameterSetter`, `mode`, `commandBindingMode`, `parameterBindingMode`, `convert`, `convertBack`, `converter`, `targetProperty`, `TBindable` and `TDest` by name.
* **Generated setters.** A setter for one MAUI property is not hand-written. Add an `[assembly: MarkupSetter(...)]` row to `MarkupSetters.cs` (for every property of a type, `[assembly: GenerateMarkupExtensions(typeof(...))]`); the build generates the method and its XML docs. An attached property is an `[assembly: MarkupAttached(...)]` row there: its method calls the owner's `Set<Name>` method and is named after the owner, without a trailing `Properties`, and the property (`HandlerDisconnectPolicy`). Combined setters, value shortcuts and setters that extend an interface stay hand-written. So does a setter whose parameter must not be null although .NET MAUI's property is nullable or has no nullable annotation, such as `RowDefinitions` on `Grid` (MAUI ignores a null collection and keeps the old rows), `DefaultFile` on `HybridWebView` (null crashes the app when the page loads) or `ItemsLayout` (null crashes .NET MAUI): the generated parameter would be nullable. The same goes for a setter for which .NET MAUI declares the wrong type, such as `Shadow` (null removes it, but MAUI declares it as never null) and `ToolTipText` (a string, but `ToolTipProperties.SetText` takes an object).
  * Method, receiver and parameter names are public API. Set them on the row where they differ from the property's, and never change them after they ship.
  * A hand-written class that gets generated methods is `partial`.
  * A `Color` or `Brush` property of an `Element` type also gets a `(light, dark)` method that follows the app's theme: once per property, without a row of its own, and also where a hand-written method sets the property (`Label.TextColor`). An attached color or brush gets one too when its row's receiver is an `Element` (`NavigationPageIconColor`). Its parameters accept null where the one-value method's parameter does. A `MarkupSkip` row leaves out the `(light, dark)` method too. `LightDarkMethodTests` finds and tests all of them. A type that isn't an `Element`, such as `SearchHandler`, gets none, because .NET MAUI never tells it that the theme changed.
  * After you add a row, update `GeneratedMethodTests` when the row needs it: a derived class in `CreateElement` for a new control type, a value in `CreateNewValue` for a new parameter type, and an entry in `renamedProperties` for a method that isn't named after its property. For a property that apps shouldn't set, such as one that a MAUI update adds to a type that is generated whole, add a `MarkupSkip` row with the reason instead.
  * Every new public Markup method, hand-written or generated, needs a call in the generator tests' `Snapshots/CallShapes.txt`, or `CallShapes_CoverEveryPublicMethod` fails. The generated `On<Event>` methods are the exception: all events have the same overloads, so the file has one event of each kind.
* **Templates.** A method for a `DataTemplate` or `ControlTemplate` property comes in two forms: one takes the template, one takes a `Func<object>` and has `[OverloadResolutionPriority(-1)]`. The generator writes both for a generated setter, also for an app's own controls; a hand-written method needs both too. `ItemTemplateSelector` is different: on an `ItemsView` it takes only a function that chooses a template, and on a layout it takes only a `DataTemplateSelector`. A new .NET MAUI template property needs a row in `TemplateProperty.cs`, so MCTM014 can check what its template creates. MCTM016 warns when a selector lambda creates its templates itself, because the list can then never reuse its rows.
* **Values work in every setter.** `OnPlatform`, `OnIdiom` and `StaticResource<T>` in `MarkupValues` return a plain value. Don't add an overload of a setter, or a method per property, for a platform, an idiom or a resource key.
* **Generated events.** An `On<Event>` method is not hand-written. `[assembly: MarkupEvents]` in `MarkupEvents.cs` makes the build generate the methods for every public event of .NET MAUI's bindable types, except gesture recognizers' events, obsolete or hidden events, and the few events of generic types that no method can take. A handler takes nothing, the event args (when they have a property to read), or the control and the event args, and each form also takes an async handler unless the event's row says otherwise. Only `Shell`'s async `OnNavigating` methods (`ShellExtensions.cs`) and the typed `OnBindingContextChanged` methods (`BindableObjectExtensions.Events.cs`) are hand-written.
  * Add an `[assembly: MarkupEvent(...)]` row for what the event's declaration doesn't say: `HasAsyncMethods = false` when .NET MAUI uses what the handler sets as soon as it returns, `IsWeak = true` when .NET MAUI keeps the handlers in a `WeakEventManager`, and `Remarks` for the XML docs.
  * An async handler for an `On<Event>` method without async overloads is an MCTM011 error. A hand-written async overload goes in the same `<Type>Extensions` class (`ShellExtensions`), because the analyzer looks for it there.
  * When a .NET MAUI upgrade adds an event, `EventMethodTests` fails and names it. Read what .NET MAUI does right after it raises the event, and add a row if it needs one. Check that .NET MAUI passes the control as the sender: the generated methods cast it, and the tests can't see it, because they raise the event themselves. Then update the lists and the count in `EventMethodTests` and, after `HasAsyncMethods = false`, the list in `AsyncEventHandlerAnalyzerTests`.
  * When .NET MAUI makes an event obsolete or hides it, its generated methods go away, and `EventMethodTests` names it too. If they have shipped, keep them by hand in the `<Type>Extensions` class, marked `[Obsolete]`, until the next .NET major version.
* **Generated text alignment.** The methods for MAUI's controls and `SearchHandler` are public in the DLL: `TextJustify`, `TextStart`, `TextEnd`, `TextTop`, `TextBottom`, `TextCenter`, `TextCenterHorizontal` and `TextCenterVertical` in `<Type>Extensions`, and `TextLeft` and `TextRight` in `<Type>TextAlignmentExtensions`, which exists only in the `CommunityToolkit.Maui.Markup.LeftToRight` and `.RightToLeft` namespaces, with opposite mappings, like `ViewExtensions`' `Left` and `Right`. Each method sets `HorizontalTextAlignment` or `VerticalTextAlignment`, or both (`TextCenter`), and returns the control. For app classes that implement `ITextAlignment` directly, the packed generator emits `TextAlignmentExtensions_<ClassName>`, `public` when other assemblies can see the class and `internal` otherwise. Classes with the same simple name each get a class named after their full name. A private, protected or file-local class, or one nested in a generic class, gets none. The generator leaves out the methods for an alignment property that has no setter generated code can use. For an unsealed generic class such as `Box<T>`, each method also has a version that takes and returns `Box<T>`, so calls need no type arguments. Change the generator, never its output.
* **Keep legacy overloads apart.** String-path bindings sit in `BindableObjectExtensions.Obsolete.cs` and `StringGesturesExtensions.cs`. They carry `[RequiresUnreferencedCode]`, not `[Obsolete]`, so apps that call them get IL2026 when they publish trimmed. Never call them from new code.
* **Return the same instance.** Hand-written methods don't null-check the object they extend. Delegate arguments they store or call get `ArgumentNullException.ThrowIfNull` (`Invoke`, `Bind`, `BindTwoWay`, `BindCommand`), or go to a constructor that throws (`TapGesture`, `ItemTemplate`, `ItemTemplateSelector`), and the generated text-alignment methods also check the control. A setter that is hand-written because its value must not be null checks that value too (`RowDefinitions` with a collection or text).
* **Null.** A parameter is nullable when null clears something or is left out, and non-null when it throws, crashes later or does nothing. A null for a non-null parameter is an MCTM018 error, so a missing `?` stops working code from building, and a wrong one lets a null through that crashes the app. Check .NET MAUI's source, not its annotations. A new list method takes null items only where .NET MAUI accepts or ignores them.

### Logic in every binding

Every binding method accepts logic in each getter and setter it has, not only a plain property such as `vm.Name`. That covers `Bind`, `BindCommand`, `BindTapGesture`, `BindSwipeGesture`, their parameter getters and setters, and every binding method added later, hand-written or generated. String-path overloads and overloads that take `BindingBase` objects have no getter, so the rule doesn't apply to them. The rule is about what a method accepts: an app may still bind a plain property.

```csharp
// Updates when either name changes
new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => $"{vm.FirstName} {vm.LastName}");

// Switches the command when IsVip changes
new Button().BindCommand(static (CustomerViewModel vm) => vm.IsVip ? vm.VipCommand : vm.OrderCommand);

// Has logic in both directions
new Entry().Bind(Entry.TextProperty,
	static (PersonViewModel vm) => $"{vm.Age}",
	static (PersonViewModel vm, string? text) =>
	{
		if (int.TryParse(text, out var age))
		{
			vm.Age = age;
		}
	});
```

A PR that adds or changes a binding method:

* Accepts logic in every getter and setter of that method. Never add a method or an overload that takes only a plain property path, or a check that refuses logic.
* With an expression getter, watches every property that the getter reads from the binding context, so the control updates when any of them changes. With a `Func` getter, the caller names those properties in `handlers`.
* Has a test with logic in each getter and setter. One test can cover several methods, for example all generated ones.

When you review a PR, a new or changed binding method that breaks one of these points is a finding.

**Exceptions:**

* The `sourceProperty` lambda of `BindTwoWay` names the property that Markup reads and writes, so it takes no logic. For logic in both directions, use `Bind` with a getter and a setter, or pass `convert` and `convertBack` to `BindTwoWay`.
* C# doesn't allow `?.` (CS8072), `switch` expressions (CS8514) and `is` patterns such as `is null` and `is not null` (CS8122) in an expression getter. Use `?:`, `== null` and `!= null` there. For longer logic, use `convert`, or a `Func` getter with `handlers`.
* With #560, a getter that calls a method, such as `vm.GetFullName()`, updates after every change of the object that the method is called on or gets as an argument. Markup can't see that a method reads another object, so read that object's properties in the getter.
* A getter that returns the item itself (`static (PersonViewModel vm) => vm`) takes no setter, because it has no property to write to. A getter that uses a span, such as `Contains` on an array, throws. Use `Enumerable.Contains`.

**Until the pull request for Proposal #560 is merged,** an expression getter with logic or a method call still throws `InvalidOperationException`, also in a new method or overload. `BindTwoWay` has no overload with a getter and a setter. Markup also doesn't call a setter for every edit: it skips it when the getter already returns the new value, or when an object on the getter's path is null. Until then, a PR doesn't have to make a getter accept logic, add tests with logic, or change when a setter runs. It must not add a new limit on logic. That pull request removes this paragraph and updates every other mention of #560 in the guidance files and the PR template.

## Keep the guidance in sync with CommunityToolkit.Maui

The guidance files in this repository (`CONTRIBUTING.md`, `AGENTS.md`, `CLAUDE.md`, `.editorconfig`, `.github/copilot-instructions.md`, `.github/instructions/*`, `.github/prompts/*`, the PR template and the issue forms) follow [CommunityToolkit.Maui's](https://github.com/CommunityToolkit/Maui). CommunityToolkit.Maui is the source and is usually ahead.

* Before you change guidance here, compare it with CommunityToolkit.Maui's `main` and pull in what changed.
* A rule you add here must also be added to CommunityToolkit.Maui, unless it is specific to Markup's C# extension methods (the "Markup API conventions" above).
* The same goes for the Claude rules: `CLAUDE.md` and each maintainer's local Claude memory for this repository follow CommunityToolkit.Maui's. Markup-only additions go back there unless they are Markup-specific.

## Trimming and NativeAOT

The library must stay fully trim-safe and NativeAOT-safe. Every `IL2xxx`, `IL3xxx` and `IL4xxx` warning is a build error, so avoid reflection on unannotated types and string-path bindings, and do not add `[RequiresUnreferencedCode]`, `[RequiresDynamicCode]` or trim or AOT (`IL`) warning suppressions. See [the trimming and NativeAOT instructions](.github/instructions/trimming-aot.instructions.md) for the rules and how to check your change locally with one command: `pwsh eng/trim-audit/run.ps1`.

## Contributing Code - Best Practices

### Supported .NET and C# versions

The library targets one .NET version. We don't guarantee backwards compatibility beyond that version, and that includes its C# version.

* Code, tests, docs and release notes cover the targeted .NET version and the C# version that ships with it. They don't cover an older .NET version or an older `LangVersion` setting.
* When a change needs a newer C# feature, it isn't a breaking change for that reason, and it needs no note for older language versions.
* When you review a PR, don't ask for support, tests or notes for older versions.

### Mark OS-version limits with [SupportedOSPlatform]

When a feature needs a newer OS version than the library's minimum for that platform, mark its public API with `[SupportedOSPlatform("<platform><version>")]`. The platform compatibility analyzer (CA1416) then warns developers whose apps target older versions at build time, instead of failing at run time. `net11.0` code can call platform-attributed APIs, so the rule applies even though Markup has no platform-specific API today.

* **Cover every way in:** extension methods, static wrappers and any public type or member that reaches the limited code, with the same version as the runtime check.
* **Spell it in lowercase,** `<platform><version>` as in Microsoft's documentation (`android33.0`, `ios17.0`). The analyzer ignores case, so older capitalized spellings still work.
* **No `#if` placement.** The library has no platform target frameworks, so the attribute goes on the shared declaration. A `[SupportedOSPlatform]` list makes the API unsupported on every platform it does not name, so also name every other platform the API supports, without a version: `[SupportedOSPlatform("android33.0")]`, `[SupportedOSPlatform("ios")]`, `[SupportedOSPlatform("maccatalyst")]`, `[SupportedOSPlatform("windows")]`.
* **Keep the runtime check and the documented failure,** because callers can suppress the warning: for example `OperatingSystem.IsAndroidVersionAtLeast(33)` and the exception that the API documents.
* **State the minimum in the XML docs.**
* **Add no CA1416 warning and no suppression** in library or Sample code. Guard the call instead.
* **Test both sides of the version** where a test can set it.

### Code Formatting

`EnforceCodeStyleInBuild` is on, so style problems fail the build. A nightly bot runs `eng/format.ps1` and opens a pull request with the result, so you don't have to run it. To format your code yourself, run the script. It runs [`dotnet format`](https://learn.microsoft.com/dotnet/core/tools/dotnet-format) on the sample solution (it contains the Sample and every `src` project), and then puts members in order:

```bash
pwsh eng/format.ps1           # format every project
pwsh eng/format.ps1 -Verify   # change nothing; fail if a file needs formatting or reordering
```

Please use the script instead of a plain `dotnet format`. The script passes `--exclude-diagnostics CS0612 CS0618 CS0672 CS1062 CS1064 CA1416`. The CS exclusions are required because, without them, `dotnet format` applies Roslyn's "Add `[Obsolete]`" code fix for these compiler warnings (see [dotnet/format#1230](https://github.com/dotnet/format/issues/1230)), adding the `[Obsolete]` attribute to every member that uses (CS0612, CS0618, CS1062, CS1064) or overrides (CS0672) an obsolete API. CA1416 is excluded because `dotnet format` can't fix it, so `-Verify` could never pass. Excluding these diagnostics only affects `dotnet format`; builds still report the warnings.

Build the solution before `-Verify`, or `dotnet format` reports errors for the code that the source generator hasn't written yet. `-Verify` also reports members that the code fix can't move, such as one next to a `#if` or `#pragma` line, until someone puts them in order by hand.

For the member order, the script references `StyleCop.Analyzers` ([eng/member-order.props](eng/member-order.props)) for its own run only and restores the projects without it afterwards. No project references StyleCop, so builds, IDEs and pull request CI don't report its warnings.

### Member order

Write members in order from the start: by kind (fields, constructors, finalizers, delegates, events, enums, interfaces, extension blocks, properties, indexers, conversion operators, operators, methods, nested types), then by access level, static before instance, readonly fields first. The full order, and how to keep members that must not move, are in [Element Positioning](.github/instructions/codestyle.instructions.md#element-positioning).

In a review, don't comment on member order or formatting: the nightly bot fixes them, so they never block a pull request.

### Comments

* Write code that reads like a book: the names of types, members and variables should tell the reader what the code does.
* Don't write a comment that explains *what* the code does. If the code is hard to follow without one, rename things or extract a well-named method instead.
* Write a comment only to explain *why*: a decision that is not intuitive, a platform quirk or workaround (link the issue), an ordering or timing constraint, or code that looks unexpected or out of scope but is needed.
* XML documentation comments on public APIs are different: they document the API for its callers, so every public API keeps them.

e.g.

```csharp
// Avoid - the comment repeats what the code says
// Check whether the user can retry
if (attempts < 3 && !isCancelled)
{
	await RetryAsync(token);
}

// Prefer - the names say what the code does
var canRetry = attempts < maximumAttempts && !isCancelled;
if (canRetry)
{
	await RetryAsync(token);
}

// Prefer - a comment that explains why
// AVPlayerItem reports an indefinite duration until its asset has loaded, so wait for ReadyToPlay before reading it
await readyToPlaySource.Task.WaitAsync(token);
var duration = playerItem.Duration;
```

### Debug Logging

* Always use `Trace.WriteLine()` instead of `Debug.WriteLine` for debug logging because `Debug.WriteLine` is removed by the compiler in Release builds

### Methods Returning Task and ValueTask

* Always include a `CancellationToken` as a parameter to every method returning `Task` or `ValueTask`
* If the method is public, provide the default value for the `CancellationToken` (e.g. `CancellationToken token = default`)
  * If the method is not public, do not provide a default value for the `CancellationToken`
* Use `CancellationToken.ThrowIfCancellationRequested()` to verify the `CancellationToken`

### Await every Task and ValueTask

Await every `Task` and `ValueTask`, so that no task can fault without anyone knowing. This applies to tests too: an unobserved fault hides a failing test.

**Allowed:**

* `await` the task where it starts, return it so the caller awaits it, or keep it in a local and await it later in the same method, for example with `Task.WhenAll`.
* Rarely, keep it in a field and await it later, for example in the next call or in `DisposeAsync`. Await the old task before anything overwrites the field.
* From code that can't await, such as a synchronous callback, call the internal `SafeFireAndForget` extension. It awaits the task and hands any fault to `onException`. Library code passes a handler that takes `Exception`, never the `SafeFireAndForget<TException>` overload: a fault that no handler takes crashes the app. Add it to this repository when you first need it.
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
// Don't - if DisposeAsync faults, nobody knows
_ = Task.Run(() => resource.DisposeAsync());

// Don't - this awaits the Task<ValueTask>, not the ValueTask, so its fault is lost
await Task.Run(() => resource.DisposeAsync());

// Do - start it now, await it later
var disposeTask = Task.Run(async () => await resource.DisposeAsync());
// ...
await disposeTask;

// Do - from a synchronous callback that can't await
LoadImageAsync(source).SafeFireAndForget(static ex => Trace.WriteLine(ex));
```

### Enums

* Always use `Unknown` at index 0 for return types that may have a value that is not known
* Always use `Default` at index 0 for option types that can use the system default option
* Follow naming guidelines for number (singular, not plural)... `SensorSpeed` not `SensorSpeeds`
* Assign values (0,1,2,3) for all enums

### Naming Conventions

Names tell the story of the code, so it needs no comment that says *what* it does. Apply these rules to code you add or change. Don't rename code you aren't otherwise changing.

* **A name explains itself.** A developer understands what it is or does from the name alone, without reading its code or XML docs. Reviewers flag a name that needs its code or docs to be understood.
* **Methods, `Action`s and `Func`s are verbs** that describe both the action they do and the result they return.
  * `GetOrCreate(view, property)`, not `For(view, property)`
  * `StartAnimationAndGetOriginalValue(currentValue)`, not `Start(currentValue)`
  * A method that handles an event keeps the .NET `On<EventName>` form, such as `OnRegexPropertyChanged`. A callback passed as a parameter is still a verb: `handleFrame`, not `onFrame`.
  * Name every delegate for what calling it does, wherever it is stored (parameter, field, property or local): `runTest`, `getExpectedHeight`, `cancelTheLatestTransition`, not `test`, `height`, `cancellation`. A delegate is a verb even where other fields, properties and locals are nouns.
  * A delegate that returns a `bool` asks a question, like the method `IsLatest(animationId)`: `isRowExpanded(index)`, not `rowsAreOpen`.
* **Public extension methods are the exception.** They are named after the property they set, not with a verb (see [Markup API conventions](#markup-api-conventions)): `FontSize`, not `SetFontSize`. A method that adds an event handler is named `On<Event>`, after the event: `OnClicked`.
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
* **Events say when they are raised:** past tense after a change (`MediaFailed`, `ExpandedChanged`), the -ing form just before one, paired with its past-tense event (`ExpandedChanging`). Never use a `Before` or `After` prefix.
  * `ExpandedChanging`, then `ExpandedChanged`
* **Union types (C# 15) are named like any other type.**
  * Use a noun for what the cases have in common, such as `Pet`. Never add a `Union` suffix.
  * When the cases are a result and its failure, and the success case already has the concept's name, use `<Success>Or<Failure>`, such as `PopupResultOrException`.
  * Never start a type name with `Try`. `Try` is reserved for methods: Try-Parse methods, and async Try methods that return a result-or-failure union.
* **In public API, read each new name the way an app developer sees it in IntelliSense.**
  * Expose one fact, not two members whose values always go together or follow from each other: one `State`, not `OldIsExpanded` and `NewIsExpanded`, which always hold opposite values.
  * When a `bool` reads well for only one of its values, use an `enum` that names each case: `LoadState.Failed`, not `IsLoaded == false`.
  * Members that belong together read the same way: `ExpandingLength` and `CollapsingLength`, not `ExpandingLength` and `CollapseLength`.
* **A test method's name states the behavior it checks and the result it expects.**
  * `Bold_DerivedLabel_SetsFontAttributes`, not `FontSizeTest`

### Property Names

* Include units only if one of the platforms includes it in their implementation. For instance HeadingMagneticNorth implies degrees on all platforms, but PressureInHectopascals is needed since platforms don't provide a consistent API for this.

### Units

* Use the standard units and most well accepted units when possible. For instance Hectopascals are used on UWP/Android and iOS uses Kilopascals so we have chosen Hectopascals.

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

* Don't use the empty property pattern `is { }` (e.g. `x is { } value`, or `{ Parent: { } parent }` inside another pattern) to check for a non-null value. It doesn't read well.
* Use a **type pattern** (`x is Type value`) instead, with the expression's exact type (for a nullable value type `Size?`, `is Size size`): it both confirms the type and binds the value, and reads clearly.
* For a pure non-null check with no binding, use `is not null` (see [Null checking](#null-checking)).

e.g.

```csharp
// Don't - the empty property pattern doesn't read well
if (someColor is { } color && color != Colors.Transparent)
{
}

// Do - a type pattern reads clearly and binds the value
if (someColor is Color color && color != Colors.Transparent)
{
}
```

### Keep view hierarchies flat

Every layout level costs a measure and an arrange pass each time the layout changes, on every platform, and lists pay it for every item. Code that builds UI, including the Sample app, follows the same rule:

* Don't wrap a view in a `ContentView`, `Grid`, `Border` or `StackLayout` only to clip, pad, color or position it. Set the property on the view itself, or on the layout that already holds it.
* Changing the depth of the view tree that a shipped extension method builds is a behavior change: app code that walks `Parent` sees it. List it in the PR description.

### Culture

Always test Turkish (`tr-TR`), Azerbaijani (`az-Latn-AZ`) and a comma-decimal culture. Turkish case-maps `i`/`I` to `İ`/`ı`, so culture-default casing and comparison corrupt ASCII keywords, and its comma decimal turns `"3.5"` into 35.

* Machine strings (keywords, enum names, binding paths, URLs, generated code, dictionary keys) use `Ordinal`/`OrdinalIgnoreCase`, `ToLowerInvariant`/`ToUpperInvariant`, `CultureInfo.InvariantCulture` and `FormattableString.Invariant`. Only user-visible text uses the current culture.
* Both source generators run in the developer's culture, so everything they emit must be invariant.
* Every culture-taking API gets tr-TR test cases, both with a passed culture and with `CurrentCulture`/`CurrentUICulture` set and restored.
* Before every push that touches strings, numbers or cultures, run all three test projects once more under Turkish. On macOS or Linux: `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8 dotnet run -c Release --project <test project>` for `src/CommunityToolkit.Maui.Markup.UnitTests`, `.SourceGenerators.UnitTests` and `.Analyzers.UnitTests`. There is no CLI culture switch; inside a test use NUnit `[SetCulture("tr-TR")]` and `[SetUICulture("tr-TR")]` (`BaseTestFixture` restores both cultures).
* See [.github/instructions/culture.instructions.md](.github/instructions/culture.instructions.md).

### Source generators

A source generator runs in the developer's IDE and in every build of their app, so a slow one slows down every app that uses the toolkit. New generators, and the parts of existing ones that you change, follow the C# team's [Incremental Generators Cookbook](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.cookbook.md) and our own rules:

* **Find code through a marker attribute** with `ForAttributeWithMetadataName`. Never search the app for classes that implement an interface or derive from a base class: that check runs for every class after every edit.
* **Pass comparable values:** `record`s with text, `bool`s, numbers and `EquatableArray<T>`. No symbols, syntax nodes, locations or compilations.
* **Write plain text.** Don't build `SyntaxNode`s, and don't call `NormalizeWhitespace`.
* **Report problems in a separate analyzer,** with a code fix.
* **Prove it with tests:** the output compiles, and an unrelated edit reuses every cached output.

Generators that don't follow these rules yet are listed in [#621](https://github.com/CommunityToolkit/Maui.Markup/issues/621). See [.github/instructions/source-generators.instructions.md](.github/instructions/source-generators.instructions.md) for all rules and the reasons.

### Obsolete APIs

* When you obsolete an API, name its replacement in the `[Obsolete]` message and say that it will be removed in the next .NET major release.
* Remove `[Obsolete]` APIs only in the .NET major upgrade (for example the move to .NET 12), together with their tests, Sample usage and docs. Never in a minor or patch release.
* List every removed API under "Breaking changes and release notes" in the PR description.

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

Please avoid adding new code that throws a `NotImplementedException`. According to the [Microsoft Docs](https://docs.microsoft.com/dotnet/api/system.notimplementedexception), we should only "throw a `NotImplementedException` exception in properties or methods in your own types when that member is still in development and will only later be implemented in production code. In other words, a NotImplementedException exception should be synonymous with 'still in development.'"

In other words, `NotImplementedException` implies that a feature is still in development, indicating that the Pull Request is incomplete.

### Bug Fixes

If you're looking for something to fix, please browse [open issues](https://github.com/CommunityToolkit/Maui.Markup/issues).

Follow the style used by the [.NET Foundation](https://github.com/dotnet/runtime/blob/master/docs/coding-guidelines/coding-style.md), with two primary exceptions:

* We do not use the `private` keyword as it is the default accessibility level in C#.
* We will **not** use `_` or `s_` as a prefix for internal or private field names
* We will use `camelCaseFieldName` for private and protected fields, both instance and static, and `PascalCaseFieldName` for public and internal fields, constants included

Read and follow our [Pull Request template](https://github.com/CommunityToolkit/Maui.Markup/blob/main/.github/PULL_REQUEST_TEMPLATE.md)

### Proposals

To propose a change or new feature, review the guidance on [Submitting a New Feature](https://github.com/CommunityToolkit/Maui.Markup#submitting-a-new-feature).

* A new feature or API change starts as a Discussion; once it's approved, open a Proposal issue with the [feature proposal issue form](.github/ISSUE_TEMPLATE/open-a-new-feature-proposal.yml) and fill in every field, in the form's order. Blank issues are disabled.
* The form adds the `new` and `proposal` labels and puts the issue on the [CommunityToolkit project board](https://github.com/orgs/CommunityToolkit/projects/15). Keep both.
* Open a PR only after the Proposal is championed and approved (README, Submitting a New Feature).

#### Non-Starter Topics

The following topics should generally not be proposed for discussion as they are non-starters:

* Large renames of APIs
* Large non-backward-compatible breaking changes
* Platform-Specifics which can be accomplished without changing the .NET MAUI Community Toolkit
* Avoid clutter posts like "+1" which do not serve to further the conversation, please use the emoji responses for that
