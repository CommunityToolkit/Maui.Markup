using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeBasePageShapeTests
{
	const string oneLevelSharedProject =
		"""
		public abstract class BasePage<T> : ContentPage
			where T : class
		{
			protected BasePage(T viewModel)
			{
				base.BindingContext = viewModel;
				Title = "Home";
			}
		}
		""";

	const string twoLevelSharedProject =
		"""
		public abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
			where T : class;

		public abstract class BasePage : ContentPage
		{
			protected BasePage(object? viewModel = null)
			{
				BindingContext = viewModel;
			}
		}
		""";

	[TestCase(oneLevelSharedProject, TestName = "Bind_OneLevelBasePageInAReferencedProject_ReportsNothing")]
	[TestCase(twoLevelSharedProject, TestName = "Bind_TwoLevelBasePageInAReferencedProject_ReportsNothing")]
	public async Task Bind_BasePageInAReferencedProject_ReportsNothing(string sharedProject)
	{
		// Arrange
		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(CreateSource(page), CreateOtherSource(sharedProject));
	}

	[TestCase(oneLevelSharedProject, TestName = "Bind_WrongGetterWithAOneLevelBasePageInAReferencedProject_ReportsNothing")]
	[TestCase(twoLevelSharedProject, TestName = "Bind_WrongGetterWithATwoLevelBasePageInAReferencedProject_ReportsNothing")]
	public async Task Bind_WrongGetterWithABasePageInAReferencedProject_ReportsNothing(string sharedProject)
	{
		// Arrange
		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(CreateSource(page), CreateOtherSource(sharedProject));
	}

	[Test]
	public async Task Bind_PageSetsItsOwnContextWithABasePageInAReferencedProject_ReportsNothing()
	{
		// Arrange
		const string page =
			"""
			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(CreateSource(page), CreateOtherSource(twoLevelSharedProject));
	}

	[Test]
	public async Task Bind_GenericPageSetsTheContextAndTheRootPageSubscribes_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage()
				{
					BindingContextChanged += HandleBindingContextChanged;
				}

				void HandleBindingContextChanged(object? sender, EventArgs e) => ViewModelLocator.Attach(this);
			}

			abstract class BasePage<T> : BasePage
				where T : class
			{
				protected BasePage(T viewModel)
				{
					base.BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_GenericMiddlePageSetsTheContext_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			interface IAnalytics;

			abstract class BasePage : ContentPage
			{
				protected BasePage(IAnalytics? analytics, bool isModal = false)
				{
					Analytics = analytics;
					Shell.SetNavBarIsVisible(this, !isModal);
				}

				protected IAnalytics? Analytics { get; }
			}

			abstract class BasePage<T> : BasePage
				where T : class
			{
				protected BasePage(in T viewModel, in IAnalytics? analytics) : base(analytics)
				{
					base.BindingContext = viewModel;
				}

				protected new T BindingContext => (T)base.BindingContext;
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, null)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage<PersonViewModel> constructor"));
	}

	[Test]
	public async Task Bind_GenericMiddlePageOfThreeLevelsSetsTheContext_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			interface IAnalytics;

			abstract class BasePage : ContentPage
			{
				protected BasePage(IAnalytics? analytics, bool isModal = false)
				{
					Analytics = analytics;
					Shell.SetNavBarIsVisible(this, !isModal);
				}

				protected IAnalytics? Analytics { get; }
			}

			abstract class BasePage<T> : BasePage
				where T : class
			{
				protected BasePage(in T viewModel, in IAnalytics? analytics) : base(analytics)
				{
					base.BindingContext = viewModel;
				}

				protected new T BindingContext => (T)base.BindingContext;
			}

			abstract class ListPage<T>(T viewModel, IAnalytics? analytics) : BasePage<T>(viewModel, analytics)
				where T : class;
			""";

		const string page =
			"""
			class HomePage : ListPage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|}, null)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage<PersonViewModel> constructor"));
	}

	[Test]
	public async Task Bind_RootPageWithoutAConstructor_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage : ContentPage
			{
				protected override void OnAppearing()
				{
					base.OnAppearing();
					System.Diagnostics.Debug.WriteLine(Title);
				}
			}

			abstract class BasePage<T> : BasePage
				where T : class
			{
				protected BasePage(T viewModel)
				{
					base.BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage<PersonViewModel> constructor"));
	}

	[Test]
	public async Task Bind_ViewModelAsTheLastArgument_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}

			abstract class GalleryPage<T> : BasePage<T>
				where T : class
			{
				protected GalleryPage(string title, object? analytics, T viewModel) : base(viewModel)
				{
					Title = title;
					Padding = 0;
				}
			}
			""";

		const string page =
			"""
			class HomePage : GalleryPage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base("Home", null, {|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_ViewModelAsTheLastArgumentWithMatchingGetter_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}

			abstract class GalleryPage<T> : BasePage<T>
				where T : class
			{
				protected GalleryPage(string title, object? analytics, T viewModel) : base(viewModel)
				{
					Title = title;
					Padding = 0;
				}
			}
			""";

		const string page =
			"""
			class HomePage : GalleryPage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base("Home", null, viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_OptionalViewModelNotPassed_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null, bool isModal = false)
				{
					BindingContext = viewModel;
					Shell.SetNavBarIsVisible(this, !isModal);
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage
			{
				public HomePage() : base(isModal: true)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_PageWithoutABaseCall_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null, bool isModal = false)
				{
					BindingContext = viewModel;
					Shell.SetNavBarIsVisible(this, !isModal);
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage
			{
				public HomePage()
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_GenericListPageBuildsTheContent_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}

			abstract class ListPage<T> : BasePage<T>
				where T : PersonViewModel
			{
				protected ListPage(string title, T viewModel) : base(viewModel)
				{
					Title = title;
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name) };
				}
			}
			""";

		const string page =
			"""
			class HomePage(EmployeeViewModel viewModel) : ListPage<EmployeeViewModel>("Home", viewModel);
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_GenericListPageOfAnyViewModel_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class ListPage<T> : BasePage<T>
				where T : class
			{
				public ListPage(T viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_OtherPartOfAPartialBasePageReplacesTheContext_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract partial class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		const string otherPart =
			"""
			abstract partial class BasePage
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page + Environment.NewLine + otherPart), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_PageOverrideReplacesTheContext_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					ViewModelLocator.Attach(this);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_GenericPageOverrideReplacesTheContext_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class
			{
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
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
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_PackagePageOverrideReplacesTheContext_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			using Package;

			abstract class BasePage<T> : LocatorPage
				where T : class
			{
				protected BasePage(T viewModel) : base(static () => new CompanyViewModel())
				{
					base.BindingContext = viewModel;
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

			public abstract class LocatorPage(Func<object> createViewModel) : ContentPage
			{
				bool isAttached;

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					if (!isAttached)
					{
						isAttached = true;
						BindingContext = createViewModel();
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerWithSecondFileAndReferencedAssemblyAsync(CreateSource(page), CreateBasePageFile(basePages), packageCode);
	}

	[Test]
	public async Task Bind_NullGuardBeforeTheContext_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel)
				{
					ArgumentNullException.ThrowIfNull(viewModel);
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_MarkupCallAfterTheContext_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					this.DynamicResource(BackgroundColorProperty, "PageBackground");
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_MiddlePageKeepsTheViewModel_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class
			{
				protected T ViewModel { get; } = viewModel;
			}

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_PageCreatesTheViewModel_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage() : base({|#1:new PersonViewModel()|})
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_PageTitleWithWrongGetter_ReportsError()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
				{
					this.Bind(TitleProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BasePage constructor"));
	}

	[Test]
	public async Task Bind_BasePageBindsTheTitle_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T>(T viewModel) : BasePage(viewModel)
				where T : class;

			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel = null)
				{
					BindingContext = viewModel;
					this.Bind(TitleProperty, static (ViewModelBase vm) => vm.Name);
				}
			}
			""";

		const string page =
			"""
			class HomePage : BasePage<DerivedViewModel>
			{
				public HomePage(DerivedViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (DerivedViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	[Test]
	public async Task Bind_DerivedViewModelThroughTheBasePageProperty_ReportsNothing()
	{
		// Arrange
		const string basePages =
			"""
			abstract class BasePage<T> : BasePage
				where T : class
			{
				protected BasePage(T viewModel)
				{
					ViewModel = viewModel;
					base.BindingContext = ViewModel;
				}

				protected T ViewModel { get; }
			}

			abstract class BasePage : ContentPage;
			""";

		const string page =
			"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(EmployeeViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (EmployeeViewModel vm) => vm.Name) };
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(page), CreateBasePageFile(basePages));
	}

	static string CreateBasePageFile(string basePages) => CreateOtherSource(basePages + TypedBindingContextTypePageSetupTests.Locator);
}