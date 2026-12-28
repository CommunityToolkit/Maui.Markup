using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class RelativeSourceAnalyzerTests
{
	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>()")]
	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>(2)")]
	[TestCase("new RelativeBindingSource(RelativeBindingSourceMode.FindAncestorBindingContext, typeof(CompanyViewModel))")]
	[TestCase("company")]
	public async Task Bind_SourceThatIsNotTheBindingContext_ReportsNothing(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button { BindingContext = person }
					.Bind(Button.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {{source}})
					.BindTwoWay(Button.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {{source}})
					.BindCommand(static (CompanyViewModel vm) => vm.SaveCommand!, source: {{source}})
					.BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("null")]
	[TestCase("default")]
	[TestCase("default(CompanyViewModel)")]
	public async Task Bind_NullSource_ReportsError(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	// These are null too, but the analyzer only reads literals; the run-time check still throws
	[TestCase("null!")]
	[TestCase("(CompanyViewModel?)null")]
	[TestCase("noSource")]
	public async Task Bind_NullSourceThatIsNotALiteral_ReportsNothing(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel? noSource = null) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>()", true)]
	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>()", false)]
	[TestCase("company", true)]
	[TestCase("company", false)]
	public async Task Bind_SourceNextToBindingContextCall_ReportsNothing(string source, bool isContextSetFirst)
	{
		// Arrange
		var bind = $"Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {source})";
		var chain = isContextSetFirst ? $"BindingContext(person).{bind}" : $"{bind}.BindingContext(person)";
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel company) => new Label().{{chain}};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task Bind_NoSourceAfterARelativeSourceAndBindingContextCall_ReportsOnlyThatBinding(bool isContextSetFirst)
	{
		// Arrange
		const string relativeBind = "Bind(Label.TextColorProperty, static (CompanyViewModel vm) => vm.Name, source: Relative.AncestorBindingContext<CompanyViewModel>())";
		var start = isContextSetFirst ? $"BindingContext({{|#1:person|}}).{relativeBind}" : $"{relativeBind}.BindingContext({{|#1:person|}})";
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label().{{start}}
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_ViewGetter_AdvisesAncestor()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:ContentPage|} page) => page.Title);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "ContentPage", "PersonViewModel", "set on this Label", "source", "Relative.Ancestor<ContentPage>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task Bind_ViewModelGetter_AdvisesAncestorBindingContext()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "CompanyViewModel", "PersonViewModel", "set on this Label", "source", "Relative.AncestorBindingContext<CompanyViewModel>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	// The call was meant to read the control itself; Relative.Ancestor<Entry> would find no Entry around it and show nothing without an error
	[TestCase("Entry")]
	[TestCase("VisualElement")]
	public async Task Bind_GetterOfTheControlsOwnType_AdvisesSelf(string getterType)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(Entry.PlaceholderProperty, static ({|#0:{{getterType}}|} view) => view.AutomationId);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", getterType, "PersonViewModel", "set on this Entry", "source", $"Relative.Self for the control itself, or Relative.Ancestor<{getterType}>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task Bind_GetterTypeTheControlOnlyConvertsToWithAnOperator_DoesNotAdviseSelf()
	{
		// Arrange
		const string code =
			"""
			class UnitBox : BindableObject { public string? Unit { get; set; } }
			class Gauge : Entry
			{
				public static implicit operator UnitBox(Gauge gauge) => new();
			}
			class Views
			{
				Gauge Create(PersonViewModel person) => new Gauge { BindingContext = {|#1:person|} }
					.Bind(Entry.PlaceholderProperty, static ({|#0:UnitBox|} box) => box.Unit);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "UnitBox", "PersonViewModel", "set on this Gauge", "source", "Relative.AncestorBindingContext<UnitBox>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[TestCase("CompanyViewModel", "vm.Name", "Relative.AncestorBindingContext<CompanyViewModel>()")]
	[TestCase("Entry", "vm.AutomationId", "Relative.Self for the control itself, or Relative.Ancestor<Entry>()")]
	public async Task BindTwoWay_GetterTheBindingContextCanNeverBe_AdvisesARelativeSource(string getterType, string body, string advice)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Entry Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.BindTwoWay(Entry.PlaceholderProperty, static ({|#0:{{getterType}}|} vm) => {{body}});
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("BindTwoWay sourceProperty", getterType, "PersonViewModel", "set on this Entry", "source", advice);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	// .NET MAUI's own relative sources throw on a SearchHandler, which isn't an Element
	[TestCase("SearchHandler", "view.Query", "Relative.Self for the control itself, also")]
	[TestCase("CompanyViewModel", "view.Name", "a field or parameter that holds it, also")]
	public async Task Bind_OnAnObjectThatIsNotAnElement_AdvisesOnlySourcesThatWorkThere(string getterType, string body, string advice)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				SearchHandler Create(PersonViewModel person) => new SearchHandler { BindingContext = {|#1:person|} }
					.Bind(SearchHandler.PlaceholderProperty, static ({|#0:{{getterType}}|} view) => {{body}});
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", getterType, "PersonViewModel", "set on this SearchHandler", "source", advice);

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task RelativeSelf_OnAnObjectThatIsNotAnElement_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				SearchHandler Create(PersonViewModel person) => new SearchHandler { BindingContext = person }
					.Bind(SearchHandler.PlaceholderProperty, static (SearchHandler handler) => handler.Query, source: Relative.Self)
					.BindTwoWay(SearchHandler.QueryProperty, static (SearchHandler handler) => handler.Placeholder, source: Relative.Self)
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static (SearchHandler handler) => handler.Query, parameterSource: Relative.Self);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// Relative.Self would be the recognizer there
	[Test]
	public async Task BindTapGesture_GetterOfTheControlsOwnType_AdvisesAncestor()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindTapGesture(static ({|#0:Button|} button) => button.Command);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("BindTapGesture getter", "Button", "PersonViewModel", "set on this Button", "source", "Relative.Ancestor<Button>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task BindCommand_AncestorSourceInItemTemplate_ChecksOnlyTheParameterAgainstTheItem()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(() => new Button()
							.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, source: Relative.AncestorBindingContext<PersonViewModel>(), parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "StoryModel", "an item of the CollectionView's ItemsSource", "BindCommand parameterGetter", "parameterSource"));
	}

	[Test]
	public async Task BindBindingContext_FromAnAncestor_LeavesTheChildrenUnproven()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = person.Stories,
						ItemTemplate = new DataTemplate(() => new Grid
						{
							Children = { new Label().Bind(Label.TextProperty, static (Address address) => address.Street) }
						}.Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Address, source: Relative.AncestorBindingContext<PersonViewModel>()))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// A wrong source leaves only the overloads with a string path, so the compiler points at the lambda, as it did before BindingSource
	[TestCase("CS1660", ".Bind(Label.TextProperty, static (CompanyViewModel vm) {|#0:=>|} vm.Name, source: person)")]
	[TestCase("CS1660", ".Bind(Label.TextProperty, static (CompanyViewModel vm) {|#0:=>|} vm.Name, source: \"Name\")")]
	[TestCase("CS1660", ".BindCommand(static (CompanyViewModel vm) {|#0:=>|} vm.SaveCommand!, source: person)")]
	[TestCase("CS1503", ".BindTwoWay(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {|#0:person|})")]
	[TestCase("CS1503", ".BindCommand(static (CompanyViewModel vm) => vm.SaveCommand!, parameterGetter: static (PersonViewModel vm) => vm.Name, parameterSource: {|#0:company|})")]
	[TestCase("CS1503", ".BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {|#0:person|})")]
	[TestCase("CS1503", ".BindSwipeGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {|#0:BindingMode.OneWay|})")]
	public async Task SourceOfAnotherType_DoesNotCompile(string compilerError, string call)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button()
					{{call}};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), DiagnosticResult.CompilerError(compilerError).WithLocation(0));
	}
}