using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>More cases whose BindingContext a base page sets.</summary>
partial class TypedBindingContextAnalyzerRuntimeTests
{
	static IEnumerable<TestCaseData> BasePageShapePositiveCases()
	{
		yield return Case("GenericMiddlePageSetsTheContext", static () => _ = new GenericMiddlePageSetsTheContextHomePage(new PersonViewModel()));
		yield return Case("GenericMiddlePageOfThreeLevels", static () => _ = new GenericMiddlePageOfThreeLevelsHomePage(new PersonViewModel()));
		yield return Case("RootPageWithoutAConstructor", static () => _ = new RootPageWithoutAConstructorHomePage(new PersonViewModel()));
		yield return Case("ViewModelAsTheLastArgument", static () => _ = new ViewModelAsTheLastArgumentHomePage(new PersonViewModel()));
		yield return Case("NullGuardBeforeTheContext", static () => _ = new NullGuardBeforeTheContextHomePage(new PersonViewModel()));
		yield return Case("MarkupCallAfterTheContext", static () => _ = new MarkupCallAfterTheContextHomePage(new PersonViewModel()));
		yield return Case("MiddlePageKeepsTheViewModel", static () => _ = new MiddlePageKeepsTheViewModelHomePage(new PersonViewModel()));
		yield return Case("PageCreatesTheViewModel", static () => _ = new PageCreatesTheViewModelHomePage());
		yield return Case("PageTitleWithWrongGetter", static () => _ = new PageTitleWithWrongGetterHomePage(new PersonViewModel()));
		yield return Case("SharedProjectBasePageWithWrongGetter", static () => _ = new SharedProjectBasePageWithWrongGetterHomePage(new PersonViewModel()));
	}

	static IEnumerable<TestCaseData> BasePageShapeReplacedContextCases()
	{
		yield return ReplacedContextCase("GenericPageSetsTheContextAndTheRootPageSubscribes", static () => new GenericPageSetsTheContextAndTheRootPageSubscribesHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OptionalViewModelNotPassed", static () =>
		{
			var page = new OptionalViewModelNotPassedHomePage();
			page.BindingContext = new CompanyViewModel();
			return page.Label;
		});
		yield return ReplacedContextCase("PageWithoutABaseCall", static () =>
		{
			var page = new PageWithoutABaseCallHomePage();
			page.BindingContext = new CompanyViewModel();
			return page.Label;
		});
		yield return ReplacedContextCase("GenericListPageOfAnyViewModel", static () => new GenericListPageOfAnyViewModelListPage<CompanyViewModel>(new CompanyViewModel()).Label);
		yield return ReplacedContextCase("OtherPartOfAPartialBasePage", static () => new OtherPartOfAPartialBasePageHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PageOverrideReplacesTheContext", static () => new PageOverrideReplacesTheContextHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("GenericPageOverrideReplacesTheContext", static () => new GenericPageOverrideReplacesTheContextHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PackagePageOverrideReplacesTheContext", static () => new PackagePageOverrideReplacesTheContextHomePage(new PersonViewModel()).Label);
	}

	static IEnumerable<TestCaseData> BasePageShapeMatchingContextCases()
	{
		yield return new TestCaseData((Func<Label>)(static () => new ViewModelAsTheLastArgumentWithMatchingGetterHomePage(new PersonViewModel { Name = "Ada" }).Label), typeof(PersonViewModel)).SetName("MatchingContext_ViewModelAsTheLastArgumentWithMatchingGetter_LabelEndsWithTheViewModelPassedIn");
		yield return new TestCaseData((Func<Label>)(static () => new GenericListPageBuildsTheContentHomePage(new EmployeeViewModel { Name = "Ada" }).Label), typeof(EmployeeViewModel)).SetName("MatchingContext_GenericListPageBuildsTheContent_LabelEndsWithTheViewModelPassedIn");
		yield return new TestCaseData((Func<Label>)(static () => new BasePageBindsTheTitleHomePage(new DerivedViewModel { Name = "Ada" }).Label), typeof(DerivedViewModel)).SetName("MatchingContext_BasePageBindsTheTitle_LabelEndsWithTheViewModelPassedIn");
		yield return new TestCaseData((Func<Label>)(static () => new DerivedViewModelThroughTheBasePagePropertyHomePage(new EmployeeViewModel { Name = "Ada" }).Label), typeof(EmployeeViewModel)).SetName("MatchingContext_DerivedViewModelThroughTheBasePageProperty_LabelEndsWithTheViewModelPassedIn");
		yield return new TestCaseData((Func<Label>)(static () => new SharedProjectBasePageHomePage(new PersonViewModel { Name = "Ada" }).Label), typeof(PersonViewModel)).SetName("MatchingContext_SharedProjectBasePage_LabelEndsWithTheViewModelPassedIn");
	}

	[TestCaseSource(nameof(BasePageShapeMatchingContextCases))]
	public void MatchingContext_LabelEndsWithTheViewModelPassedIn(Func<Label> createLabel, Type viewModelType)
	{
		// Act
		var label = createLabel();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.BindingContext, Is.TypeOf(viewModelType));
			Assert.That(label.Text, Is.EqualTo("Ada"));
		});
	}

	class StaffViewModel : KeptAliveViewModel
	{
		public string Name { get; set; } = string.Empty;
	}

	sealed class EmployeeViewModel : StaffViewModel;

	class ViewModelBase : KeptAliveViewModel
	{
		public string Name { get; set; } = string.Empty;
	}

	sealed class DerivedViewModel : ViewModelBase;

#pragma warning disable MCTM001
	interface IGenericMiddlePageSetsTheContextAnalytics;

	abstract class GenericMiddlePageSetsTheContextBasePage : ContentPage
	{
		protected GenericMiddlePageSetsTheContextBasePage(IGenericMiddlePageSetsTheContextAnalytics? analytics, bool isModal = false)
		{
			Analytics = analytics;
			Shell.SetNavBarIsVisible(this, !isModal);
		}

		protected IGenericMiddlePageSetsTheContextAnalytics? Analytics { get; }
	}

	abstract class GenericMiddlePageSetsTheContextBasePage<T> : GenericMiddlePageSetsTheContextBasePage
		where T : class
	{
		protected GenericMiddlePageSetsTheContextBasePage(in T viewModel, in IGenericMiddlePageSetsTheContextAnalytics? analytics) : base(analytics)
		{
			base.BindingContext = viewModel;
		}

		protected new T BindingContext => (T)base.BindingContext;
	}

	class GenericMiddlePageSetsTheContextHomePage : GenericMiddlePageSetsTheContextBasePage<PersonViewModel>
	{
		public GenericMiddlePageSetsTheContextHomePage(PersonViewModel viewModel) : base(viewModel, null)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	interface IGenericMiddlePageOfThreeLevelsAnalytics;

	abstract class GenericMiddlePageOfThreeLevelsBasePage : ContentPage
	{
		protected GenericMiddlePageOfThreeLevelsBasePage(IGenericMiddlePageOfThreeLevelsAnalytics? analytics, bool isModal = false)
		{
			Analytics = analytics;
			Shell.SetNavBarIsVisible(this, !isModal);
		}

		protected IGenericMiddlePageOfThreeLevelsAnalytics? Analytics { get; }
	}

	abstract class GenericMiddlePageOfThreeLevelsBasePage<T> : GenericMiddlePageOfThreeLevelsBasePage
		where T : class
	{
		protected GenericMiddlePageOfThreeLevelsBasePage(in T viewModel, in IGenericMiddlePageOfThreeLevelsAnalytics? analytics) : base(analytics)
		{
			base.BindingContext = viewModel;
		}

		protected new T BindingContext => (T)base.BindingContext;
	}

	abstract class GenericMiddlePageOfThreeLevelsListPage<T>(T viewModel, IGenericMiddlePageOfThreeLevelsAnalytics? analytics) : GenericMiddlePageOfThreeLevelsBasePage<T>(viewModel, analytics)
		where T : class;

	class GenericMiddlePageOfThreeLevelsHomePage : GenericMiddlePageOfThreeLevelsListPage<PersonViewModel>
	{
		public GenericMiddlePageOfThreeLevelsHomePage(PersonViewModel viewModel) : base(viewModel, null)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class RootPageWithoutAConstructorBasePage : ContentPage
	{
		protected override void OnAppearing()
		{
			base.OnAppearing();
			System.Diagnostics.Debug.WriteLine(Title);
		}
	}

	abstract class RootPageWithoutAConstructorBasePage<T> : RootPageWithoutAConstructorBasePage
		where T : class
	{
		protected RootPageWithoutAConstructorBasePage(T viewModel)
		{
			base.BindingContext = viewModel;
		}
	}

	class RootPageWithoutAConstructorHomePage : RootPageWithoutAConstructorBasePage<PersonViewModel>
	{
		public RootPageWithoutAConstructorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class ViewModelAsTheLastArgumentBasePage<T>(T viewModel) : ViewModelAsTheLastArgumentBasePage(viewModel)
		where T : class;

	abstract class ViewModelAsTheLastArgumentBasePage : ContentPage
	{
		protected ViewModelAsTheLastArgumentBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	abstract class ViewModelAsTheLastArgumentGalleryPage<T> : ViewModelAsTheLastArgumentBasePage<T>
		where T : class
	{
		protected ViewModelAsTheLastArgumentGalleryPage(string title, object? analytics, T viewModel) : base(viewModel)
		{
			Title = title;
			Padding = 0;
		}
	}

	class ViewModelAsTheLastArgumentHomePage : ViewModelAsTheLastArgumentGalleryPage<PersonViewModel>
	{
		public ViewModelAsTheLastArgumentHomePage(PersonViewModel viewModel) : base("Home", null, viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class NullGuardBeforeTheContextBasePage<T>(T viewModel) : NullGuardBeforeTheContextBasePage(viewModel)
		where T : class;

	abstract class NullGuardBeforeTheContextBasePage : ContentPage
	{
		protected NullGuardBeforeTheContextBasePage(object viewModel)
		{
			ArgumentNullException.ThrowIfNull(viewModel);
			BindingContext = viewModel;
		}
	}

	class NullGuardBeforeTheContextHomePage : NullGuardBeforeTheContextBasePage<PersonViewModel>
	{
		public NullGuardBeforeTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class MarkupCallAfterTheContextBasePage<T>(T viewModel) : MarkupCallAfterTheContextBasePage(viewModel)
		where T : class;

	abstract class MarkupCallAfterTheContextBasePage : ContentPage
	{
		protected MarkupCallAfterTheContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			this.DynamicResource(BackgroundColorProperty, "PageBackground");
		}
	}

	class MarkupCallAfterTheContextHomePage : MarkupCallAfterTheContextBasePage<PersonViewModel>
	{
		public MarkupCallAfterTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class MiddlePageKeepsTheViewModelBasePage<T>(T viewModel) : MiddlePageKeepsTheViewModelBasePage(viewModel)
		where T : class
	{
		protected T ViewModel { get; } = viewModel;
	}

	abstract class MiddlePageKeepsTheViewModelBasePage : ContentPage
	{
		protected MiddlePageKeepsTheViewModelBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageKeepsTheViewModelHomePage : MiddlePageKeepsTheViewModelBasePage<PersonViewModel>
	{
		public MiddlePageKeepsTheViewModelHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class PageCreatesTheViewModelBasePage<T>(T viewModel) : PageCreatesTheViewModelBasePage(viewModel)
		where T : class;

	abstract class PageCreatesTheViewModelBasePage : ContentPage
	{
		protected PageCreatesTheViewModelBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class PageCreatesTheViewModelHomePage : PageCreatesTheViewModelBasePage<PersonViewModel>
	{
		public PageCreatesTheViewModelHomePage() : base(new PersonViewModel())
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class PageTitleWithWrongGetterBasePage<T>(T viewModel) : PageTitleWithWrongGetterBasePage(viewModel)
		where T : class;

	abstract class PageTitleWithWrongGetterBasePage : ContentPage
	{
		protected PageTitleWithWrongGetterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class PageTitleWithWrongGetterHomePage : PageTitleWithWrongGetterBasePage<PersonViewModel>
	{
		public PageTitleWithWrongGetterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			this.Bind(TitleProperty, static (CompanyViewModel vm) => vm.Name);
		}
	}

	abstract class SharedProjectBasePageWithWrongGetterBasePage<T>(T viewModel) : SharedProjectBasePageWithWrongGetterBasePage(viewModel)
		where T : class;

	abstract class SharedProjectBasePageWithWrongGetterBasePage : ContentPage
	{
		protected SharedProjectBasePageWithWrongGetterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class SharedProjectBasePageWithWrongGetterHomePage : SharedProjectBasePageWithWrongGetterBasePage<PersonViewModel>
	{
		public SharedProjectBasePageWithWrongGetterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}
#pragma warning restore MCTM001

	abstract class GenericPageSetsTheContextAndTheRootPageSubscribesBasePage : ContentPage
	{
		protected GenericPageSetsTheContextAndTheRootPageSubscribesBasePage()
		{
			BindingContextChanged += HandleBindingContextChanged;
		}

		void HandleBindingContextChanged(object? sender, EventArgs e) => ViewModelLocator.Attach(this);
	}

	abstract class GenericPageSetsTheContextAndTheRootPageSubscribesBasePage<T> : GenericPageSetsTheContextAndTheRootPageSubscribesBasePage
		where T : class
	{
		protected GenericPageSetsTheContextAndTheRootPageSubscribesBasePage(T viewModel)
		{
			base.BindingContext = viewModel;
		}
	}

	class GenericPageSetsTheContextAndTheRootPageSubscribesHomePage : GenericPageSetsTheContextAndTheRootPageSubscribesBasePage<PersonViewModel>
	{
		public GenericPageSetsTheContextAndTheRootPageSubscribesHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class ViewModelAsTheLastArgumentWithMatchingGetterBasePage<T>(T viewModel) : ViewModelAsTheLastArgumentWithMatchingGetterBasePage(viewModel)
		where T : class;

	abstract class ViewModelAsTheLastArgumentWithMatchingGetterBasePage : ContentPage
	{
		protected ViewModelAsTheLastArgumentWithMatchingGetterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	abstract class ViewModelAsTheLastArgumentWithMatchingGetterGalleryPage<T> : ViewModelAsTheLastArgumentWithMatchingGetterBasePage<T>
		where T : class
	{
		protected ViewModelAsTheLastArgumentWithMatchingGetterGalleryPage(string title, object? analytics, T viewModel) : base(viewModel)
		{
			Title = title;
			Padding = 0;
		}
	}

	class ViewModelAsTheLastArgumentWithMatchingGetterHomePage : ViewModelAsTheLastArgumentWithMatchingGetterGalleryPage<PersonViewModel>
	{
		public ViewModelAsTheLastArgumentWithMatchingGetterHomePage(PersonViewModel viewModel) : base("Home", null, viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OptionalViewModelNotPassedBasePage : ContentPage
	{
		protected OptionalViewModelNotPassedBasePage(object? viewModel = null, bool isModal = false)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, !isModal);
		}
	}

	class OptionalViewModelNotPassedHomePage : OptionalViewModelNotPassedBasePage
	{
		public OptionalViewModelNotPassedHomePage() : base(isModal: true)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PageWithoutABaseCallBasePage : ContentPage
	{
		protected PageWithoutABaseCallBasePage(object? viewModel = null, bool isModal = false)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, !isModal);
		}
	}

	class PageWithoutABaseCallHomePage : PageWithoutABaseCallBasePage
	{
		public PageWithoutABaseCallHomePage()
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class GenericListPageBuildsTheContentBasePage<T>(T viewModel) : GenericListPageBuildsTheContentBasePage(viewModel)
		where T : class;

	abstract class GenericListPageBuildsTheContentBasePage : ContentPage
	{
		protected GenericListPageBuildsTheContentBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	abstract class GenericListPageBuildsTheContentListPage<T> : GenericListPageBuildsTheContentBasePage<T>
		where T : StaffViewModel
	{
		protected GenericListPageBuildsTheContentListPage(string title, T viewModel) : base(viewModel)
		{
			Title = title;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (StaffViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	class GenericListPageBuildsTheContentHomePage(EmployeeViewModel viewModel) : GenericListPageBuildsTheContentListPage<EmployeeViewModel>("Home", viewModel);

	abstract class GenericListPageOfAnyViewModelBasePage<T>(T viewModel) : GenericListPageOfAnyViewModelBasePage(viewModel)
		where T : class;

	abstract class GenericListPageOfAnyViewModelBasePage : ContentPage
	{
		protected GenericListPageOfAnyViewModelBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class GenericListPageOfAnyViewModelListPage<T> : GenericListPageOfAnyViewModelBasePage<T>
		where T : class
	{
		public GenericListPageOfAnyViewModelListPage(T viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OtherPartOfAPartialBasePageBasePage<T>(T viewModel) : OtherPartOfAPartialBasePageBasePage(viewModel)
		where T : class;

	abstract partial class OtherPartOfAPartialBasePageBasePage : ContentPage
	{
		protected OtherPartOfAPartialBasePageBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	abstract partial class OtherPartOfAPartialBasePageBasePage
	{
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	class OtherPartOfAPartialBasePageHomePage : OtherPartOfAPartialBasePageBasePage<PersonViewModel>
	{
		public OtherPartOfAPartialBasePageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PageOverrideReplacesTheContextBasePage<T>(T viewModel) : PageOverrideReplacesTheContextBasePage(viewModel)
		where T : class;

	abstract class PageOverrideReplacesTheContextBasePage : ContentPage
	{
		protected PageOverrideReplacesTheContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class PageOverrideReplacesTheContextHomePage : PageOverrideReplacesTheContextBasePage<PersonViewModel>
	{
		public PageOverrideReplacesTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	abstract class GenericPageOverrideReplacesTheContextBasePage<T>(T viewModel) : GenericPageOverrideReplacesTheContextBasePage(viewModel)
		where T : class
	{
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	abstract class GenericPageOverrideReplacesTheContextBasePage : ContentPage
	{
		protected GenericPageOverrideReplacesTheContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class GenericPageOverrideReplacesTheContextHomePage : GenericPageOverrideReplacesTheContextBasePage<PersonViewModel>
	{
		public GenericPageOverrideReplacesTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PackagePageOverrideReplacesTheContextBasePage<T> : PackagePageOverrideReplacesTheContextLocatorPage
		where T : class
	{
		protected PackagePageOverrideReplacesTheContextBasePage(T viewModel) : base(static () => new CompanyViewModel())
		{
			base.BindingContext = viewModel;
		}
	}

	abstract class PackagePageOverrideReplacesTheContextLocatorPage(Func<object> createViewModel) : ContentPage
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

	class PackagePageOverrideReplacesTheContextHomePage : PackagePageOverrideReplacesTheContextBasePage<PersonViewModel>
	{
		public PackagePageOverrideReplacesTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageBindsTheTitleBasePage<T>(T viewModel) : BasePageBindsTheTitleBasePage(viewModel)
		where T : class;

	abstract class BasePageBindsTheTitleBasePage : ContentPage
	{
		protected BasePageBindsTheTitleBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			this.Bind(TitleProperty, static (ViewModelBase vm) => vm.Name);
		}
	}

	class BasePageBindsTheTitleHomePage : BasePageBindsTheTitleBasePage<DerivedViewModel>
	{
		public BasePageBindsTheTitleHomePage(DerivedViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (DerivedViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class DerivedViewModelThroughTheBasePagePropertyBasePage<T> : DerivedViewModelThroughTheBasePagePropertyBasePage
		where T : class
	{
		protected DerivedViewModelThroughTheBasePagePropertyBasePage(T viewModel)
		{
			ViewModel = viewModel;
			base.BindingContext = ViewModel;
		}

		protected T ViewModel { get; }
	}

	abstract class DerivedViewModelThroughTheBasePagePropertyBasePage : ContentPage;

	class DerivedViewModelThroughTheBasePagePropertyHomePage : DerivedViewModelThroughTheBasePagePropertyBasePage<StaffViewModel>
	{
		public DerivedViewModelThroughTheBasePagePropertyHomePage(EmployeeViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (EmployeeViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class SharedProjectBasePageBasePage<T>(T viewModel) : SharedProjectBasePageBasePage(viewModel)
		where T : class;

	abstract class SharedProjectBasePageBasePage : ContentPage
	{
		protected SharedProjectBasePageBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class SharedProjectBasePageHomePage : SharedProjectBasePageBasePage<PersonViewModel>
	{
		public SharedProjectBasePageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}
}