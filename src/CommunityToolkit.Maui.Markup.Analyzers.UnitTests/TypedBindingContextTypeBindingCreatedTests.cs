using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Markup creates no binding, and so never checks the BindingContext, when the mode is OneWayToSource and nothing can write back.
[TestFixture]
public class TypedBindingContextTypeBindingCreatedTests
{
	[Test]
	public async Task Bind_OneWayToSourceWithoutSetter_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Entry { BindingContext = person }
					.Bind(Entry.TextProperty, static (CompanyViewModel company) => company.Name, mode: BindingMode.OneWayToSource);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ListViewSelectedItemDefaultModeWithoutSetter_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new ListView { BindingContext = person }
					.Bind(ListView.SelectedItemProperty, static (CompanyViewModel company) => company.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ReadOnlyTargetPropertyWithoutSetter_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Label { BindingContext = person }
					.Bind(VisualElement.WidthProperty, static (CompanyViewModel company) => company.Revenue);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_OneWayToSourceWithSetterAndConvertOnly_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Entry { BindingContext = person }
					.Bind(
						Entry.TextProperty,
						static (CompanyViewModel company) => company.Name,
						static (CompanyViewModel company, string? name) => company.Name = name ?? string.Empty,
						BindingMode.OneWayToSource,
						convert: static (string? name) => name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_OneWayToSourceWithSetter_ReportsError()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(
						Entry.TextProperty,
						static ({|#0:CompanyViewModel|} company) => company.Name,
						static (CompanyViewModel company, string? name) => company.Name = name ?? string.Empty,
						BindingMode.OneWayToSource);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"));
	}

	[Test]
	public async Task Bind_OneWayToSourceWithSetterAndConvertBack_ReportsError()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(
						Entry.TextProperty,
						static ({|#0:CompanyViewModel|} company) => company.Name,
						static (CompanyViewModel company, string? name) => company.Name = name ?? string.Empty,
						BindingMode.OneWayToSource,
						convert: static (string? name) => name ?? string.Empty,
						convertBack: static (string? name) => name ?? string.Empty);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"));
	}

	[Test]
	public async Task Bind_TwoWayWithoutSetter_ReportsError()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Entry { BindingContext = {|#1:person|} }
					.Bind(Entry.TextProperty, static ({|#0:CompanyViewModel|} company) => company.Name, mode: BindingMode.TwoWay);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Entry"));
	}

	[Test]
	public async Task Bind_ModeThatIsNotAConstant_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person, BindingMode mode) => new Entry { BindingContext = person }
					.Bind(Entry.TextProperty, static (CompanyViewModel company) => company.Name, mode: mode);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task BindCommand_OneWayToSourceModeWithoutSetter_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Button { BindingContext = person }
					.BindCommand(static (CompanyViewModel company) => company.SaveCommand!, mode: BindingMode.OneWayToSource);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task BindCommand_OneWayToSourceParameterBindingModeWithoutSetter_ReportsNothingForTheParameter()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Button { BindingContext = person }
					.BindCommand(
						static (PersonViewModel vm) => vm.SaveCommand!,
						parameterGetter: static (CompanyViewModel company) => company.Name,
						parameterBindingMode: BindingMode.OneWayToSource);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task BindCommand_ParameterSetterWithOneWayToSourceParameterBindingMode_ReportsErrorForTheParameter()
	{
		// Arrange
		const string code =
			"""
			static class Views
			{
				public static View Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(
						static (PersonViewModel vm) => vm.SaveCommand!,
						parameterGetter: static ({|#0:CompanyViewModel|} company) => company.Name,
						parameterSetter: static (CompanyViewModel company, string? name) => company.Name = name ?? string.Empty,
						parameterBindingMode: BindingMode.OneWayToSource);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand parameterGetter", "parameterSource"));
	}

	[Test]
	public async Task Bind_AppPropertyCreatedWithoutDefaultBindingMode_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Badge : Label
			{
				public static readonly BindableProperty CountProperty = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0);

				public int Count { get; set; }
			}

			static class Views
			{
				public static View Create(PersonViewModel person) => new Badge { BindingContext = {|#1:person|} }
					.Bind(Badge.CountProperty, static ({|#0:CompanyViewModel|} company) => company.Name.Length);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Badge"));
	}

	[Test]
	public async Task Bind_AppPropertyWithOneWayToSourceDefaultBindingMode_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Badge : Label
			{
				public static readonly BindableProperty CountProperty = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0, defaultBindingMode: BindingMode.OneWayToSource);

				public int Count { get; set; }
			}

			static class Views
			{
				public static View Create(PersonViewModel person) => new Badge { BindingContext = person }
					.Bind(Badge.CountProperty, static (CompanyViewModel company) => company.Name.Length);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ReadOnlyAppPropertyCreatedWithCreateReadOnly_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Badge : Label
			{
				static readonly BindablePropertyKey countPropertyKey = BindableProperty.CreateReadOnly(nameof(Count), typeof(int), typeof(Badge), 0);

				public static readonly BindableProperty CountProperty = countPropertyKey.BindableProperty;

				public int Count { get; private set; }
			}

			static class Views
			{
				public static View Create(PersonViewModel person) => new Badge { BindingContext = person }
					.Bind(Badge.CountProperty, static (CompanyViewModel company) => company.Name.Length);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
}