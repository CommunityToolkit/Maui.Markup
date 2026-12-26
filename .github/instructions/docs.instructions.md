---
description: 'Documentation: every change to public API or behavior has a docs pull request in MicrosoftDocs/CommunityToolkit. Which pages it changes, the format of a page, the rules for samples and text, and how to review it'
applyTo: 'src/CommunityToolkit.Maui.Markup/**/*.cs,src/CommunityToolkit.Maui.Markup.SourceGenerators/**/*.cs,src/CommunityToolkit.Maui.Markup.SourceGenerators.Internal/**/*.cs,src/CommunityToolkit.Maui.Markup.Analyzers/**,src/CommunityToolkit.Maui.Markup.Analyzers.CodeFixes/**,samples/**/*.cs'
---

# Documentation of C# Markup

Every pull request that adds, changes or removes public API or behavior has a docs pull request in [MicrosoftDocs/CommunityToolkit](https://github.com/MicrosoftDocs/CommunityToolkit), under `docs/maui/markup/`. This file is the single source of truth for its format, for contributors, coding agents and code reviewers (including Copilot). It is only for Markup: CommunityToolkit.Maui's docs have their own format.

## How the docs are organized

The docs are organized by what a developer looks for, never by the library's classes or files. A developer who wants to know how to make a button searches for "Button", not for `ElementExtensions`.

| Folder or page under `docs/maui/markup/` | Holds |
| --- | --- |
| `markup.md` | The overview. "Controls, layouts and pages" links every page, and "Find a method" lists the methods with their pages. |
| `dotnet-hot-reload.md` | Hot Reload |
| `controls/<control>.md`, `layouts/<layout>.md`, `pages/<page>.md` | One page per control, layout and page type, for example `controls/button.md`. It answers everything about that control. Types that belong together share a page: all shapes are on `controls/shapes.md`, `SwipeItem` is on `controls/swipeview.md`, `ToolbarItem` on `pages/contentpage.md`. |
| `size-and-position.md`, `text-and-fonts.md`, `appearance.md`, `styles.md`, `theming.md`, `resources.md`, `accessibility.md` | Look and feel, for every control |
| `bindings.md`, `commands.md`, `events.md`, `gestures.md`, `assign-and-invoke.md`, `converters/*.md` | Bindings, commands and events, for every control |
| `custom-controls.md` | The app's own controls and controls of other libraries |
| `diagnostics.md`, `obsoletions.md` | Analyzer rules (`MCTM...`) and obsolete API. Create the page if it isn't there yet. |

* Never add a page for a class that only holds extension methods, such as `label-extensions.md` for `LabelExtensions`.
* **Say it in both places.** A method that many controls have is explained on its general page and on the page of each control where developers look for it. Repeating is wanted: nobody should have to open a second page to finish a task.
* Text that is the same on every control page is in `docs/maui/includes/markup-*.md`. Change it there, never on one page only. A page about a control uses `markup-setup.md` after the first sample, `markup-size-margin.md` under "Size and margin" (`markup-size-margin-padding.md` when the control has `Padding`) and `markup-position.md` under "Position".
* A new page gets an entry in `docs/maui/TOC.yml`, in its group. "Controls", "Layouts" and "Pages" are in alphabetical order. In the other groups, put it next to the page that it belongs to.
* When a page moves or goes away, delete the old file and add a redirect to `.openpublishing.redirection.json` in the root of the docs repository, in the same pull request. Keep the anchors that other pages and the analyzers link to (`#mctm001`). When the text behind an anchor moves to another page, add `<a id="old-anchor"></a>` with a link to the new place under `## Moved from this page`, the last heading of the page.

## Which pages a change needs

| The code change | The docs change |
| --- | --- |
| A new method for one control | The control's page: a section or table row that shows it, and its row in the Properties table. Also its row in "Find a method" on `markup.md`. |
| A new method for many controls | The general page, the page of every control where it matters, and its row in "Find a method" on `markup.md` |
| A new control in the library's API | A new page in the format below, its entry in `TOC.yml`, and its link in "Controls, layouts and pages" on `markup.md` |
| A new event method | `events.md`, and the Events section of the control's page |
| A new or changed diagnostic | `diagnostics.md`, with the id as the anchor |
| Changed behavior | Every page that describes the old behavior. Search `docs/maui` for the method's name: the shared texts in `includes` have it too. |
| An obsolete or removed API | `obsoletions.md`, and no sample on any page uses it any more. Put `<a id="MCTM102"></a>`, with the id of the obsolete warning, above the heading: the compiler's link has capital letters, and the automatic id of a heading doesn't. |

## Format of a control, layout or page type

Use `controls/button.md` as the model. Front matter: `title: <Control> in C# Markup - .NET MAUI Community Toolkit`, `author: <your GitHub user name>`, a `description` of one or two sentences with the words that developers search for, and `ms.date: <MM/DD/YYYY>`. The file name is the control's name in lower case, without hyphens (`searchbar.md`). Then one `#` heading, `# <Control> in C# Markup`, and these parts in this order. Leave out a section that doesn't apply, but never change the order or the headings:

1. A finished sample: a complete page class with its small view model, something a real app has, usually 30 to 50 lines and never more than 60. Then:
   * a picture of it with alt text that says what it shows
   * the sentence from the Button page that says that methods return the control, and that properties without a method go in the braces
   * `[!INCLUDE [NuGet package](../../includes/markup-setup.md)]`
2. Sections about the control's own content or value ("Items", "Placeholder", "Selection").
3. `## Bindings`, `## Commands`, `## Events`
4. `## Text and fonts`
5. Sections about the control's own look ("Icon", "Border and corners").
6. `## Colors`, `## Size and margin`, `## Position`, `## Light and dark theme`, `## Styles`, `## Disable or hide`, `## Accessibility and UI tests`
7. `## Properties`: a table with every property that the control declares or gets from a base type that only some controls have (such as `ItemsView`, `InputView`, `Layout` or `Page`), in alphabetical order, with its type and how to set it in C# Markup. Leave out obsolete properties. Say in one sentence above the table where the properties come from. Properties that every control has, such as `Margin`, aren't in it.
8. `## Examples`, `## API`, `## See also`

General pages start with what the reader can do and one good sample. Then they have one heading per method, small group of methods or task, and say which controls have each method. They end with `## Examples` (when the sample app shows it), `## API` and `## See also`.

## Samples

* **Compile and run every sample** with the code of your pull request, or with the released package when you fix the docs of a released version. Check that it does what the text says: change the control and look at the view model, change the view model and look at the control, run the command. "It compiles" isn't enough. Wrong samples are the most common mistake in docs.
* Write what a real app has: a sign-in page, a settings page, a shopping cart. No `Foo`, no placeholder text.
* Show the shortest correct C# Markup. Properties without a method go in the braces after `new`.
* Use typed bindings with `static` lambdas. A control whose value the user changes (`Entry`, `Switch`, `Slider`) shows a binding that also writes to the view model. With `convert`, it has `convertBack` too: without it, the user's change doesn't reach the view model.
* Every view in a `Grid` writes its own `.Row(...)` and `.Column(...)`.
* Name an event handler `Handle...`, such as `HandleSaveClicked`. In samples, `On...` is only for the library's event methods (`OnClicked`).
* Every sample is readable in the light and in the dark theme. When you set a text color, also set the background color of the control or of the view around it, and the other way round. Leave it out only for a color that shows on white and on black, such as `Colors.Red`.
* No null-forgiving operator (`sender!`), no `is { }`, no obsolete API, no string paths. The logical `!isBusy` is fine.
* Take pictures from the running sample, in the light theme. Cut them to the content, at most 640 pixels wide and 900 high. When a picture shows the whole width of the screen, add a thin gray frame. Change nothing else, and never draw a picture. Save it as `docs/maui/images/markup/<page>-<what it shows>.png`, such as `entry-login.png`, and put it right after the sample.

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
* Don't mention pull requests, Proposals, issue numbers or future versions.
* Links to Microsoft Learn have no domain and no locale (`/dotnet/maui/...`). Links to our own pages are relative. Link the control's class once per page with `[Entry](xref:Microsoft.Maui.Controls.Entry)`. XML docs are different: they need the full address.

## The docs pull request

* Open it as a **draft**, and keep it a draft until the release that ships the change is out. A fix for the docs of a released version is ready for review right away.
* Link it in the PR checklist of the code pull request ("Documentation created or updated"), and link the code pull request in the docs pull request.
* When the API changes again, update the docs pull request in the same round.

## Reviewing (people, coding agents and Copilot)

For every pull request that changes public API or behavior:

1. Flag a missing link to a docs pull request.
2. Open the linked docs pull request and check it against this file: the right pages, the format, the samples, the text. Report what is wrong as a comment on the code pull request. If you can't read the other repository, say so in your review. Never assume that the docs are fine.
3. Compare each documented signature, default value and exception with the code of this pull request.
4. Check that every new public method is on the page where a developer looks for it, and that no page still describes the old behavior.
5. Check the XML docs and the sample app in this pull request by the same rules for samples and text.
