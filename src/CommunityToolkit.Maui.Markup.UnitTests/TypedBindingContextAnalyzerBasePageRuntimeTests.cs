using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using Page = Microsoft.Maui.Controls.Page;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>The cases whose BindingContext a base page sets.</summary>
partial class TypedBindingContextAnalyzerRuntimeTests
{
	static IEnumerable<TestCaseData> BasePagePositiveCases()
	{
		yield return Case("BasePageSetsSafeAreaAndDefaultTitle", static () => _ = new BasePageSetsSafeAreaAndDefaultTitleHomePage(new PersonViewModel()));
		yield return Case("TwoLevelsAndSetupCallInThePage", static () => _ = new TwoLevelsAndSetupCallInThePageHomePage(new PersonViewModel()));
		yield return Case("SetupCallInTheBasePage", static () => _ = new SetupCallInTheBasePageHomePage(new PersonViewModel()));
		yield return Case("TwoLevelsWithPrimaryConstructors", static () => _ = new TwoLevelsWithPrimaryConstructorsHomePage(new PersonViewModel()));
		yield return Case("BasePageSetsSafeAreaEdgesAndDefaultTitle", static () => _ = new BasePageSetsSafeAreaEdgesAndDefaultTitleHomePage(new PersonViewModel()));
		yield return Case("OrdinaryConstructors", static () => _ = new OrdinaryConstructorsHomePage(new PersonViewModel()));
		yield return Case("ThreeLevels", static () => _ = new ThreeLevelsHomePage(new PersonViewModel()));
		yield return Case("NamedArguments", static () => _ = new NamedArgumentsHomePage(new PersonViewModel()));
		yield return Case("ThisConstructorOverload", static () => _ = new ThisConstructorOverloadHomePage(new PersonViewModel()));
		yield return Case("OptionalArgumentsLeftOut", static () => _ = new OptionalArgumentsLeftOutHomePage(new PersonViewModel()));
		yield return Case("MiddlePageKeepsAService", static () => _ = new MiddlePageKeepsAServiceHomePage(new PersonViewModel()));
		yield return Case("OneLevelWithATitleCheck", static () => _ = new OneLevelWithATitleCheckHomePage(new PersonViewModel()));
		yield return Case("TwoLevelsInOneFile", static () => _ = new TwoLevelsInOneFileHomePage(new PersonViewModel()));
		yield return Case("ExpressionBodiedConstructors", static () => _ = new ExpressionBodiedConstructorsHomePage(new PersonViewModel()));
		yield return Case("OverloadsWithTheSameParameterCount", static () => _ = new OverloadsWithTheSameParameterCountHomePage(new PersonViewModel()));
		yield return Case("HarmlessOwnProperty", static () => _ = new HarmlessOwnPropertyHomePage(new PersonViewModel()));
	}

	static IEnumerable<TestCaseData> BasePageReplacedContextCases()
	{
		yield return ReplacedContextCase("BasePageSetsItsOwnAttachedProperty", static () => new BasePageSetsItsOwnAttachedPropertyHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageSetsTheContextProperty", static () => new MiddlePageSetsTheContextPropertyHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PackageLocatorPropertyInTheBasePage", static () => new PackageLocatorPropertyInTheBasePageHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageSetsSomethingElse", static () => new BasePageSetsSomethingElseHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageSetsWhatAppCodeReturns", static () => new BasePageSetsWhatAppCodeReturnsHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageSetsItInACondition", static () => new BasePageSetsItInAConditionHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageReplacesItInACondition", static () => new BasePageReplacesItInAConditionHomePage(new ManagerViewModel()).Label);
		yield return ReplacedContextCase("BasePageCallsItsOwnMethodAfter", static () => new BasePageCallsItsOwnMethodAfterHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageCallsALocatorAfter", static () => new BasePageCallsALocatorAfterHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageCallsAnExtensionAfter", static () => new BasePageCallsAnExtensionAfterHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageCallsAnAttachedSetterAfter", static () => new BasePageCallsAnAttachedSetterAfterHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageCallsALocator", static () => new MiddlePageCallsALocatorHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageReplacesIt", static () => new MiddlePageReplacesItHomePage(new PersonViewModel(), new CompanyViewModel()).Label);
		yield return ReplacedContextCase("PageReplacesIt", static () => new PageReplacesItHomePage(new PersonViewModel(), new CompanyViewModel()).Label);
		yield return ReplacedContextCase("PageOverridesAHook", static () => new PageOverridesAHookHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("NewPropertyHidesTheContext", static () =>
		{
			var page = new NewPropertyHidesTheContextHomePage(new PersonViewModel());
			((ContentPage)page).BindingContext = new CompanyViewModel();
			return page.Label;
		});
		yield return ReplacedContextCase("NewPropertyChangesTheValue", static () => new NewPropertyChangesTheValueHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageFromAPackage", static () => new BasePageFromAPackageHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageFromAPackage", static () => new MiddlePageFromAPackageHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OtherOverloadIsCalled", static () => new OtherOverloadIsCalledHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OptionalContextWins", static () => new OptionalContextWinsHomePage(new PersonViewModel(), new CompanyViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageSwapsTheArguments", static () => new MiddlePageSwapsTheArgumentsHomePage(new PersonViewModel(), new CompanyViewModel()).Label);
		yield return ReplacedContextCase("NamedArgumentsSwapped", static () => new NamedArgumentsSwappedHomePage(new PersonViewModel(), new CompanyViewModel()).Label);
		yield return ReplacedContextCase("MiddlePagePassesAnotherObject", static () => new MiddlePagePassesAnotherObjectHomePage(new ManagerViewModel()).Label);
		yield return ReplacedContextCase("BasePageReassignsTheParameterOfTwoLevels", static () => new BasePageReassignsTheParameterOfTwoLevelsHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BaseParameterConverts", static () => new BaseParameterConvertsHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageReplacesItInAnOverride", static () => new MiddlePageReplacesItInAnOverrideHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageHandlesContextChanged", static () => new BasePageHandlesContextChangedHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageHandlerCallsALocator", static () => new BasePageHandlerCallsALocatorHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageLambdaHandlerCallsALocator", static () => new BasePageLambdaHandlerCallsALocatorHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("TitleCheckAlsoAttaches", static () => new TitleCheckAlsoAttachesHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MiddlePageBindsTheContext", static () => new MiddlePageBindsTheContextHomePage(new ManagerViewModel()).Label);
		yield return ReplacedContextCase("ThisOverloadPassesAnotherObject", static () => new ThisOverloadPassesAnotherObjectHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("ChildHasItsOwnContext", static () => new ChildHasItsOwnContextHomePage(new ManagerViewModel()).Label);
		yield return ReplacedContextCase("PageCallsALocator", static () => new PageCallsALocatorHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageSetsItFromAProperty", static () => new BasePageSetsItFromAPropertyHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("GetTypeIsAMethodOfTheApp", static () => new GetTypeIsAMethodOfTheAppHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("TwoLevelsOverrideCallsALocator", static () => new TwoLevelsOverrideCallsALocatorHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("TwoLevelsOwnPropertyAttaches", static () => new TwoLevelsOwnPropertyAttachesHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OwnPropertyCallsAnExtension", static () => new OwnPropertyCallsAnExtensionHomePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("TitleComesFromAnAppMethod", static () => new TitleComesFromAnAppMethodHomePage(new PersonViewModel()).Label);
	}

	static IEnumerable<TestCaseData> BasePageMatchingContextCases()
	{
		yield return new TestCaseData((Func<Label>)(static () => new BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterHomePage(new PersonViewModel { Name = "Ada" }).Label)).SetName("MatchingContext_BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetter_LabelEndsWithThePersonContext");
		yield return new TestCaseData((Func<Label>)(static () => new TwoLevelsWithMatchingGetterHomePage(new PersonViewModel { Name = "Ada" }).Label)).SetName("MatchingContext_TwoLevelsWithMatchingGetter_LabelEndsWithThePersonContext");
		yield return new TestCaseData((Func<Label>)(static () => new BasePageSetsItAfterAttachingWithMatchingGetterHomePage(new PersonViewModel { Name = "Ada" }).Label)).SetName("MatchingContext_BasePageSetsItAfterAttachingWithMatchingGetter_LabelEndsWithThePersonContext");
	}

	[TestCaseSource(nameof(BasePageMatchingContextCases))]
	public void MatchingContext_LabelEndsWithThePersonContext(Func<Label> createLabel)
	{
		// Act
		var label = createLabel();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.BindingContext, Is.TypeOf<PersonViewModel>());
			Assert.That(label.Text, Is.EqualTo("Ada"));
		});
	}

	class ManagerViewModel : KeptAliveViewModel
	{
		public CompanyViewModel Company { get; } = new();
	}

#pragma warning disable MCTM001
#pragma warning disable CS0618 // Obsolete in .NET MAUI 11, but apps still call it in page constructors.
	abstract class BasePageSetsSafeAreaAndDefaultTitleBasePage<TViewModel>(TViewModel viewModel, bool shouldUseSafeArea = true) : BasePageSetsSafeAreaAndDefaultTitleBasePage(viewModel, shouldUseSafeArea)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsSafeAreaAndDefaultTitleBasePage : ContentPage
	{
		protected BasePageSetsSafeAreaAndDefaultTitleBasePage(object? viewModel = null, bool shouldUseSafeArea = true)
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

	class BasePageSetsSafeAreaAndDefaultTitleHomePage : BasePageSetsSafeAreaAndDefaultTitleBasePage<PersonViewModel>
	{
		public BasePageSetsSafeAreaAndDefaultTitleHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class TwoLevelsAndSetupCallInThePageBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsAndSetupCallInThePageBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsAndSetupCallInThePageBasePage : ContentPage
	{
		protected TwoLevelsAndSetupCallInThePageBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class TwoLevelsAndSetupCallInThePageHomePage : TwoLevelsAndSetupCallInThePageBasePage<PersonViewModel>
	{
		public TwoLevelsAndSetupCallInThePageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Shell.SetNavBarIsVisible(this, false);
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class SetupCallInTheBasePageBasePage<TViewModel>(TViewModel viewModel) : SetupCallInTheBasePageBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class SetupCallInTheBasePageBasePage : ContentPage
	{
		protected SetupCallInTheBasePageBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, false);
			SetDynamicResource(BackgroundColorProperty, "PageBackground");
		}
	}

	class SetupCallInTheBasePageHomePage : SetupCallInTheBasePageBasePage<PersonViewModel>
	{
		public SetupCallInTheBasePageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class TwoLevelsWithPrimaryConstructorsBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsWithPrimaryConstructorsBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsWithPrimaryConstructorsBasePage : ContentPage
	{
		protected TwoLevelsWithPrimaryConstructorsBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Padding = 12;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class TwoLevelsWithPrimaryConstructorsHomePage : TwoLevelsWithPrimaryConstructorsBasePage<PersonViewModel>
	{
		public TwoLevelsWithPrimaryConstructorsHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class BasePageSetsSafeAreaEdgesAndDefaultTitleBasePage<TViewModel>(TViewModel viewModel, SafeAreaEdges? safeAreaEdges = null) : BasePageSetsSafeAreaEdgesAndDefaultTitleBasePage(viewModel, safeAreaEdges)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsSafeAreaEdgesAndDefaultTitleBasePage : ContentPage
	{
		protected BasePageSetsSafeAreaEdgesAndDefaultTitleBasePage(object? viewModel = null, SafeAreaEdges? safeAreaEdges = null)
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

	class BasePageSetsSafeAreaEdgesAndDefaultTitleHomePage : BasePageSetsSafeAreaEdgesAndDefaultTitleBasePage<PersonViewModel>
	{
		public BasePageSetsSafeAreaEdgesAndDefaultTitleHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class OrdinaryConstructorsBasePage<T> : OrdinaryConstructorsBasePage
		where T : class
	{
		protected OrdinaryConstructorsBasePage(T viewModel, string title) : base(viewModel)
		{
			Title = title;
		}
	}

	abstract class OrdinaryConstructorsBasePage : ContentPage
	{
		protected OrdinaryConstructorsBasePage(object? viewModel = null)
		{
			base.BindingContext = viewModel;
		}
	}

	class OrdinaryConstructorsHomePage : OrdinaryConstructorsBasePage<PersonViewModel>
	{
		public OrdinaryConstructorsHomePage(PersonViewModel viewModel) : base(viewModel, "Home")
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class ThreeLevelsBasePage<TViewModel>(TViewModel viewModel) : ThreeLevelsBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class ThreeLevelsBasePage : ContentPage
	{
		protected ThreeLevelsBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	abstract class ThreeLevelsListPage<T>(T viewModel) : ThreeLevelsBasePage<T>(viewModel)
		where T : class;

	class ThreeLevelsHomePage : ThreeLevelsListPage<PersonViewModel>
	{
		public ThreeLevelsHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class NamedArgumentsBasePage<T>(T viewModel, string title) : NamedArgumentsBasePage(title: title, viewModel: viewModel)
		where T : class;

	abstract class NamedArgumentsBasePage : ContentPage
	{
		protected NamedArgumentsBasePage(object viewModel, string title)
		{
			BindingContext = viewModel;
			Title = title;
		}
	}

	class NamedArgumentsHomePage : NamedArgumentsBasePage<PersonViewModel>
	{
		public NamedArgumentsHomePage(PersonViewModel viewModel) : base(title: "Home", viewModel: viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class ThisConstructorOverloadBasePage<TViewModel>(TViewModel viewModel) : ThisConstructorOverloadBasePage(viewModel, "Home")
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class ThisConstructorOverloadBasePage : ContentPage
	{
		protected ThisConstructorOverloadBasePage(object? viewModel)
		{
			BindingContext = viewModel;
		}

		protected ThisConstructorOverloadBasePage(object? viewModel, string title) : this(viewModel)
		{
			Title = title;
		}
	}

	class ThisConstructorOverloadHomePage : ThisConstructorOverloadBasePage<PersonViewModel>
	{
		public ThisConstructorOverloadHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class OptionalArgumentsLeftOutBasePage<T>(T viewModel, string title = "Home", bool isModal = false) : OptionalArgumentsLeftOutBasePage(viewModel, title)
		where T : class
	{
		public bool IsModal { get; } = isModal;
	}

	abstract class OptionalArgumentsLeftOutBasePage : ContentPage
	{
		protected OptionalArgumentsLeftOutBasePage(object? viewModel = null, string title = "", double padding = 12)
		{
			BindingContext = viewModel;
			Title = title;
			Padding = padding;
		}
	}

	class OptionalArgumentsLeftOutHomePage : OptionalArgumentsLeftOutBasePage<PersonViewModel>
	{
		public OptionalArgumentsLeftOutHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	interface IMiddlePageAnalytics;

	abstract class MiddlePageKeepsAServiceBasePage<T> : MiddlePageKeepsAServiceBasePage
		where T : class
	{
		protected MiddlePageKeepsAServiceBasePage(in T viewModel, IMiddlePageAnalytics? analytics) : base(viewModel)
		{
			Analytics = analytics;
		}

		protected IMiddlePageAnalytics? Analytics { get; }

		protected new T BindingContext => (T)base.BindingContext;
	}

	abstract class MiddlePageKeepsAServiceBasePage : ContentPage
	{
		protected MiddlePageKeepsAServiceBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageKeepsAServiceHomePage : MiddlePageKeepsAServiceBasePage<PersonViewModel>
	{
		public MiddlePageKeepsAServiceHomePage(PersonViewModel viewModel) : base(viewModel, null)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class OneLevelWithATitleCheckBasePage : ContentPage
	{
		protected OneLevelWithATitleCheckBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class OneLevelWithATitleCheckHomePage : OneLevelWithATitleCheckBasePage
	{
		public OneLevelWithATitleCheckHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class TwoLevelsInOneFileBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsInOneFileBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsInOneFileBasePage : ContentPage
	{
		protected TwoLevelsInOneFileBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class TwoLevelsInOneFileHomePage : TwoLevelsInOneFileBasePage<PersonViewModel>
	{
		public TwoLevelsInOneFileHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class ExpressionBodiedConstructorsBasePage<T> : ExpressionBodiedConstructorsBasePage
		where T : class
	{
		protected ExpressionBodiedConstructorsBasePage(T viewModel, string title) : base(viewModel) => Title = title;
	}

	abstract class ExpressionBodiedConstructorsBasePage : ContentPage
	{
		protected ExpressionBodiedConstructorsBasePage(object? viewModel) => BindingContext = viewModel;
	}

	class ExpressionBodiedConstructorsHomePage : ExpressionBodiedConstructorsBasePage<PersonViewModel>
	{
		public ExpressionBodiedConstructorsHomePage(PersonViewModel viewModel) : base(viewModel, "Home")
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class OverloadsWithTheSameParameterCountBasePage<TViewModel>(TViewModel viewModel) : OverloadsWithTheSameParameterCountBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class OverloadsWithTheSameParameterCountBasePage : ContentPage
	{
		protected OverloadsWithTheSameParameterCountBasePage(object? viewModel)
		{
			BindingContext = viewModel;
		}

		protected OverloadsWithTheSameParameterCountBasePage(string title)
		{
			Title = title;
		}
	}

	class OverloadsWithTheSameParameterCountHomePage : OverloadsWithTheSameParameterCountBasePage<PersonViewModel>
	{
		public OverloadsWithTheSameParameterCountHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class HarmlessOwnPropertyBasePage<TViewModel>(TViewModel viewModel) : HarmlessOwnPropertyBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class HarmlessOwnPropertyBasePage : ContentPage
	{
		protected HarmlessOwnPropertyBasePage(object? viewModel = null)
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

	class HarmlessOwnPropertyHomePage : HarmlessOwnPropertyBasePage<PersonViewModel>
	{
		public HarmlessOwnPropertyHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}
#pragma warning restore CS0618, MCTM001

#pragma warning disable CS0618 // Obsolete in .NET MAUI 11, but apps still call it in page constructors.
	abstract class BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterBasePage<TViewModel>(TViewModel viewModel, bool shouldUseSafeArea = true) : BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterBasePage(viewModel, shouldUseSafeArea)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterBasePage : ContentPage
	{
		protected BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterBasePage(object? viewModel = null, bool shouldUseSafeArea = true)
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

	class BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterHomePage : BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterBasePage<PersonViewModel>
	{
		public BasePageSetsSafeAreaAndDefaultTitleWithMatchingGetterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}
#pragma warning restore CS0618

	abstract class BasePageSetsItsOwnAttachedPropertyBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsItsOwnAttachedPropertyBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsItsOwnAttachedPropertyBasePage : ContentPage
	{
		protected BasePageSetsItsOwnAttachedPropertyBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, false);
			SetValue(ViewModelLocator.AutoWireProperty, true);
		}
	}

	class BasePageSetsItsOwnAttachedPropertyHomePage : BasePageSetsItsOwnAttachedPropertyBasePage<PersonViewModel>
	{
		public BasePageSetsItsOwnAttachedPropertyHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageSetsTheContextPropertyBasePage<T> : MiddlePageSetsTheContextPropertyBasePage
		where T : class
	{
		protected MiddlePageSetsTheContextPropertyBasePage(T viewModel) : base(viewModel)
		{
			Shell.SetNavBarIsVisible(this, false);
			SetValue(BindingContextProperty, new CompanyViewModel());
		}
	}

	abstract class MiddlePageSetsTheContextPropertyBasePage : ContentPage
	{
		protected MiddlePageSetsTheContextPropertyBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageSetsTheContextPropertyHomePage : MiddlePageSetsTheContextPropertyBasePage<PersonViewModel>
	{
		public MiddlePageSetsTheContextPropertyHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PackageLocatorPropertyInTheBasePageBasePage<TViewModel>(TViewModel viewModel) : PackageLocatorPropertyInTheBasePageBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class PackageLocatorPropertyInTheBasePageBasePage : ContentPage
	{
		protected PackageLocatorPropertyInTheBasePageBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, false);
			SetValue(ViewModelLocator.ViewModelProperty, new CompanyViewModel());
		}
	}

	class PackageLocatorPropertyInTheBasePageHomePage : PackageLocatorPropertyInTheBasePageBasePage<PersonViewModel>
	{
		public PackageLocatorPropertyInTheBasePageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageSetsSomethingElseBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsSomethingElseBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsSomethingElseBasePage : ContentPage
	{
		protected BasePageSetsSomethingElseBasePage(object? viewModel = null)
		{
			BindingContext = new CompanyViewModel();
		}
	}

	class BasePageSetsSomethingElseHomePage : BasePageSetsSomethingElseBasePage<PersonViewModel>
	{
		public BasePageSetsSomethingElseHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageSetsWhatAppCodeReturnsBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsWhatAppCodeReturnsBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsWhatAppCodeReturnsBasePage : ContentPage
	{
		protected BasePageSetsWhatAppCodeReturnsBasePage(object? viewModel = null)
		{
			BindingContext = ViewModelLocator.Resolve(viewModel);
		}
	}

	class BasePageSetsWhatAppCodeReturnsHomePage : BasePageSetsWhatAppCodeReturnsBasePage<PersonViewModel>
	{
		public BasePageSetsWhatAppCodeReturnsHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageSetsItInAConditionBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsItInAConditionBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsItInAConditionBasePage : ContentPage
	{
		protected BasePageSetsItInAConditionBasePage(object? viewModel = null)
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

	class BasePageSetsItInAConditionHomePage : BasePageSetsItInAConditionBasePage<PersonViewModel>
	{
		public BasePageSetsItInAConditionHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageReplacesItInAConditionBasePage<TViewModel>(TViewModel viewModel) : BasePageReplacesItInAConditionBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageReplacesItInAConditionBasePage : ContentPage
	{
		protected BasePageReplacesItInAConditionBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (viewModel is ManagerViewModel manager)
			{
				BindingContext = manager.Company;
			}
		}
	}

	class BasePageReplacesItInAConditionHomePage : BasePageReplacesItInAConditionBasePage<ManagerViewModel>
	{
		public BasePageReplacesItInAConditionHomePage(ManagerViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageCallsItsOwnMethodAfterBasePage<TViewModel>(TViewModel viewModel) : BasePageCallsItsOwnMethodAfterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageCallsItsOwnMethodAfterBasePage : ContentPage
	{
		protected BasePageCallsItsOwnMethodAfterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Configure();
		}

		void Configure() => ViewModelLocator.Attach(this);
	}

	class BasePageCallsItsOwnMethodAfterHomePage : BasePageCallsItsOwnMethodAfterBasePage<PersonViewModel>
	{
		public BasePageCallsItsOwnMethodAfterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageCallsALocatorAfterBasePage<TViewModel>(TViewModel viewModel) : BasePageCallsALocatorAfterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageCallsALocatorAfterBasePage : ContentPage
	{
		protected BasePageCallsALocatorAfterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			ViewModelLocator.Attach(this);
		}
	}

	class BasePageCallsALocatorAfterHomePage : BasePageCallsALocatorAfterBasePage<PersonViewModel>
	{
		public BasePageCallsALocatorAfterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageCallsAnExtensionAfterBasePage<TViewModel>(TViewModel viewModel) : BasePageCallsAnExtensionAfterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageCallsAnExtensionAfterBasePage : ContentPage
	{
		protected BasePageCallsAnExtensionAfterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			this.UseViewModel();
		}
	}

	class BasePageCallsAnExtensionAfterHomePage : BasePageCallsAnExtensionAfterBasePage<PersonViewModel>
	{
		public BasePageCallsAnExtensionAfterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageCallsAnAttachedSetterAfterBasePage<TViewModel>(TViewModel viewModel) : BasePageCallsAnAttachedSetterAfterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageCallsAnAttachedSetterAfterBasePage : ContentPage
	{
		protected BasePageCallsAnAttachedSetterAfterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			ViewModelLocator.SetAutoWire(this, true);
		}
	}

	class BasePageCallsAnAttachedSetterAfterHomePage : BasePageCallsAnAttachedSetterAfterBasePage<PersonViewModel>
	{
		public BasePageCallsAnAttachedSetterAfterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageCallsALocatorBasePage<T> : MiddlePageCallsALocatorBasePage
		where T : class
	{
		protected MiddlePageCallsALocatorBasePage(T viewModel) : base(viewModel)
		{
			ViewModelLocator.Attach(this);
		}
	}

	abstract class MiddlePageCallsALocatorBasePage : ContentPage
	{
		protected MiddlePageCallsALocatorBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageCallsALocatorHomePage : MiddlePageCallsALocatorBasePage<PersonViewModel>
	{
		public MiddlePageCallsALocatorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageReplacesItBasePage<T> : MiddlePageReplacesItBasePage
		where T : class
	{
		protected MiddlePageReplacesItBasePage(T viewModel, CompanyViewModel company) : base(viewModel)
		{
			BindingContext = company;
		}
	}

	abstract class MiddlePageReplacesItBasePage : ContentPage
	{
		protected MiddlePageReplacesItBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageReplacesItHomePage : MiddlePageReplacesItBasePage<PersonViewModel>
	{
		public MiddlePageReplacesItHomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PageReplacesItBasePage<TViewModel>(TViewModel viewModel) : PageReplacesItBasePage(viewModel)
		where TViewModel : class;

	abstract class PageReplacesItBasePage : ContentPage
	{
		protected PageReplacesItBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class PageReplacesItHomePage : PageReplacesItBasePage<PersonViewModel>
	{
		public PageReplacesItHomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel)
		{
			BindingContext = company;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PageOverridesAHookBasePage<TViewModel>(TViewModel viewModel) : PageOverridesAHookBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class PageOverridesAHookBasePage : ContentPage
	{
		protected PageOverridesAHookBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			OnCreated();
		}

		protected virtual void OnCreated()
		{
		}
	}

	class PageOverridesAHookHomePage : PageOverridesAHookBasePage<PersonViewModel>
	{
		public PageOverridesAHookHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnCreated() => ViewModelLocator.Attach(this);
	}

	abstract class NewPropertyHidesTheContextBasePage<TViewModel>(TViewModel viewModel) : NewPropertyHidesTheContextBasePage(viewModel)
		where TViewModel : class;

	abstract class NewPropertyHidesTheContextBasePage : ContentPage
	{
		protected NewPropertyHidesTheContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}

		protected new object? BindingContext { get; set; }
	}

	class NewPropertyHidesTheContextHomePage : NewPropertyHidesTheContextBasePage<PersonViewModel>
	{
		public NewPropertyHidesTheContextHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class NewPropertyChangesTheValueBasePage<TViewModel>(TViewModel viewModel) : NewPropertyChangesTheValueBasePage(viewModel)
		where TViewModel : class;

	abstract class NewPropertyChangesTheValueBasePage : ContentPage
	{
		protected NewPropertyChangesTheValueBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}

		protected new object? BindingContext
		{
			get => base.BindingContext;
			set => base.BindingContext = ViewModelLocator.Resolve(value);
		}
	}

	class NewPropertyChangesTheValueHomePage : NewPropertyChangesTheValueBasePage<PersonViewModel>
	{
		public NewPropertyChangesTheValueHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageFromAPackageBasePage<T>(T viewModel) : BasePageFromAPackageBasePage(viewModel, static viewModel => new CompanyViewModel())
		where T : class;

	abstract class BasePageFromAPackageBasePage : ContentPage
	{
		protected BasePageFromAPackageBasePage(object? viewModel, Func<object?, object> map)
		{
			BindingContext = map(viewModel);
		}
	}

	class BasePageFromAPackageHomePage : BasePageFromAPackageBasePage<PersonViewModel>
	{
		public BasePageFromAPackageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageFromAPackageBasePage<T>(T viewModel) : MiddlePageFromAPackageMiddlePage(viewModel, new CompanyViewModel())
		where T : class;

	abstract class MiddlePageFromAPackageRootPage : ContentPage
	{
		protected MiddlePageFromAPackageRootPage(object? viewModel)
		{
			BindingContext = viewModel;
		}
	}

	abstract class MiddlePageFromAPackageMiddlePage : MiddlePageFromAPackageRootPage
	{
		protected MiddlePageFromAPackageMiddlePage(object? viewModel, object replacement) : base(viewModel)
		{
			BindingContext = replacement;
		}
	}

	class MiddlePageFromAPackageHomePage : MiddlePageFromAPackageBasePage<PersonViewModel>
	{
		public MiddlePageFromAPackageHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OtherOverloadIsCalledBasePage<T>(PersonViewModel viewModel) : OtherOverloadIsCalledBasePage(viewModel)
		where T : class;

	abstract class OtherOverloadIsCalledBasePage : ContentPage
	{
		protected OtherOverloadIsCalledBasePage(object? viewModel)
		{
			BindingContext = viewModel;
		}

		protected OtherOverloadIsCalledBasePage(PersonViewModel viewModel)
		{
			ViewModelLocator.Attach(this);
		}
	}

	class OtherOverloadIsCalledHomePage : OtherOverloadIsCalledBasePage<PersonViewModel>
	{
		public OtherOverloadIsCalledHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OptionalContextWinsBasePage<T>(T viewModel, object? company = null) : OptionalContextWinsBasePage(viewModel, company)
		where T : class;

	abstract class OptionalContextWinsBasePage : ContentPage
	{
		protected OptionalContextWinsBasePage(object? viewModel = null, object? company = null)
		{
			BindingContext = company ?? viewModel;
		}
	}

	class OptionalContextWinsHomePage : OptionalContextWinsBasePage<PersonViewModel>
	{
		public OptionalContextWinsHomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageSwapsTheArgumentsBasePage<T>(T viewModel, CompanyViewModel company) : MiddlePageSwapsTheArgumentsBasePage(company, viewModel)
		where T : class;

	abstract class MiddlePageSwapsTheArgumentsBasePage : ContentPage
	{
		protected MiddlePageSwapsTheArgumentsBasePage(object? viewModel, object? other)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageSwapsTheArgumentsHomePage : MiddlePageSwapsTheArgumentsBasePage<PersonViewModel>
	{
		public MiddlePageSwapsTheArgumentsHomePage(PersonViewModel viewModel, CompanyViewModel company) : base(viewModel, company)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class NamedArgumentsSwappedBasePage<T>(T viewModel, CompanyViewModel company) : NamedArgumentsSwappedBasePage(other: viewModel, viewModel: company)
		where T : class;

	abstract class NamedArgumentsSwappedBasePage : ContentPage
	{
		protected NamedArgumentsSwappedBasePage(object? viewModel, object? other)
		{
			BindingContext = viewModel;
		}
	}

	class NamedArgumentsSwappedHomePage : NamedArgumentsSwappedBasePage<PersonViewModel>
	{
		public NamedArgumentsSwappedHomePage(PersonViewModel viewModel, CompanyViewModel company) : base(company: company, viewModel: viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePagePassesAnotherObjectBasePage<T>(ManagerViewModel viewModel) : MiddlePagePassesAnotherObjectBasePage(viewModel.Company)
		where T : class;

	abstract class MiddlePagePassesAnotherObjectBasePage : ContentPage
	{
		protected MiddlePagePassesAnotherObjectBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePagePassesAnotherObjectHomePage : MiddlePagePassesAnotherObjectBasePage<ManagerViewModel>
	{
		public MiddlePagePassesAnotherObjectHomePage(ManagerViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageReassignsTheParameterOfTwoLevelsBasePage<TViewModel>(TViewModel viewModel) : BasePageReassignsTheParameterOfTwoLevelsBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageReassignsTheParameterOfTwoLevelsBasePage : ContentPage
	{
		protected BasePageReassignsTheParameterOfTwoLevelsBasePage(object? viewModel = null)
		{
			viewModel = ViewModelLocator.Resolve(viewModel);
			BindingContext = viewModel;
		}
	}

	class BasePageReassignsTheParameterOfTwoLevelsHomePage : BasePageReassignsTheParameterOfTwoLevelsBasePage<PersonViewModel>
	{
		public BasePageReassignsTheParameterOfTwoLevelsHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	class BaseParameterConvertsWrapper : CompanyViewModel
	{
		public static implicit operator BaseParameterConvertsWrapper(PersonViewModel person) => new();
	}

	abstract class BaseParameterConvertsBasePage<T>(BaseParameterConvertsWrapper viewModel) : BaseParameterConvertsBasePage(viewModel)
		where T : class;

	abstract class BaseParameterConvertsBasePage : ContentPage
	{
		protected BaseParameterConvertsBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class BaseParameterConvertsHomePage : BaseParameterConvertsBasePage<PersonViewModel>
	{
		public BaseParameterConvertsHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageReplacesItInAnOverrideBasePage<T>(T viewModel) : MiddlePageReplacesItInAnOverrideBasePage(viewModel)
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

	abstract class MiddlePageReplacesItInAnOverrideBasePage : ContentPage
	{
		protected MiddlePageReplacesItInAnOverrideBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Padding = 12;
		}
	}

	class MiddlePageReplacesItInAnOverrideHomePage : MiddlePageReplacesItInAnOverrideBasePage<PersonViewModel>
	{
		public MiddlePageReplacesItInAnOverrideHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageHandlesContextChangedBasePage<TViewModel>(TViewModel viewModel) : BasePageHandlesContextChangedBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageHandlesContextChangedBasePage : ContentPage
	{
		protected BasePageHandlesContextChangedBasePage(object? viewModel = null)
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

	class BasePageHandlesContextChangedHomePage : BasePageHandlesContextChangedBasePage<PersonViewModel>
	{
		public BasePageHandlesContextChangedHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageHandlerCallsALocatorBasePage<TViewModel>(TViewModel viewModel) : BasePageHandlerCallsALocatorBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageHandlerCallsALocatorBasePage : ContentPage
	{
		protected BasePageHandlerCallsALocatorBasePage(object? viewModel = null)
		{
			BindingContextChanged += HandleBindingContextChanged;
			BindingContext = viewModel;
		}

		void HandleBindingContextChanged(object? sender, EventArgs e) => ViewModelLocator.Attach(this);
	}

	class BasePageHandlerCallsALocatorHomePage : BasePageHandlerCallsALocatorBasePage<PersonViewModel>
	{
		public BasePageHandlerCallsALocatorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageLambdaHandlerCallsALocatorBasePage<TViewModel>(TViewModel viewModel) : BasePageLambdaHandlerCallsALocatorBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageLambdaHandlerCallsALocatorBasePage : ContentPage
	{
		protected BasePageLambdaHandlerCallsALocatorBasePage(object? viewModel = null)
		{
			BindingContextChanged += (_, _) => ViewModelLocator.Attach(this);
			BindingContext = viewModel;
		}
	}

	class BasePageLambdaHandlerCallsALocatorHomePage : BasePageLambdaHandlerCallsALocatorBasePage<PersonViewModel>
	{
		public BasePageLambdaHandlerCallsALocatorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class TitleCheckAlsoAttachesBasePage<TViewModel>(TViewModel viewModel) : TitleCheckAlsoAttachesBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TitleCheckAlsoAttachesBasePage : ContentPage
	{
		protected TitleCheckAlsoAttachesBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = "Home";
				ViewModelLocator.Attach(this);
			}
		}
	}

	class TitleCheckAlsoAttachesHomePage : TitleCheckAlsoAttachesBasePage<PersonViewModel>
	{
		public TitleCheckAlsoAttachesHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class TwoLevelsWithMatchingGetterBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsWithMatchingGetterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsWithMatchingGetterBasePage : ContentPage
	{
		protected TwoLevelsWithMatchingGetterBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Padding = 12;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class TwoLevelsWithMatchingGetterHomePage : TwoLevelsWithMatchingGetterBasePage<PersonViewModel>
	{
		public TwoLevelsWithMatchingGetterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class MiddlePageBindsTheContextBasePage<T> : MiddlePageBindsTheContextBasePage
		where T : class
	{
		protected MiddlePageBindsTheContextBasePage(T viewModel) : base(viewModel)
		{
			this.SetBinding(BindingContextProperty, new Binding("Company", source: viewModel));
		}
	}

	abstract class MiddlePageBindsTheContextBasePage : ContentPage
	{
		protected MiddlePageBindsTheContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class MiddlePageBindsTheContextHomePage : MiddlePageBindsTheContextBasePage<ManagerViewModel>
	{
		public MiddlePageBindsTheContextHomePage(ManagerViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class ThisOverloadPassesAnotherObjectBasePage<T> : ThisOverloadPassesAnotherObjectBasePage
		where T : class
	{
		protected ThisOverloadPassesAnotherObjectBasePage(T viewModel) : this(viewModel, new CompanyViewModel())
		{
		}

		protected ThisOverloadPassesAnotherObjectBasePage(object? viewModel, CompanyViewModel company) : base(company)
		{
		}
	}

	abstract class ThisOverloadPassesAnotherObjectBasePage : ContentPage
	{
		protected ThisOverloadPassesAnotherObjectBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class ThisOverloadPassesAnotherObjectHomePage : ThisOverloadPassesAnotherObjectBasePage<PersonViewModel>
	{
		public ThisOverloadPassesAnotherObjectHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class ChildHasItsOwnContextBasePage<TViewModel>(TViewModel viewModel) : ChildHasItsOwnContextBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class ChildHasItsOwnContextBasePage : ContentPage
	{
		protected ChildHasItsOwnContextBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			if (string.IsNullOrWhiteSpace(Title))
			{
				Title = GetType().Name;
			}
		}
	}

	class ChildHasItsOwnContextHomePage : ChildHasItsOwnContextBasePage<ManagerViewModel>
	{
		public ChildHasItsOwnContextHomePage(ManagerViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new ContentView { BindingContext = viewModel.Company, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) } };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageSetsItAfterAttachingWithMatchingGetterBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsItAfterAttachingWithMatchingGetterBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsItAfterAttachingWithMatchingGetterBasePage : ContentPage
	{
		protected BasePageSetsItAfterAttachingWithMatchingGetterBasePage(object? viewModel = null)
		{
			ViewModelLocator.Attach(this);
			BindingContext = viewModel;
		}
	}

	class BasePageSetsItAfterAttachingWithMatchingGetterHomePage : BasePageSetsItAfterAttachingWithMatchingGetterBasePage<PersonViewModel>
	{
		public BasePageSetsItAfterAttachingWithMatchingGetterHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class PageCallsALocatorBasePage<TViewModel>(TViewModel viewModel) : PageCallsALocatorBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class PageCallsALocatorBasePage : ContentPage
	{
		protected PageCallsALocatorBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
		}
	}

	class PageCallsALocatorHomePage : PageCallsALocatorBasePage<PersonViewModel>
	{
		public PageCallsALocatorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			ViewModelLocator.Attach(this);
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BasePageSetsItFromAPropertyBasePage<TViewModel>(TViewModel viewModel) : BasePageSetsItFromAPropertyBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class BasePageSetsItFromAPropertyBasePage : ContentPage
	{
		protected BasePageSetsItFromAPropertyBasePage(object? viewModel = null)
		{
			Model = viewModel;
		}

		object? Model
		{
			set => BindingContext = ViewModelLocator.Resolve(value);
		}
	}

	class BasePageSetsItFromAPropertyHomePage : BasePageSetsItFromAPropertyBasePage<PersonViewModel>
	{
		public BasePageSetsItFromAPropertyHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class GetTypeIsAMethodOfTheAppBasePage<TViewModel>(TViewModel viewModel) : GetTypeIsAMethodOfTheAppBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class GetTypeIsAMethodOfTheAppBasePage : ContentPage
	{
		protected GetTypeIsAMethodOfTheAppBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			GetType(this);
		}

		static void GetType(Page page) => ViewModelLocator.Attach(page);
	}

	class GetTypeIsAMethodOfTheAppHomePage : GetTypeIsAMethodOfTheAppBasePage<PersonViewModel>
	{
		public GetTypeIsAMethodOfTheAppHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class TwoLevelsOverrideCallsALocatorBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsOverrideCallsALocatorBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsOverrideCallsALocatorBasePage : ContentPage
	{
		protected TwoLevelsOverrideCallsALocatorBasePage(object? viewModel = null)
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

	class TwoLevelsOverrideCallsALocatorHomePage : TwoLevelsOverrideCallsALocatorBasePage<PersonViewModel>
	{
		public TwoLevelsOverrideCallsALocatorHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class TwoLevelsOwnPropertyAttachesBasePage<TViewModel>(TViewModel viewModel) : TwoLevelsOwnPropertyAttachesBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TwoLevelsOwnPropertyAttachesBasePage : ContentPage
	{
		protected TwoLevelsOwnPropertyAttachesBasePage(object? viewModel = null)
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

	class TwoLevelsOwnPropertyAttachesHomePage : TwoLevelsOwnPropertyAttachesBasePage<PersonViewModel>
	{
		public TwoLevelsOwnPropertyAttachesHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OwnPropertyCallsAnExtensionBasePage<TViewModel>(TViewModel viewModel) : OwnPropertyCallsAnExtensionBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class OwnPropertyCallsAnExtensionBasePage : ContentPage
	{
		protected OwnPropertyCallsAnExtensionBasePage(object? viewModel = null)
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

	class OwnPropertyCallsAnExtensionHomePage : OwnPropertyCallsAnExtensionBasePage<PersonViewModel>
	{
		public OwnPropertyCallsAnExtensionHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	static class TitleComesFromAnAppMethodTitles
	{
		static TitleComesFromAnAppMethodBasePage? page;

		public static void Remember(TitleComesFromAnAppMethodBasePage created) => page = created;

		public static string Create()
		{
			if (page is not null)
			{
				ViewModelLocator.Attach(page);
			}
			return "Home";
		}
	}

	abstract class TitleComesFromAnAppMethodBasePage<TViewModel>(TViewModel viewModel) : TitleComesFromAnAppMethodBasePage(viewModel)
		where TViewModel : class
	{
		public new TViewModel BindingContext => (TViewModel)base.BindingContext;
	}

	abstract class TitleComesFromAnAppMethodBasePage : ContentPage
	{
		protected TitleComesFromAnAppMethodBasePage(object? viewModel = null)
		{
			TitleComesFromAnAppMethodTitles.Remember(this);
			BindingContext = viewModel;
			Title = TitleComesFromAnAppMethodTitles.Create();
		}
	}

	class TitleComesFromAnAppMethodHomePage : TitleComesFromAnAppMethodBasePage<PersonViewModel>
	{
		public TitleComesFromAnAppMethodHomePage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}
}