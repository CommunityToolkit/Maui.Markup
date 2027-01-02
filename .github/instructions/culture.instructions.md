---
description: 'Culture-safe C#: casing, comparison, parsing and formatting that are correct in Turkish (tr-TR, az-Latn-AZ) and the other notorious cultures, and the tests that prove it'
applyTo: '**/*.cs'
---

# Culture-Safe Code and Tests

Any code that reads or formats with `CurrentCulture`/`CurrentUICulture`, or takes a `CultureInfo`, must be tested in Turkish and the other notorious cultures. Turkish and Azerbaijani case-map `i`↔`İ` and `ı`↔`I`, so culture-default casing and comparison corrupt ASCII keywords (`"MonsterId".ToLower()` becomes `monsterıd`, lower-casing `Internal` for generated code gives `ınternal`).

## Machine strings are never culture-dependent
* Keywords, enum names, URLs, URI and file schemes, generated C#, XML/JSON, expression tokens, binding paths and dictionary keys use `StringComparison.Ordinal`/`OrdinalIgnoreCase`, `ToLowerInvariant()`/`ToUpperInvariant()`, `CultureInfo.InvariantCulture` and `FormattableString.Invariant`.
* Do not use `ToUpper()`, `ToLower()`, `char.ToUpper/ToLower`, `StartsWith(string)`, `EndsWith(string)`, `IndexOf(string)`, `string.Compare` or `RegexOptions.IgnoreCase` on machine strings without an explicit ordinal or invariant choice.
* Only user-visible text uses the passed or current culture.
* Source generators and analyzers run in the developer's culture, so everything they emit must be invariant text. This includes `CommunityToolkit.Maui.Markup.SourceGenerators` and `CommunityToolkit.Maui.Markup.Analyzers` (the messages of MCTM001, MCTM002, MCTM003, MCTM007, MCTM008, MCTM010, MCTM011, MCTM012, MCTM013, MCTM014, MCTM016, MCTM017, MCTM018, MCTM019, MCTM020, MCTM021, MCTM022 and MCTM023 and the titles of the code fixes): the code and text they emit (type, class and method names built from the user's type names) must not depend on the culture.

## Markup's culture-taking APIs
* `FuncConverter` and `FuncMultiConverter` pass the binding engine's `CultureInfo` to the caller's function (`Func<TSource?, TParam?, CultureInfo?, TDest?>`). Use that culture, not `CurrentCulture`; a helper that formats on its own uses `CultureInfo.InvariantCulture`, as the string-format `FuncConverter` does.

## Tests
* Give every culture-taking API tr-TR cases, plus az-Latn-AZ where casing matters. Add the parameter to the existing test (NUnit `[TestCase("tr-TR")]` or a `TestCaseSource` row) instead of copying it.
* Cover both a passed culture and `CurrentCulture`/`CurrentUICulture`. Restore the original culture in `finally`, or rely on the UnitTests `BaseTestFixture`, which restores both cultures after each test.
* Cover i/I/ı/İ, comma decimals, dot thousands, `%50` percent and dates.
* Build culture-formatted expectations from the culture, or write the correct literal for that culture. Never weaken an assertion to make a culture pass.
* Add the other notorious cultures when the code touches them:
  * de-DE: comma decimal, dot thousands
  * sv-SE and nb-NO: U+2212 minus sign instead of `-`
  * ar-SA: Arabic decimal and group separators (U+066B, U+066C), a minus sign prefixed with U+061C, the Um Al-Qura calendar, right-to-left text
  * fr-CH: apostrophe thousands separator
  * th-TH: Thai Buddhist calendar (2026 formats as 2569)

## Running the tests in another culture
* On macOS and Linux: `LANG=tr_TR.UTF-8 LC_ALL=tr_TR.UTF-8 dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests`, and the same for `src/CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests` and `src/CommunityToolkit.Maui.Markup.Analyzers.UnitTests`. The NUnit runner has no `--culture` switch.
* Inside a test, use NUnit `[SetCulture("tr-TR")]` and `[SetUICulture("tr-TR")]`; `BaseTestFixture` restores both cultures after each test.
* Run the whole suite once under Turkish before pushing a change that touches strings, numbers or cultures.
