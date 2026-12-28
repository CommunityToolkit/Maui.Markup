using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>The cases where code that the analyzer follows could change a BindingContext.</summary>
partial class TypedBindingContextAnalyzerRuntimeTests
{
	static IEnumerable<TestCaseData> ContextChangePositiveCases()
	{
		yield return Case("OverrideOnlyCallsThePagesOwnHarmlessMethod", static () => _ = new CountingOverridePage(new PersonViewModel()));
		yield return Case("BasePageSetsItsOwnBindablePropertyWithoutACallback", static () => _ = new HeaderDerivedPage(new PersonViewModel()));
		yield return Case("InitializeOnlySetsTheTitle", static () => _ = new TitleInitializingPage(new PersonViewModel()));
		yield return Case("MethodInTheContentOnlyAddsAHandler", static () => _ = new ButtonMethodPage(new PersonViewModel()));
		yield return Case("HandlersOfEventsThatAreRaisedAfterThePageIsBuilt", static () => _ = new LateEventsPage(new PersonViewModel()));
	}

	static IEnumerable<TestCaseData> ContextChangeReplacedContextCases()
	{
		yield return ReplacedContextCase("NullConditionalWrite", static () => new NullConditionalWritePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("TupleWrite", static () => new TupleWritePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OwnPropertySetterHandsTheChildToAHelper", static () => new ChildHandingPropertyPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("ExtensionProperty", static () => new ExtensionPropertyPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("StaticHelperSetsTheChildContext", static () => new ChildAttachingPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetValueOfALocatorPropertyOnTheChild", static () => new ChildAutoWiringPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OverrideCallsThePagesOwnHelper", static () => new OwnHelperInOnPropertyChangedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("HandlerAddedBeforeTheContext", static () => new PropertyChangedHandlerPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("ControlConstructorAttachesALocator", static () => new ConstructorCardPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("ControlSetterAttachesALocator", static () => new SetterCardPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("ControlPropertyChangedCallbackAttachesALocator", static () => new CallbackCardPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BehaviorSetsTheContext", static () => new BehaviorPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("StyleSetterTurnsOnALocator", static () => new LocatorStylePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("GeneratedMethodSetsAPropertyWhoseCallbackSetsTheContext", static () => new GeneratedMethodPage().Label);
		yield return ReplacedContextCase("HandlerInTheContentSetsTheChildContext", static () => new SelectionHandlerPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MethodInTheContentSelectsACompany", static () => new CompanyPickerPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("MethodInACardSelectsACompany", static () => new CompanyCardPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("HandlerAddedBeforeTheContentRunsWhenABindingSelectsACompany", static () => new BoundCompanyPickerPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("CommandInTheContentSetsTheChildContext", static () => new RefreshCommandPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PresenterThatKeepsTheChildSetsItsContext", static () => new PresenterPage(new PersonViewModel()).Label);
	}

	// Deliberate mistakes: the code below only looks like it could change the context, so MCTM001 reports it and it throws.
#pragma warning disable MCTM001
	sealed class CountingOverridePage : ContentPage
	{
		int contextChangeCount;

		public CountingOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			CountContextChange();
		}

		void CountContextChange() => contextChangeCount++;
	}

	abstract class HeaderBasePage : ContentPage
	{
		public static readonly BindableProperty HeaderProperty = BindableProperty.Create(nameof(Header), typeof(string), typeof(HeaderBasePage));

		protected HeaderBasePage(object viewModel)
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

	sealed class HeaderDerivedPage : HeaderBasePage
	{
		public HeaderDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	sealed class TitleInitializingPage : ContentPage
	{
		public TitleInitializingPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Initialize();
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}

		void Initialize() => Title = "Home";
	}

	sealed class LateEventsPage : ContentPage
	{
		readonly VerticalStackLayout panel;

		public LateEventsPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Appearing += AttachLocator;
			Disappearing += AttachLocator;
			NavigatedTo += AttachLocator;
			NavigatedFrom += AttachLocator;
			Loaded += AttachLocator;
			Unloaded += AttachLocator;
			SizeChanged += AttachLocator;
			Content = new VerticalStackLayout
			{
				new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) }.Assign(out panel)
					.Invoke(layout =>
					{
						layout.Loaded += AttachLocator;
						layout.Unloaded += AttachLocator;
						layout.SizeChanged += AttachLocator;
					})
			};
		}

		void AttachLocator(object? sender, EventArgs e) => ViewModelLocator.Attach(panel);
	}

	sealed class ButtonMethodPage : ContentPage
	{
		readonly Label status = new();

		public ButtonMethodPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout
			{
				CreateButton(OnSaveClicked),
				new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
			};
		}

		static Button CreateButton(EventHandler clicked)
		{
			var button = new Button { Text = "Save" };
			button.Clicked += clicked;
			return button;
		}

		void OnSaveClicked(object? sender, EventArgs e) => status.Text = "Saved";
	}
#pragma warning restore MCTM001

	sealed class NullConditionalWritePage : ContentPage
	{
		public NullConditionalWritePage(PersonViewModel viewModel)
		{
			Content = new VerticalStackLayout
			{
				new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) }.Assign(out VerticalStackLayout companyLayout)
			};
			companyLayout?.BindingContext = new CompanyViewModel();
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class TupleWritePage : ContentPage
	{
		public TupleWritePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			(Title, BindingContext) = ("Home", new CompanyViewModel());
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ChildHandingPropertyPage : ContentPage
	{
		public ChildHandingPropertyPage(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
			IsLocatorEnabled = true;
			BindingContext = viewModel;
		}

		public Label Label { get; }

		bool IsLocatorEnabled
		{
			get;
			set
			{
				field = value;
				if (value)
				{
					ViewModelLocator.Attach(Label);
				}
			}
		}
	}

	sealed class ExtensionPropertyPage : ContentPage
	{
		public ExtensionPropertyPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.CompanyContext = new CompanyViewModel();
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ChildAttachingPage : ContentPage
	{
		public ChildAttachingPage(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			ViewModelLocator.Attach(label);
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ChildAutoWiringPage : ContentPage
	{
		public ChildAutoWiringPage(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			label.SetValue(ViewModelLocator.AutoWireProperty, true);
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SelectionHandlerPage : ContentPage
	{
		public SelectionHandlerPage(PersonViewModel viewModel)
		{
			Content = new VerticalStackLayout
			{
				new CollectionView { ItemsSource = new[] { "Contoso" }, SelectionMode = SelectionMode.Single }.Assign(out CollectionView companies).Invoke(list => list.SelectionChanged += OnCompanySelected),
				new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label)
			};
			Label = label;
			companies.SelectedItem = "Contoso";
			BindingContext = viewModel;
		}

		public Label Label { get; }

		void OnCompanySelected(object? sender, SelectionChangedEventArgs e) => ShowCompany();

		void ShowCompany() => ViewModelLocator.Attach(Label);
	}

	sealed class CompanyPickerPage : ContentPage
	{
		public CompanyPickerPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout
			{
				(Label = new Label()).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name),
				CreateCompanyPicker()
			};
		}

		public Label Label { get; private set; }

		Picker CreateCompanyPicker()
		{
			var picker = new Picker { ItemsSource = new[] { "Contoso" } };
			picker.SelectedIndexChanged += OnCompanyPicked;
			picker.SelectedIndex = 0;
			return picker;
		}

		void OnCompanyPicked(object? sender, EventArgs e) => ViewModelLocator.Attach(Label);
	}

	sealed class CompanyCardPage : ContentPage
	{
		public CompanyCardPage(PersonViewModel viewModel) => Content = new Border
		{
			BindingContext = viewModel,
			Content = new VerticalStackLayout
			{
				(Label = new Label()).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name),
				CreateCompanyPicker()
			}
		};

		public Label Label { get; private set; }

		Picker CreateCompanyPicker()
		{
			var picker = new Picker { ItemsSource = new[] { "Contoso" } };
			picker.SelectedIndexChanged += OnCompanyPicked;
			picker.SelectedIndex = 0;
			return picker;
		}

		void OnCompanyPicked(object? sender, EventArgs e) => ViewModelLocator.Attach(Label);
	}

	sealed class BoundCompanyPickerPage : ContentPage
	{
		readonly Picker companyPicker = new() { ItemsSource = new[] { "Contoso" } };

		public BoundCompanyPickerPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			companyPicker.SelectedIndexChanged += OnCompanyPicked;
			Content = new VerticalStackLayout
			{
				companyPicker.Bind(Picker.SelectedIndexProperty, static (PersonViewModel vm) => vm.Name.Length, mode: BindingMode.OneWay),
				(Label = new Label()).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
			};
		}

		public Label Label { get; private set; }

		void OnCompanyPicked(object? sender, EventArgs e) => ViewModelLocator.Attach(Label);
	}

	sealed class RefreshCommandPage : ContentPage
	{
		public RefreshCommandPage(PersonViewModel viewModel)
		{
			Label = new Label();
			Content = new RefreshView
			{
				Command = new Command(() => ShowCompany()),
				Content = Label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
			}.Assign(out RefreshView refreshView);
			refreshView.IsRefreshing = true;
			BindingContext = viewModel;
		}

		public Label Label { get; }

		void ShowCompany() => ViewModelLocator.Attach(Label);
	}

	sealed class PresenterPage : ContentPage
	{
		public PresenterPage(PersonViewModel viewModel)
		{
			var presenter = new CompanyPresenter();
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			presenter.SetView(label);
			presenter.ShowCompany();
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class CompanyPresenter
	{
		View? view;

		public void SetView(View newView) => view = newView;

		public void ShowCompany()
		{
			if (view is not null)
			{
				ViewModelLocator.Attach(view);
			}
		}
	}

	sealed class OwnHelperInOnPropertyChangedPage : ContentPage
	{
		public OwnHelperInOnPropertyChangedPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }

		protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			base.OnPropertyChanged(propertyName);
			if (propertyName == nameof(BindingContext))
			{
				UseCompanyContext();
			}
		}

		void UseCompanyContext() => ViewModelLocator.Attach(this);
	}

	sealed class PropertyChangedHandlerPage : ContentPage
	{
		public PropertyChangedHandlerPage(PersonViewModel viewModel)
		{
			PropertyChanged += (_, e) =>
			{
				if (e.PropertyName == nameof(BindingContext))
				{
					ViewModelLocator.Attach(this);
				}
			};
			BindingContext = viewModel;
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ConstructorCardPage : ContentPage
	{
		public ConstructorCardPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new LocatingConstructorCard { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetterCardPage : ContentPage
	{
		public SetterCardPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new LocatingSetterCard { IsLocatorEnabled = true, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class CallbackCardPage : ContentPage
	{
		public CallbackCardPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new LocatingCallbackCard { IsLocatorEnabled = true, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class BehaviorPage : ContentPage
	{
		public BehaviorPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new ContentView { Behaviors = { new CompanyContextBehavior() }, Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class LocatingConstructorCard : ContentView
	{
		public LocatingConstructorCard() => ViewModelLocator.Attach(this);
	}

	sealed class LocatingSetterCard : ContentView
	{
		public bool IsLocatorEnabled
		{
			get;
			set
			{
				field = value;
				if (value)
				{
					ViewModelLocator.Attach(this);
				}
			}
		}
	}

	sealed class LocatingCallbackCard : ContentView
	{
		public static readonly BindableProperty IsLocatorEnabledProperty = BindableProperty.Create(nameof(IsLocatorEnabled), typeof(bool), typeof(LocatingCallbackCard), false, propertyChanged: static (card, _, _) => ViewModelLocator.Attach(card));

		public bool IsLocatorEnabled
		{
			get => (bool)GetValue(IsLocatorEnabledProperty);
			set => SetValue(IsLocatorEnabledProperty, value);
		}
	}

	sealed class CompanyContextBehavior : Behavior<View>
	{
		protected override void OnAttachedTo(View bindable)
		{
			base.OnAttachedTo(bindable);
			bindable.BindingContext = new CompanyViewModel();
		}
	}

	sealed class LocatorStylePage : ContentPage
	{
		public LocatorStylePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Style = new Style(typeof(ContentPage)) { Setters = { new Setter { Property = ViewModelLocator.AutoWireProperty, Value = true } } };
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	// The generated code names this page, so it can't be private, and its constructor can't take the private view model.
	[GenerateMarkupExtensions]
	internal sealed class GeneratedMethodPage : ContentPage
	{
		public static readonly BindableProperty CompanyProperty = BindableProperty.Create(nameof(Company), typeof(object), typeof(GeneratedMethodPage), propertyChanged: static (page, _, company) => page.BindingContext = company);

		public GeneratedMethodPage()
		{
			BindingContext = new PersonViewModel();
			this.Company(new CompanyViewModel());
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }

		public object? Company
		{
			get => GetValue(CompanyProperty);
			set => SetValue(CompanyProperty, value);
		}
	}
}

static class CompanyContextExtensions
{
	extension(BindableObject view)
	{
		public object? CompanyContext
		{
			get => view.BindingContext;
			set => view.BindingContext = value;
		}
	}
}