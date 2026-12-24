# Unit Testing
Markup's unit tests use NUnit 5 on the Microsoft Testing Platform, in `src/CommunityToolkit.Maui.Markup.UnitTests`. Tests are reliable, isolated and follow Arrange-Act-Assert.

## Requirements
- Use NUnit, not xUnit or a third-party assertion library.
- Derive from `BaseTestFixture` (restores `CurrentCulture` and `CurrentUICulture` after each test) or `BaseMarkupTestFixture<TBindable>`.
- Name test files after the class under test (`LabelExtensionsTests.cs`); layout-direction behavior also gets `...LeftToRightTests.cs` and `...RightToLeftTests.cs`.

## Test methods
- Name a test for the behavior it checks and the result it expects: `Bold_DerivedLabel_SetsFontAttributes`.
- Mark `// Arrange`, `// Act` and `// Assert`; use `// Act & Assert` when the act runs inside `Assert.Throws`.
- Prefer `[TestCase]` and `[TestCaseSource]` over copying a test.
- Check an extension method with `TestPropertiesSet` (from `BaseMarkupTestFixture`), plus a `SupportDerivedFrom<Control>` test that chains the calls on a subclass.
- Test a new or changed binding method with logic in each getter and setter it has. `CONTRIBUTING.md`, "Logic in every binding", has examples, the exceptions and what applies until the pull request for Proposal #560 is merged.
- Test culture-taking code with `[SetCulture("tr-TR")]` and `[SetUICulture("tr-TR")]`; see `.github/instructions/culture.instructions.md`.

## Assertions
- Use NUnit's constraint model: `Assert.That(actual, Is.EqualTo(expected))`.
- `Assert.Throws` takes a void delegate. To prove a method throws before it returns its task, discard the task: `Assert.Throws<ArgumentNullException>(() => { _ = LoadAsync(null!); })`.

## Running
`dotnet run -c Release --project src/CommunityToolkit.Maui.Markup.UnitTests` (`dotnet test` doesn't work here).
