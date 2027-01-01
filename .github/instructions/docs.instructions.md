---
description: 'Documentation: every change to public API or behavior has a docs pull request in MicrosoftDocs/CommunityToolkit. Which pages it changes, the format of a page, the rules for samples and text, and how to review it'
applyTo: 'src/CommunityToolkit.Maui.Markup/**,src/CommunityToolkit.Maui.Markup*.SourceGenerators/**,src/CommunityToolkit.Maui.Markup.SourceGenerators.Internal/**,src/CommunityToolkit.Maui.Markup*.Analyzers/**,src/CommunityToolkit.Maui.Markup*.Analyzers.CodeFixes/**,src/**/*Extensions.cs,Directory.Build.props'
---

# Documentation of C# Markup

Every pull request that adds, changes or removes public API or behavior has a docs pull request in [MicrosoftDocs/CommunityToolkit](https://github.com/MicrosoftDocs/CommunityToolkit), under `docs/maui/markup/`. This file is the single source of truth for its format, for contributors, coding agents and code reviewers (including Copilot). It is only for Markup: CommunityToolkit.Maui's docs have their own format.

**Strict for what exists today, flexible for what is new.** The tables and lists in this file name what exists today. When they name your kind of page or change, follow them exactly. For something new that they don't name, see "When something new doesn't fit".

**The rules are for what you add or change.** You don't have to correct the rest of a page. For a small change to an existing page, such as a new method, these four sections are usually enough: "Which pages a change needs", "Samples", "Text" and "The docs pull request". When you add a heading, also read "Format of a control, layout or page type".

## How the docs are organized

The docs are organized by what a developer looks for, never by the library's classes or files. A developer who wants to know how to make a button searches for "Button", not for `ElementExtensions`.

| Folder or page under `docs/maui/markup/` | Holds |
| --- | --- |
| `markup.md` | The overview. "Controls, layouts and pages" links every page, and "Find a method" lists the methods with their pages. |
| `dotnet-hot-reload.md` | Hot Reload |
| `controls/<control>.md`, `layouts/<layout>.md`, `pages/<page>.md` | One page per control, layout and page type, for example `controls/button.md`. It answers everything about that control. Types that belong together share a page: all shapes are on `controls/shapes.md`, `SwipeItem` is on `controls/swipeview.md`, `ToolbarItem` is on `pages/toolbar.md`, and `MenuBarItem`, `MenuFlyoutItem` and `KeyboardAccelerator` are on `pages/menus.md`. |
| `size-and-position.md`, `text-and-fonts.md`, `appearance.md`, `styles.md`, `theming.md`, `resources.md`, `accessibility.md` | Look and feel, for every control |
| `bindings.md`, `relative-bindings.md`, `commands.md`, `events.md`, `gestures.md`, `assign-and-invoke.md`, `converters/*.md` | Bindings, commands and events, for every control |
| `custom-controls.md` | The app's own controls, and controls of other libraries that this library has no methods for |
| `default-bindings.md`, `generate-markup-extensions.md`, `diagnostics.md`, `obsoletions.md` | Bindings without a property name, the methods that `[GenerateMarkupExtensions]` generates, analyzer rules (`MCTM...`) and obsolete API. When a page isn't on `main` of the docs repository yet, look for it in the open docs pull requests before you create it. |

* Never add a page for a class that only holds extension methods, such as `label-extensions.md` for `LabelExtensions`.
* **Say it in both places.** A method that many controls have is explained on its general page and on the page of each control where developers look for it. Repeating is wanted: nobody should have to open a second page to finish a task.
* **One page becomes two** only when a part has a name of its own that developers search for, such as the toolbar on `pages/contentpage.md`, and needs more than one section. The new page goes in the folder and the menu group of the old one, and the old page keeps the heading, a short sample and a link. The icon or the commands of a button never get a page of their own.
* Text that is the same on every control page is in `docs/maui/includes/markup-*.md`. Change it there, never on one page only. A page about a control uses `markup-setup.md` after the first sample, `markup-size-margin.md` under "Size and margin" (`markup-size-margin-padding.md` when `Padding` has an effect on the control on every platform) and `markup-position.md` under "Position".
* A new page gets an entry in `docs/maui/TOC.yml`, in its group. "Controls", "Layouts" and "Pages" are in alphabetical order. In the other groups, put it next to the page that it belongs to.
* When a page moves or goes away, delete the old file and add a redirect to `.openpublishing.redirection.json` in the root of the docs repository, in the same pull request. Keep the anchors that other pages and the analyzers link to (`#mctm001`). When the text behind an anchor moves to another page, add `<a id="old-anchor"></a>` with a link to the new place under `## Moved from this page`, the last heading of the page.

## Which pages a change needs

| The code change | The docs change |
| --- | --- |
| A new method for one control | The control's page: a section or table row that shows it, and its row in the Properties table. Also its row in "Find a method" on `markup.md`, and on a general page that lists which controls have such methods, such as `text-and-fonts.md`. Then search `docs/maui` for the property's name, and correct every sentence that says that there's no method for it. |
| A new method for many controls | The general page about its topic, the page of every control where it matters, and its row in "Find a method" on `markup.md`. When no general page is about its topic: for up to four controls, their pages are enough, and the row links all of them. For more, add a general page, as the row about a new feature says. |
| The first methods for a control, layout or page type that has no page | A new page in the format below, its entry in `TOC.yml`, and its link in "Controls, layouts and pages" on `markup.md` |
| A new feature that isn't about one control, such as `[GenerateMarkupExtensions]` or data templates | A section on the general page that it belongs to. When no page fits, a new general page (see "When something new doesn't fit"), with its entry in `TOC.yml`, its name in the first table of this file, and its link on `markup.md`, in "Find a method" when it has methods. |
| A new namespace (also a class for `using static`), or a type that moves to another namespace or package | The list of methods that need one more line, under "Find a method" on `markup.md`, and the `using` lines as "Samples" says. After a move: every page with the old line or package, and one sentence that names the last release before the move. |
| A new package, setup call or option | `docs/maui/get-started.md` (one tab per package) and "NuGet package" on `markup.md`. A page that needs another package, for the control or for its methods, names it right after `markup-setup.md`. |
| A new event method | `events.md`, and the Events section of the control's page |
| A new or changed diagnostic | `diagnostics.md`, with the id as the anchor |
| Changed behavior | Every page that describes the old behavior. Search `docs/maui` for the method's name: the shared texts in `includes` have it too. |
| The package needs a newer .NET or .NET MAUI version | `docs/maui/index.md` ("Supported versions") and the Markup tab of `docs/maui/get-started.md`: name the version, and say what to change in the project file. When .NET MAUI adds properties to a control or makes them obsolete: also the Properties tables and "Find a method", because the build generates methods for some controls. |
| A fix for a bug that a page mentions | The page describes the fixed behavior instead. Search `docs/maui` for the issue number. |
| A fix after which the code does what the docs already say, or a change that app developers don't notice (tests, CI, refactoring) | None, and no docs pull request. Write "not needed" and the reason in the PR checklist. |
| A sample page or source file that moves or gets another name | The links to it. Search `docs/maui` for the old path. |
| An obsolete or removed API | `obsoletions.md`, and no sample on any page uses it any more. Put `<a id="MCTM102"></a>`, with the id of the obsolete warning, above the heading: the compiler's link has capital letters, and the automatic id of a heading doesn't. |

When a change adds a project that ships in a package, add its folder to `applyTo` at the top of this file and to the path globs in `.github/release-profile.md`.

## When something new doesn't fit

Use these steps only for something new that no table row above covers, or when a row sends you here. A new control, layout, page type or diagnostic always has a row, whatever its name, namespace or package.

1. **Page.** Something that developers look for by its own name gets its own page. Types that are only used together share one. A small addition is a section on the page that it belongs to.
2. **Place.** Use the folder and the menu group with the pages that are most like it, such as `pages/` for a window. When none fits, put the page directly under `docs/maui/markup/`, with its own menu entry. Several such pages that belong together get a group.
3. **Format.** A page about a type has the format of a control page, and a page about a topic has the format of a general page. Leave out what doesn't apply, and add a section only for something that no part covers.
4. **Everything else** in this file applies unchanged.
5. **Make it a rule.** Add a row for the new kind to the tables of this file, so that the next page like it has a fixed place and format. Do it in the code pull request, or in its own pull request when no code changes. Never change an existing row to make your page fit. In the docs pull request, name the page that was your model, and say what differs and why.

## Format of a control, layout or page type

Use `controls/button.md` as the model, not the docs repository's `.template.md`, which has other headings. Front matter: `title: <Control> in C# Markup - .NET MAUI Community Toolkit`, `author: <your GitHub user name>`, a `description` of one or two sentences with the words that developers search for, and `ms.date: <MM/DD/YYYY>`. The file name is the control's name in lower case, without hyphens (`searchbar.md`). Then one `#` heading, `# <Control> in C# Markup`, and these parts in this order. Leave out a section that doesn't apply, but never change the order or the headings:

1. A finished sample: a complete page class with its small view model (for something outside a page, such as a window, the class that creates it), something a real app has, usually 30 to 50 lines and never more than 60. Then:
   * a picture of it with alt text that says what it shows
   * the sentence from the Button page that says that methods return the control, and that properties without a method go in the braces
   * `[!INCLUDE [NuGet package](../../includes/markup-setup.md)]`
2. Sections about the control's own content or value ("Items", "Placeholder", "Selection").
3. `## Bindings`, `## Commands`, `## Events`
4. `## Text and fonts`
5. Sections about the control's own look ("Icon", "Border and corners").
6. `## Colors`, `## Size and margin`, `## Position`, `## Light and dark theme`, `## Styles`, `## Disable or hide`, `## Accessibility and UI tests`
7. `## Properties`: a table (or several, when the page is about several types) with every property that the control declares or gets from a base type that only some controls have (such as `ItemsView`, `InputView`, `Layout` or `Page`), in alphabetical order, with its type and how to set it in C# Markup. Leave out obsolete properties. Say in one sentence above the table where the properties come from. Properties that every control has, such as `Margin`, aren't in it. Attached properties that a layout gives to its views, such as `Grid.Row`, go in a second table below it, as on `layouts/grid.md`.
8. `## Examples`, `## API`, `## See also`. Every page has all three. When the sample app doesn't use the control, `## Examples` links the folder with the sample pages, as on `controls/border.md`.

General pages have the same front matter, with the topic in the place of the control, and hyphens in the file name (`size-and-position.md`). They start with what the reader can do and one good sample. Then they have one heading per method, small group of methods or task, and say which controls have each method. They end with `## Examples` (when the sample app shows it), `## API` and `## See also`. `diagnostics.md` and `obsoletions.md` are different: they start with a table of all ids instead of the sample, have one heading per id that shows how to fix the code, and end with `## See also`.

## Samples

* **Compile and run every sample that you add or change** with the code of your pull request, or with the released package when you fix the docs of a released version. Check that it does what the text says: change the control and look at the view model, change the view model and look at the control, run the command. "It compiles" isn't enough. Wrong samples are the most common mistake in docs.
* Write what a real app has: a sign-in page, a settings page, a shopping cart. No `Foo`, no placeholder text.
* Show the shortest correct C# Markup. Properties without a method go in the braces after `new`.
* **Show the `using` lines** that a new .NET MAUI app doesn't have. The finished sample has `using CommunityToolkit.Maui.Markup;`, and later samples don't have to repeat it. Every sample that needs another namespace shows it at the top, for example `using static CommunityToolkit.Maui.Markup.GridRowsColumns;` or `using Microsoft.Maui.Controls.Shapes;`.
* Use only what the reader has: nothing from the sample app, such as `BaseContentPage` or `AppStyles`, and nothing `internal`. When a short sample uses a type that it doesn't show, say in one sentence what it stands for.
* **Name the property in every binding:** `.Bind(Label.TextProperty, ...)`, never `.Bind(static ...)` alone. The short form binds the default property of the control, and the reader can't see which one that is. Only `default-bindings.md` and the wrong samples in `diagnostics.md` show it. Recommend the full form in the text, don't forbid the short one. This rule is for every method that can bind any property. A method whose name says what it binds, such as `BindCommand` or `BindTapGesture`, needs no property argument.
* Use typed bindings with `static` lambdas. A control whose value the user changes (`Entry`, `Switch`, `Slider`) shows a binding that also writes to the view model. With `convert`, it has `convertBack` too: without it, the user's change doesn't reach the view model.
* Every view in a `Grid` writes its own `.Row(...)` and `.Column(...)`.
* Name an event handler `Handle...`, such as `HandleSaveClicked`, because `On...` is the name of the library's method that adds it (`OnClicked`). A method that the sample overrides or implements keeps its name, such as `OnAppearing`.
* Every sample is readable in the light and in the dark theme. When you set a text color, also set the background color of the control or of the view around it, and the other way round. Leave it out only for a color that shows on white and on black, such as `Colors.Red`, or when `AppThemeBinding` sets a dark text color for the light theme and a light one for the dark theme.
* No null-forgiving operator (`sender!`), no `is { }`, no obsolete API, no string paths. The logical `!isBusy` is fine.
* Take pictures from the running sample, in the light theme. Cut them to the content, at most 640 pixels wide and 900 high. When a picture shows the whole width of the screen, add a thin gray frame. Change nothing else, and never draw a picture. Save it as `docs/maui/images/markup/<page>-<what it shows>.png`, such as `entry-login.png`, and put it right after the sample. When the sample or the control looks different after your change, take the picture again. When only the code of the sample changes, keep the picture. When the picture needs a system that you don't have, such as a Mac, name it in the docs pull request, and a maintainer takes the picture.

```csharp
// Correct: the compiler checks both lambdas, and the second one writes what the user types to the view model
new Entry()
    .Placeholder("Email address")
    .Bind(
        Entry.TextProperty,
        static (SignInViewModel vm) => vm.Email,
        static (SignInViewModel vm, string? email) => vm.Email = email ?? "");

// Wrong: the compiler doesn't check a string path, and it isn't safe with trimming
new Entry().Bind(Entry.TextProperty, "Email");
```

## Text

* Short, plain sentences for developers whose first language may not be English. Start with what the reader wants to do.
* Write ".NET MAUI", never "MAUI" alone. American spelling. No "simply", "just" or "easily", and no terms that only the library's authors know.
* Say what happens in words that can be checked: "throws an `InvalidOperationException`", "is ignored". Prove it with the source or a run before you write it.
* When a feature doesn't work on every platform or OS version, name the ones where it works, and say what it does on the others.
* Don't mention pull requests, Proposals or the number of the next release, which is decided when it ships. Only for an obsolete API, name the .NET release that removes it.
* When a behavior changed, name the last release with the old behavior, never "now" or "previously": "Through version 9.0.0, the call threw an exception."
* No sample depends on a bug of the library or of .NET MAUI, so that it stays right after the fix. When readers would run into the bug, say so in one sentence with "currently" or "yet", and link the issue, so that the sentence is found when the bug is fixed.
* Links to Microsoft Learn have no domain and no locale (`/dotnet/maui/...`). Links to our own pages are relative. Link the control's class once per page with `[Entry](xref:Microsoft.Maui.Controls.Entry)`. XML docs are different: they need the full address.

## The docs pull request

* Start from `main` of the docs repository. When the page or the text that you need is only in another open draft, start from the branch of that draft, name the draft in the description, and add a link that shows only your changes: `https://github.com/<user>/<fork>/compare/<commit that you started from>...<your branch>`.
* Open it as a **draft**, and keep it a draft until the release that ships the change is out. Only a pull request that corrects the docs of a released version, and describes nothing that isn't released, is ready for review right away.
* When the release ships, the maintainers usually combine its docs pull requests into one, with your commits and your credit, and ask you to close yours.
* Link it in the PR checklist of the code pull request ("Documentation created or updated"), and link the code pull request in the docs pull request.
* When the API changes again, update the docs pull request in the same round.

## Reviewing (people, coding agents and Copilot)

For every pull request that changes public API or behavior:

1. Flag a missing link to a docs pull request, unless the PR checklist gives a correct reason why no page changes.
2. Open the linked docs pull request and check it against this file: the right pages, the format, the samples, the text. When its description says that it builds on other open docs pull requests, check only its own changes, with the comparison link in the description.
   * When a table row covers the page or the change, the row decides. Something that no row covers isn't a mistake: check it against "When something new doesn't fit", and ask for the new row when it's missing. When a pull request changes an existing row of this file, say so in a comment, so that a maintainer decides.
   * Comment on the docs pull request, or on the code pull request when you can't comment there.
   * If you can't read the docs pull request, say so in one comment, so that a person checks it. In that comment, name the pages that "Which pages a change needs" asks for. If you can search the default branch of MicrosoftDocs/CommunityToolkit, also name the pages in `docs/maui` that describe the old behavior. A new method that is missing there is no mistake, because that branch describes the released version. Never assume that the docs are fine.
3. Compare each documented signature, default value and exception with the code of this pull request.
4. Check that every new public method is on the page where a developer looks for it, and that no page still describes the old behavior.
5. Check the XML docs in this pull request by the same rules for samples and text: they say the same as the code, and their samples compile. These samples are short and need no `using` lines.
