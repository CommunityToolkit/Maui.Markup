using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypePageSetupTests
{
	// iOSSpecific has its own Page and NavigationPage, which would make the Controls names ambiguous.
	const string platformUsings =
		"""
		using Microsoft.Maui.Graphics;
		using Microsoft.Maui.Controls.PlatformConfiguration;
		using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
		using NavigationPage = Microsoft.Maui.Controls.NavigationPage;
		using Page = Microsoft.Maui.Controls.Page;

		""";

	internal const string Locator =
		/* language=C#-test */
		//lang=csharp
		"""

		public static class ViewModelLocator
		{
			public static readonly BindableProperty AutoWireProperty = BindableProperty.CreateAttached("AutoWire", typeof(bool), typeof(ViewModelLocator), false, propertyChanged: static (view, _, _) => Attach(view));

			public static void SetAutoWire(BindableObject view, bool value) => view.SetValue(AutoWireProperty, value);

			public static void Attach(BindableObject view)
			{
				if (view.BindingContext is not CompanyViewModel)
				{
					view.BindingContext = new CompanyViewModel();
				}
			}

			public static T UseViewModel<T>(this T view) where T : BindableObject
			{
				Attach(view);
				return view;
			}

			public static object Resolve(object? viewModel) => new CompanyViewModel();

			public static void Replace(ref object? viewModel) => viewModel = new CompanyViewModel();

			public static void Create(out object? viewModel) => viewModel = new CompanyViewModel();
		}
		""";

	const string setupHelpers =
		"""

		static class AppShell
		{
			public static void SetNavBarIsVisible(BindableObject page, bool isVisible) => ViewModelLocator.Attach(page);
		}

		static class PlatformExtensions
		{
			public static void AttachLocator(this IPlatformElementConfiguration<iOS, Page> configuration, Page page) => ViewModelLocator.Attach(page);
		}

		static class Keys
		{
			public static readonly BindablePropertyKey WiredPropertyKey = BindableProperty.CreateAttachedReadOnly("Wired", typeof(bool), typeof(Keys), false, propertyChanged: static (view, _, _) => ViewModelLocator.Attach(view));
		}
		""";

	[TestCase("Shell.SetNavBarIsVisible(this, false);", TestName = "Bind_ShellSetNavBarIsVisibleAfterContext_ReportsError")]
	[TestCase("Shell.SetTabBarIsVisible(this, false);", TestName = "Bind_ShellSetTabBarIsVisibleAfterContext_ReportsError")]
	[TestCase("NavigationPage.SetHasNavigationBar(this, false);", TestName = "Bind_NavigationPageSetHasNavigationBarAfterContext_ReportsError")]
	[TestCase("Shell.SetBackButtonBehavior(this, new BackButtonBehavior());", TestName = "Bind_ShellSetBackButtonBehaviorAfterContext_ReportsError")]
	[TestCase("Shell.SetPresentationMode(this, PresentationMode.Modal);", TestName = "Bind_ShellSetPresentationModeAfterContext_ReportsError")]
	[TestCase("On<iOS>().SetUseSafeArea(true);", TestName = "Bind_PlatformSetUseSafeAreaAfterContext_ReportsError")]
	[TestCase("SetDynamicResource(BackgroundColorProperty, \"PageBackground\");", TestName = "Bind_SetDynamicResourceAfterContext_ReportsError")]
	[TestCase("this.SetAppThemeColor(BackgroundColorProperty, Colors.White, Colors.Black);", TestName = "Bind_SetAppThemeColorAfterContext_ReportsError")]
	[TestCase("SemanticProperties.SetDescription(this, \"Home\");", TestName = "Bind_SemanticPropertiesSetDescriptionAfterContext_ReportsError")]
	[TestCase("SetValue(TitleProperty, \"Home\");", TestName = "Bind_SetValueOfTitleAfterContext_ReportsError")]
	[TestCase("Shell.SetTitleView(this, new Label { Text = \"Home\" });", TestName = "Bind_ShellSetTitleViewAfterContext_ReportsError")]
	[TestCase("BackgroundColor = Colors.Red.MultiplyAlpha(0.75f);", TestName = "Bind_ColorMathAfterContext_ReportsError")]
	[TestCase("Title = GetType().Name;", TestName = "Bind_TitleFromGetTypeAfterContext_ReportsError")]
	[TestCase("Shell.SetNavBarIsVisible(this, false); Shell.SetTabBarIsVisible(this, false);", TestName = "Bind_TwoSetupCallsAfterContext_ReportsError")]
	public async Task Bind_PageSetupCallBetweenContextAndContent_ReportsError(string setupStatements)
	{
		// Arrange
		var code =
			$$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					{{setupStatements}}
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(platformUsings + code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	[Test]
	public async Task Bind_PageSetupCallBetweenContentAndContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
					Shell.SetNavBarIsVisible(this, false);
					BindingContext = {|#1:viewModel|};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the HomePage constructor"));
	}

	[TestCase("SetValue(BindingContextProperty, new CompanyViewModel());", TestName = "Bind_SetValueOfBindingContextAfterContext_ReportsNothing")]
	[TestCase("SetValue(ViewModelLocator.AutoWireProperty, true);", TestName = "Bind_SetValueOfOwnAttachedPropertyAfterContext_ReportsNothing")]
	[TestCase("ViewModelLocator.Attach(this);", TestName = "Bind_OwnHelperAfterContext_ReportsNothing")]
	[TestCase("Shell.SetNavBarIsVisible(this, false); ViewModelLocator.Attach(this);", TestName = "Bind_SetupCallThenOwnHelperAfterContext_ReportsNothing")]
	[TestCase("AppShell.SetNavBarIsVisible(this, false);", TestName = "Bind_AppClassNamedLikeShellAfterContext_ReportsNothing")]
	[TestCase("this.SetBinding(BindingContextProperty, new Binding(\".\", source: new CompanyViewModel()));", TestName = "Bind_BindingOnTheContextAfterContext_ReportsNothing")]
	[TestCase("var property = ViewModelLocator.AutoWireProperty; SetValue(property, true);", TestName = "Bind_PropertyInALocalAfterContext_ReportsNothing")]
	[TestCase("On<iOS>().SetUseSafeArea(true).AttachLocator(this);", TestName = "Bind_OwnExtensionAfterOnAfterContext_ReportsNothing")]
	[TestCase("SetValue(Keys.WiredPropertyKey, true);", TestName = "Bind_ReadOnlyPropertyKeyAfterContext_ReportsNothing")]
	[TestCase("Shell.SetTitleView(this, new Label().Invoke(_ => BindingContext = new CompanyViewModel()));", TestName = "Bind_LambdaReplacesTheContextAfterContext_ReportsNothing")]
	public async Task Bind_CallThatCanReplaceTheContext_ReportsNothing(string setupStatements)
	{
		// Arrange
		var code =
			$$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					{{setupStatements}}
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(platformUsings + code + setupHelpers + Locator));
	}

	[Test]
	public async Task Bind_AttachedPropertyOfAReferencedAssemblyAfterContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					SetValue(Package.PackageLocator.AutoWireProperty, new CompanyViewModel());
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		const string packageCode =
			"""
			using Microsoft.Maui.Controls;

			namespace Package;

			public static class PackageLocator
			{
				public static readonly BindableProperty AutoWireProperty = BindableProperty.CreateAttached("AutoWire", typeof(object), typeof(PackageLocator), null, propertyChanged: static (view, _, newValue) => view.BindingContext = newValue);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(CreateSource(code), packageCode);
	}

	[Test]
	public async Task Bind_SetupCallOnMatchingPage_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Shell.SetNavBarIsVisible(this, false);
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_SetupCallOnPageWhoseOnPropertyChangedReplacesTheContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Shell.SetNavBarIsVisible(this, false);
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}

				protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
				{
					base.OnPropertyChanged(propertyName);

					// The base constructor raises this too, before a new context can be applied.
					if (propertyName == Shell.NavBarIsVisibleProperty.PropertyName)
					{
						ViewModelLocator.Attach(this);
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code + Locator));
	}
}