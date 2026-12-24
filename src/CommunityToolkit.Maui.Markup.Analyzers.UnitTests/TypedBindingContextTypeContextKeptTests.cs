using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Wrong code: the app's code runs, but none of it changes the context, so the binding throws at run time.
[TestFixture]
public class TypedBindingContextTypeContextKeptTests
{
	const string wrongLabel = "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)";

	const string quietBehavior =
		"""

		class QuietBehavior : Behavior<ContentPage>
		{
			protected override void OnAttachedTo(ContentPage associated)
			{
				base.OnAttachedTo(associated);
				associated.Title = "Home";
			}
		}
		""";

	static IEnumerable<TestCaseData> PagesThatKeepTheirContext()
	{
		yield return new TestCaseData(CreatePage(string.Empty, string.Empty,
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					Log();
				}

				void Log() => System.Diagnostics.Debug.WriteLine("Changed");
			""")).SetName("Bind_OverrideOnlyCallsItsOwnHarmlessMethod_ReportsError");

		yield return new TestCaseData(CreatePage("BindingContextChanged += (_, _) => header.Text = \"Home\";", string.Empty,
			"""
				readonly Label header = new();
			""")).SetName("Bind_LambdaHandlerOnlySetsAText_ReportsError");

		yield return new TestCaseData(CreatePage("PropertyChanged += OnPagePropertyChanged;", string.Empty,
			"""
				readonly Label header = new();

				void OnPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => header.Text = e.PropertyName;
			""")).SetName("Bind_MethodHandlerOnlySetsAText_ReportsError");

		yield return new TestCaseData(CreatePage("this.OnBindingContextChanged(() => header.Text = \"Home\");", string.Empty,
			"""
				readonly Label header = new();
			""")).SetName("Bind_OnBindingContextChangedLambdaOnlySetsAText_ReportsError");

		yield return new TestCaseData(CreatePage("this.OnPropertyChanged(ShowPropertyName);", string.Empty,
			"""
				readonly Label header = new();

				void ShowPropertyName(System.ComponentModel.PropertyChangedEventArgs e) => header.Text = e.PropertyName;
			""")).SetName("Bind_OnPropertyChangedMethodOnlySetsAText_ReportsError");

		yield return new TestCaseData(
			$$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = new Card { Content = {{wrongLabel}} };
				}
			}

			class Card : ContentView
			{
				protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
				{
					base.OnPropertyChanged(propertyName);
					if (propertyName == nameof(IsVisible))
					{
						UpdateShadow();
					}
				}

				void UpdateShadow() => Opacity = 1;
			}
			""").SetName("Bind_ControlWithAHarmlessOnPropertyChangedOverride_ReportsError");

		yield return new TestCaseData(
			$$"""
			static class Tracking
			{
				public static readonly BindableProperty NameProperty = BindableProperty.CreateAttached("Name", typeof(string), typeof(Tracking), "");
			}

			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = new Label().Set(Tracking.NameProperty, "title").Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""").SetName("Bind_AppAttachedPropertyWithoutACallbackOnTheLabel_ReportsError");

		yield return new TestCaseData(CreatePage("Behaviors.Add(new QuietBehavior());", string.Empty, string.Empty))
			.SetName("Bind_BehaviorThatTouchesNoContextAddedBeforeTheContext_ReportsError");

		yield return new TestCaseData(CreatePage(string.Empty, "Behaviors.Add(new QuietBehavior());", string.Empty))
			.SetName("Bind_BehaviorThatTouchesNoContextAddedAfterTheContext_ReportsError");

		yield return new TestCaseData(CreatePage(string.Empty, "this.Behaviors(new QuietBehavior());", string.Empty))
			.SetName("Bind_BehaviorThatTouchesNoContextAddedWithMarkup_ReportsError");

		yield return new TestCaseData(CreatePage(string.Empty, "Initialize();", "\tvoid Initialize() => Title = \"Home\";"))
			.SetName("Bind_PageInitializeOnlySetsTheTitle_ReportsError");

		yield return new TestCaseData(
			$$"""
			abstract class BasePage : ContentPage
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					Title = "Home";
				}
			}

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = {{wrongLabel}};
				}

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					IsBusy = false;
				}
			}
			""").SetName("Bind_OverrideCallsTheHarmlessOverrideOfItsBasePage_ReportsError");
	}

	static IEnumerable<TestCaseData> BasePagesThatKeepTheContext()
	{
		yield return new TestCaseData(
			"""
			abstract class BasePage : ContentPage
			{
				public static readonly BindableProperty ShowBackProperty = BindableProperty.Create(nameof(ShowBack), typeof(bool), typeof(BasePage), false);

				protected BasePage(object? viewModel)
				{
					BindingContext = viewModel;
					ShowBack = true;
				}

				public bool ShowBack
				{
					get => (bool)GetValue(ShowBackProperty);
					set => SetValue(ShowBackProperty, value);
				}
			}
			""").SetName("Bind_BasePageSetsItsOwnBindablePropertyWithoutACallback_ReportsError");

		yield return new TestCaseData(
			"""
			abstract class BasePage : ContentPage
			{
				public static readonly BindableProperty HeaderProperty = BindableProperty.Create(nameof(Header), typeof(string), typeof(BasePage), null, propertyChanged: static (page, _, header) => ((BasePage)page).Title = (string?)header);

				protected BasePage(object? viewModel)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				public string? Header
				{
					get => (string?)GetValue(HeaderProperty);
					set => SetValue(HeaderProperty, value);
				}
			}
			""").SetName("Bind_BasePageSetsItsOwnBindablePropertyWithACallbackThatSetsTheTitle_ReportsError");

		yield return new TestCaseData(
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel)
				{
					BindingContext = viewModel;
					Title = CreateTitle();
				}

				string CreateTitle() => $"Home {StyleId}";
			}
			""").SetName("Bind_BasePageTakesItsTitleFromItsOwnMethod_ReportsError");
	}

	[TestCaseSource(nameof(PagesThatKeepTheirContext))]
	public async Task Bind_PageCodeKeepsTheContext_ReportsError(string code)
	{
		// Act & Assert
		await VerifyPageIsReported(code);
	}

	[TestCaseSource(nameof(BasePagesThatKeepTheContext))]
	public async Task Bind_BasePageCodeKeepsTheContext_ReportsError(string basePage)
	{
		// Arrange
		var code =
			$$"""
			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = {{wrongLabel}};
				}
			}

			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + basePage), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Bind_HarmlessCodeInCultureWithDotlessI_ReportsError(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);
		var shapes = PagesThatKeepTheirContext()
			.Select(static testCase => (string)(testCase.Arguments[0] ?? string.Empty))
			.ToList();

		foreach (var code in shapes)
		{
			// Act & Assert
			await VerifyPageIsReported(code);
		}
	}

	static async Task VerifyPageIsReported(string code)
		=> await VerifyAnalyzerAsync(CreateSource(code + quietBehavior), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));

	static string CreatePage(string statementBeforeContext, string statementAfterContext, string members)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					{{statementBeforeContext}}
					BindingContext = {|#1:viewModel|};
					{{statementAfterContext}}
					Content = {{wrongLabel}};
				}

			{{members}}
			}
			""";
}