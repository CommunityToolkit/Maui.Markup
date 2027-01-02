using System.Text.RegularExpressions;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeBasePageTests
{
	// iOSSpecific has its own Page, which would make the Controls name ambiguous.
	const string baseFileUsings =
		"""
		using Microsoft.Maui;
		using Microsoft.Maui.Controls.PlatformConfiguration;
		using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
		using Page = Microsoft.Maui.Controls.Page;

		""";

	const string managerViewModel =
		"""

		class ManagerViewModel : PersonViewModel
		{
			public CompanyViewModel Company { get; } = new();
		}
		""";

	[TestCaseSource(nameof(ReportedBasePages))]
	public async Task Bind_ContextSetByABasePage_ReportsError(string basePages, string page)
	{
		// Arrange
		var expected = CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), expected);
	}

	[Test]
	public async Task Bind_TwoLevelsInOneFile_ReportsError()
	{
		// Arrange
		const string code =
			"""
			abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
				where TViewModel : class
			{
				public new TViewModel BindingContext => (TViewModel)base.BindingContext;
			}

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					if (string.IsNullOrWhiteSpace(Title))
					{
						Title = GetType().Name;
					}
				}
			}

			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[TestCaseSource(nameof(SilentBasePages))]
	public async Task Bind_BasePageCodeThatIsCorrect_ReportsNothing(string basePages, string page)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages + managerViewModel));
	}

	[TestCaseSource(nameof(ReportedExpressionBodiedPages))]
	public async Task Bind_ContextSetByABasePageAndBuiltInAnExpressionBody_ReportsError(string basePages, string page)
	{
		// Arrange
		var expected = CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), expected);
	}

	[TestCaseSource(nameof(SilentExpressionBodiedPages))]
	public async Task Bind_ExpressionBodiedPageThatIsCorrect_ReportsNothing(string basePages, string page)
	{
		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages + managerViewModel));
	}

	[TestCase("{ this.Content(new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)); }", "Bind", TestName = "Bind_ContentCallInABlock_ReportsError")]
	[TestCase("=> this.Content(new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name));", "Bind", TestName = "Bind_ContentCallAsAnExpressionBody_ReportsError")]
	[TestCase("{ this.Bind(Page.TitleProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name); }", "Bind", TestName = "Bind_PageBindingInABlock_ReportsError")]
	[TestCase("=> this.Bind(Page.TitleProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);", "Bind", TestName = "Bind_PageBindingAsAnExpressionBody_ReportsError")]
	public async Task Bind_InPageThatSetsUpItself_ReportsError(string body, string method)
	{
		// Arrange
		var code =
			$$"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel) => BindingContext = viewModel;
			}

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}) {{body}}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor", $"{method} getter"));
	}

	[TestCase("{ this.BindingContext(viewModel).Padding(12); }", TestName = "Bind_BaseBlockSetsTheContextWithAChain_ReportsError")]
	[TestCase("=> this.BindingContext(viewModel).Padding(12);", TestName = "Bind_BaseExpressionBodySetsTheContextWithAChain_ReportsError")]
	[TestCase("=> this.BindingContext(viewModel);", TestName = "Bind_BaseExpressionBodyCallsBindingContext_ReportsError")]
	public async Task Bind_ContextSetByABaseConstructorThatAnotherOneCalls_ReportsError(string body)
	{
		// Arrange
		var code =
			$$"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel) {{body}}

				protected BasePage(object viewModel, string title) : this(viewModel) => Title = title;
			}

			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, "Home")
					=> Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[TestCase("public HomePage(PersonViewModel viewModel) : base(viewModel) => Content = new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name);", TestName = "Bind_ExpressionBodiedPageWithTheRightType_ReportsNothing")]
	[TestCase("public HomePage(PersonViewModel viewModel) : base(viewModel) => Build(); void Build() => Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);", TestName = "Bind_ContentAssignedByAnExpressionBodiedMethod_ReportsNothing")]
	[TestCase("public HomePage(PersonViewModel viewModel) : base(viewModel) { } View Card => Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);", TestName = "Bind_ContentAssignedByAnExpressionBodiedProperty_ReportsNothing")]
	[TestCase("public HomePage(PersonViewModel viewModel) : base(viewModel) => Loaded += (sender, args) => Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);", TestName = "Bind_ContentAssignedByAHandlerInAnExpressionBody_ReportsNothing")]
	public async Task Bind_OutsideWhatAnExpressionBodiedConstructorRuns_ReportsNothing(string members)
	{
		// Arrange
		var code =
			$$"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel) => BindingContext = viewModel;
			}

			class HomePage : BasePage
			{
				{{members}}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_PackageLocatorPropertyInTheBasePage_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			using Package;

			abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
				where TViewModel : class
			{
				public new TViewModel BindingContext => (TViewModel)base.BindingContext;
			}

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Shell.SetNavBarIsVisible(this, false);
					SetValue(PackageLocator.AutoWireProperty, new CompanyViewModel());
				}
			}
			""";

		const string page =
			"""
			using Package;

			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		const string packageCode =
			"""
			using System;
			using Microsoft.Maui.Controls;

			namespace Package;

			public static class PackageLocator
			{
				public static readonly BindableProperty AutoWireProperty = BindableProperty.CreateAttached("AutoWire", typeof(object), typeof(PackageLocator), null, propertyChanged: static (view, _, newValue) => view.BindingContext = newValue);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithSecondFileAndReferencedAssemblyAsync(CreateSource(page), CreateBasePageFile(basePages), packageCode);
	}

	[Test]
	public async Task Bind_BasePageFromAPackage_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			using Package;

			abstract class BasePage<T>(T viewModel) : BasePage(viewModel, static viewModel => new CompanyViewModel())
				where T : class;
			""";

		const string page =
			"""
			using Package;

			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		const string packageCode =
			"""
			using System;
			using Microsoft.Maui.Controls;

			namespace Package;

			public abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel, Func<object?, object> map)
				{
					BindingContext = map(viewModel);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithSecondFileAndReferencedAssemblyAsync(CreateSource(page), CreateBasePageFile(basePages), packageCode);
	}

	[Test]
	public async Task Bind_MiddlePageFromAPackage_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			using Package;

			abstract class BasePage<T>(T viewModel) : MiddlePage(viewModel, new CompanyViewModel())
				where T : class;
			""";

		const string page =
			"""
			using Package;

			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		const string packageCode =
			"""
			using System;
			using Microsoft.Maui.Controls;

			namespace Package;

			public abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel)
				{
					BindingContext = viewModel;
				}
			}

			public abstract class MiddlePage : RootPage
			{
				protected MiddlePage(object? viewModel, object replacement) : base(viewModel)
				{
					BindingContext = replacement;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithSecondFileAndReferencedAssemblyAsync(CreateSource(page), CreateBasePageFile(basePages), packageCode);
	}

	// Only a constructor with one statement can be written as an expression body
	static IEnumerable<TestCaseData> WithExpressionBodiedPages(IEnumerable<TestCaseData> testCases)
	{
		foreach (var testCase in testCases)
		{
			var page = (string)testCase.Arguments[1]!;
			var expressionBodiedPage = Regex.Replace(page, @"(?<initializer>: base\(.*\))\s*\{\s*(?<statement>[^\r\n]+;)\s*\}", "${initializer} => ${statement}");
			if (expressionBodiedPage != page)
			{
				yield return new TestCaseData(testCase.Arguments[0], expressionBodiedPage).SetName($"{testCase.TestName}_ExpressionBodiedPage");
			}
		}
	}

	static IEnumerable<TestCaseData> ReportedExpressionBodiedPages() => WithExpressionBodiedPages(ReportedBasePages());

	static IEnumerable<TestCaseData> SilentExpressionBodiedPages() => WithExpressionBodiedPages(SilentBasePages());

	static IEnumerable<TestCaseData> ReportedBasePages()
	{
		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel, bool shouldUseSafeArea = true) : BasePage(viewModel, shouldUseSafeArea)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null, bool shouldUseSafeArea = true)
			{
				BindingContext = viewModel;
				Padding = 12;
				On<iOS>().SetUseSafeArea(shouldUseSafeArea);
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}

			protected override void OnAppearing()
			{
				base.OnAppearing();
				System.Diagnostics.Debug.WriteLine($"OnAppearing: {Title}");
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsSafeAreaAndDefaultTitle_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Shell.SetNavBarIsVisible(this, false);
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TwoLevelsAndSetupCallInThePage_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Shell.SetNavBarIsVisible(this, false);
				SetDynamicResource(BackgroundColorProperty, "PageBackground");
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_SetupCallInTheBasePage_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Padding = 12;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TwoLevelsWithPrimaryConstructors_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel, SafeAreaEdges? safeAreaEdges = null) : BasePage(viewModel, safeAreaEdges)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null, SafeAreaEdges? safeAreaEdges = null)
			{
				BindingContext = viewModel;
				Padding = 24;
				SafeAreaEdges = safeAreaEdges ?? SafeAreaEdges.Default;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType()?.Name;
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsSafeAreaEdgesAndDefaultTitle_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel, string title) : base(viewModel)
			{
				Title = title;
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				base.BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, "Home")
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OrdinaryConstructors_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}

		abstract class ListPage<T>(T viewModel) : BasePage<T>(viewModel)
			where T : class;
		""", """
		class HomePage : ListPage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_ThreeLevels_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel, string title) : BasePage(title: title, viewModel: viewModel)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object viewModel, string title)
			{
				BindingContext = viewModel;
				Title = title;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(title: "Home", viewModel: {|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_NamedArguments_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel, "Home")
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel)
			{
				BindingContext = viewModel;
			}

			protected BasePage(object? viewModel, string title) : this(viewModel)
			{
				Title = title;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_ThisConstructorOverload_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel, string title = "Home", bool isModal = false) : BasePage(viewModel, title)
			where T : class
		{
			public bool IsModal { get; } = isModal;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null, string title = "", double padding = 12)
			{
				BindingContext = viewModel;
				Title = title;
				Padding = padding;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OptionalArgumentsLeftOut_ReportsError");

		yield return new TestCaseData("""
		interface IAnalytics;

		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(in T viewModel, IAnalytics? analytics) : base(viewModel)
			{
				Analytics = analytics;
			}

			protected IAnalytics? Analytics { get; }

			protected new T BindingContext => (T)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, null)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageKeepsAService_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}
		}
		""", """
		class HomePage : BasePage
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OneLevelWithATitleCheck_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel, string title) : base(viewModel) => Title = title;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel) => BindingContext = viewModel;
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, "Home")
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_ExpressionBodiedConstructors_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel)
			{
				BindingContext = viewModel;
			}

			protected BasePage(string title)
			{
				Title = title;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OverloadsWithTheSameParameterCount_ReportsError");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Header = "Home";
			}

			string Header
			{
				set => Title = value;
			}

			protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null) => base.OnPropertyChanged(propertyName);
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
			}
		}
		""").SetName("Bind_HarmlessOwnProperty_ReportsError");
	}

	static IEnumerable<TestCaseData> SilentBasePages()
	{
		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Shell.SetNavBarIsVisible(this, false);
				SetValue(ViewModelLocator.AutoWireProperty, true);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsItsOwnAttachedProperty_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel) : base(viewModel)
			{
				Shell.SetNavBarIsVisible(this, false);
				SetValue(BindingContextProperty, new CompanyViewModel());
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageSetsTheContextProperty_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel, bool shouldUseSafeArea = true) : BasePage(viewModel, shouldUseSafeArea)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null, bool shouldUseSafeArea = true)
			{
				BindingContext = viewModel;
				Padding = 12;
				On<iOS>().SetUseSafeArea(shouldUseSafeArea);
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}

			protected override void OnAppearing()
			{
				base.OnAppearing();
				System.Diagnostics.Debug.WriteLine($"OnAppearing: {Title}");
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = new CompanyViewModel();
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsSomethingElse_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = ViewModelLocator.Resolve(viewModel);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsWhatAppCodeReturns_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				if (viewModel is PersonViewModel)
				{
					BindingContext = new CompanyViewModel();
				}
				else
				{
					BindingContext = viewModel;
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsItInACondition_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				if (viewModel is ManagerViewModel manager)
				{
					BindingContext = manager.Company;
				}
			}
		}
		""", """
		class HomePage : BasePage<ManagerViewModel>
		{
			public HomePage(ManagerViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageReplacesItInACondition_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Configure();
			}

			void Configure() => ViewModelLocator.Attach(this);
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageCallsItsOwnMethodAfter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				ViewModelLocator.Attach(this);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageCallsALocatorAfter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				this.UseViewModel();
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageCallsAnExtensionAfter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				ViewModelLocator.SetAutoWire(this, true);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageCallsAnAttachedSetterAfter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel) : base(viewModel)
			{
				ViewModelLocator.Attach(this);
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageCallsALocator_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel, CompanyViewModel company) : base(viewModel)
			{
				BindingContext = company;
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageReplacesIt_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel)
			{
				BindingContext = company;
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_PageReplacesIt_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				OnCreated();
			}

			protected virtual void OnCreated()
			{
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}

			protected override void OnCreated() => ViewModelLocator.Attach(this);
		}
		""").SetName("Bind_PageOverridesAHook_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}

			protected new object? BindingContext { get; set; }
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_NewPropertyHidesTheContext_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}

			protected new object? BindingContext
			{
				get => base.BindingContext;
				set => base.BindingContext = ViewModelLocator.Resolve(value);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_NewPropertyChangesTheValue_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(PersonViewModel viewModel) : BasePage(viewModel)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel)
			{
				BindingContext = viewModel;
			}

			protected BasePage(PersonViewModel viewModel)
			{
				ViewModelLocator.Attach(this);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OtherOverloadIsCalled_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel, object? company = null) : BasePage(viewModel, company)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null, object? company = null)
			{
				BindingContext = company ?? viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OptionalContextWins_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel, CompanyViewModel company) : BasePage(company, viewModel)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel, object? other)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageSwapsTheArguments_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel, CompanyViewModel company) : BasePage(other: viewModel, viewModel: company)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel, object? other)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel, CompanyViewModel company) : base(company: company, viewModel: viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_NamedArgumentsSwapped_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(ManagerViewModel viewModel) : BasePage(viewModel.Company)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<ManagerViewModel>
		{
			public HomePage(ManagerViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePagePassesAnotherObject_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				viewModel = ViewModelLocator.Resolve(viewModel);
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageReassignsTheParameterOfTwoLevels_ReportsNothing");

		yield return new TestCaseData("""
		class Wrapper : CompanyViewModel
		{
			public static implicit operator Wrapper(PersonViewModel person) => new();
		}

		abstract class BasePage<T>(Wrapper viewModel) : BasePage(viewModel)
			where T : class;

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BaseParameterConverts_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
			where T : class
		{
			protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
			{
				base.OnPropertyChanged(propertyName);
				if (propertyName is nameof(Padding))
				{
					BindingContext = new CompanyViewModel();
				}
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Padding = 12;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageReplacesItInAnOverride_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContextChanged += Reset;
				BindingContext = viewModel;
			}

			void Reset(object? sender, EventArgs e)
			{
				BindingContextChanged -= Reset;
				BindingContext = new CompanyViewModel();
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageHandlesContextChanged_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContextChanged += HandleBindingContextChanged;
				BindingContext = viewModel;
			}

			void HandleBindingContextChanged(object? sender, EventArgs e) => ViewModelLocator.Attach(this);
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageHandlerCallsALocator_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContextChanged += (_, _) => ViewModelLocator.Attach(this);
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageLambdaHandlerCallsALocator_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = "Home";
					ViewModelLocator.Attach(this);
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TitleCheckAlsoAttaches_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Padding = 12;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TwoLevelsWithMatchingGetter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel) : base(viewModel)
			{
				this.SetBinding(BindingContextProperty, new Binding("Company", source: viewModel));
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<ManagerViewModel>
		{
			public HomePage(ManagerViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_MiddlePageBindsTheContext_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<T> : BasePage
			where T : class
		{
			protected BasePage(T viewModel) : this(viewModel, new CompanyViewModel())
			{
			}

			protected BasePage(object? viewModel, CompanyViewModel company) : base(company)
			{
			}
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_ThisOverloadPassesAnotherObject_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				if (string.IsNullOrWhiteSpace(Title))
				{
					Title = GetType().Name;
				}
			}
		}
		""", """
		class HomePage : BasePage<ManagerViewModel>
		{
			public HomePage(ManagerViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new ContentView { BindingContext = viewModel.Company, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) } };
			}
		}
		""").SetName("Bind_ChildHasItsOwnContext_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				ViewModelLocator.Attach(this);
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsItAfterAttachingWithMatchingGetter_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				ViewModelLocator.Attach(this);
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_PageCallsALocator_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				Model = viewModel;
			}

			object? Model
			{
				set => BindingContext = ViewModelLocator.Resolve(value);
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_BasePageSetsItFromAProperty_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				GetType(this);
			}

			static void GetType(Page page) => ViewModelLocator.Attach(page);
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_GetTypeIsAMethodOfTheApp_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}

			bool isAttached;

			protected override void OnBindingContextChanged()
			{
				base.OnBindingContextChanged();
				if (!isAttached)
				{
					isAttached = true;
					ViewModelLocator.Attach(this);
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TwoLevelsOverrideCallsALocator_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Header = "Home";
			}

			string Header
			{
				set
				{
					Title = value;
					ViewModelLocator.Attach(this);
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TwoLevelsOwnPropertyAttaches_ReportsNothing");

		yield return new TestCaseData("""
		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
				Header = "Home";
			}

			string Header
			{
				set
				{
					Title = value;
					this.UseViewModel();
				}
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_OwnPropertyCallsAnExtension_ReportsNothing");

		yield return new TestCaseData("""
		static class Titles
		{
			static BasePage? page;

			public static void Remember(BasePage created) => page = created;

			public static string Create()
			{
				if (page is not null)
				{
					ViewModelLocator.Attach(page);
				}
				return "Home";
			}
		}

		abstract class BasePage<TViewModel>(TViewModel viewModel) : BasePage(viewModel)
			where TViewModel : class
		{
			public new TViewModel BindingContext => (TViewModel)base.BindingContext;
		}

		abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				Titles.Remember(this);
				BindingContext = viewModel;
				Title = Titles.Create();
			}
		}
		""", """
		class HomePage : BasePage<PersonViewModel>
		{
			public HomePage(PersonViewModel viewModel) : base(viewModel)
			{
				Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			}
		}
		""").SetName("Bind_TitleComesFromAnAppMethod_ReportsNothing");
	}

	static string CreateBasePageFile(string basePages) => CreateOtherSource(baseFileUsings + basePages + TypedBindingContextTypePageSetupTests.Locator);
}