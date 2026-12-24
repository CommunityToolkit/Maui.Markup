using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// Correct code: the rest of the app's code replaces the context or takes the bound view away, so no binding ever gets the PersonViewModel.
[TestFixture]
public class TypedBindingContextTypeContextChangeTests
{
	const string label = "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)";

	const string contextHelpers =
		"""

		public static class ContextExtensions
		{
			public static T WithContext<T>(this T bindable, object? context) where T : BindableObject
			{
				bindable.BindingContext = context;
				return bindable;
			}

			public static void Apply(BindableObject? bindable, object? context)
			{
				if (bindable is not null)
				{
					bindable.BindingContext = context;
				}
			}

			extension(BindableObject bindable)
			{
				public object? ViewModel
				{
					get => bindable.BindingContext;
					set => bindable.BindingContext = value;
				}
			}
		}

		class CompanyBehavior : Behavior<VisualElement>
		{
			protected override void OnAttachedTo(VisualElement bindable)
			{
				base.OnAttachedTo(bindable);
				bindable.BindingContext = new CompanyViewModel();
			}
		}
		""";

	static IEnumerable<TestCaseData> NullConditionalAndTupleWrites()
	{
		yield return new TestCaseData(CreatePageWithMembers(
			"""
				HomePage? Self => this;

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					if (BindingContext is not CompanyViewModel)
					{
						Self?.BindingContext = new CompanyViewModel();
					}
				}
			""")).SetName("Bind_PageOverrideWritesTheContextWithNullConditional_ReportsNothing");

		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					if (BindingContext is not CompanyViewModel)
					{
						(Title, BindingContext) = ("Home", new CompanyViewModel());
					}
				}
			""")).SetName("Bind_PageOverrideWritesTheContextInATuple_ReportsNothing");

		yield return new TestCaseData(CreatePageWithCard("Company = new CompanyViewModel(), ",
			"""
				public static readonly BindableProperty CompanyProperty = BindableProperty.Create(nameof(Company), typeof(CompanyViewModel), typeof(Card), propertyChanged: static (card, _, company) => (card as Card)?.BindingContext = company);

				public CompanyViewModel? Company
				{
					get => (CompanyViewModel?)GetValue(CompanyProperty);
					set => SetValue(CompanyProperty, value);
				}
			""")).SetName("Bind_ControlCallbackWritesTheContextWithNullConditional_ReportsNothing");

		yield return new TestCaseData(CreatePageWithCard("Company = new CompanyViewModel(), ",
			"""
				public static readonly BindableProperty CompanyProperty = BindableProperty.Create(nameof(Company), typeof(CompanyViewModel), typeof(Card), propertyChanged: static (card, _, company) => (((Card)card).BindingContext, ((Card)card).StyleId) = (company, "card"));

				public CompanyViewModel? Company
				{
					get => (CompanyViewModel?)GetValue(CompanyProperty);
					set => SetValue(CompanyProperty, value);
				}
			""")).SetName("Bind_ControlCallbackWritesTheContextInATuple_ReportsNothing");

		yield return new TestCaseData(CreatePageWithCard(string.Empty,
			"""
				public Card() => Self?.BindingContext = new CompanyViewModel();

				Card? Self => this;
			""")).SetName("Bind_ControlConstructorWritesTheContextWithNullConditional_ReportsNothing");

		yield return new TestCaseData(CreatePageWithCard(string.Empty,
			"""
				public Card() => (BindingContext, StyleId) = (new CompanyViewModel(), "card");
			""")).SetName("Bind_ControlConstructorWritesTheContextInATuple_ReportsNothing");
	}

	static IEnumerable<TestCaseData> PageSettersAndExtensionProperties()
	{
		yield return new TestCaseData(CreatePageWithLayout("Company = new CompanyViewModel();", "CompanyViewModel? Company { set => companyLayout?.WithContext(value); }"))
			.SetName("Bind_PageSetterHandsAChildToAnExtensionMethod_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("Company = new CompanyViewModel();", "CompanyViewModel? Company { set => ContextExtensions.Apply(companyLayout, value); }"))
			.SetName("Bind_PageSetterHandsAChildToAStaticMethod_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("Company = new CompanyViewModel();", "CompanyViewModel? Company { set => companyLayout?.ViewModel = value; }"))
			.SetName("Bind_PageSetterWritesAChildThroughAnExtensionProperty_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("companyLayout.ViewModel = new CompanyViewModel();", string.Empty))
			.SetName("Bind_ExtensionPropertyWritesTheContextOfAChild_ReportsNothing");
		yield return new TestCaseData(
			$$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					this.ViewModel = new CompanyViewModel();
					Content = {{label}};
				}
			}
			""").SetName("Bind_ExtensionPropertyWritesTheContextOfThePage_ReportsNothing");
		yield return new TestCaseData(CreateDerivedPage(
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel)
				{
					BindingContext = viewModel;
					this.ViewModel = new CompanyViewModel();
				}
			}
			""")).SetName("Bind_ExtensionPropertyWritesTheContextOfTheBasePage_ReportsNothing");
	}

	static IEnumerable<TestCaseData> ChildrenGivenTheirContextByTheApp()
	{
		yield return new TestCaseData(CreatePageWithLayout("ViewModelLocator.Attach(companyLayout);", string.Empty))
			.SetName("Bind_StaticHelperGivesAChildItsContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("companyLayout.SetValue(ViewModelLocator.AutoWireProperty, true);", string.Empty))
			.SetName("Bind_SetValueOfALocatorPropertyOnAChild_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("ViewModelLocator.SetAutoWire(companyLayout, true);", string.Empty))
			.SetName("Bind_AttachedSetterOfALocatorOnAChild_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("foreach (var child in companyLayout.Children) { ViewModelLocator.Attach((BindableObject)child); }", string.Empty))
			.SetName("Bind_StaticHelperInAForEachGivesChildrenTheirContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("foreach (var child in companyLayout.Children) { ((BindableObject)child).SetValue(ViewModelLocator.AutoWireProperty, true); }", string.Empty))
			.SetName("Bind_SetValueOfALocatorPropertyInAForEach_ReportsNothing");
	}

	static IEnumerable<TestCaseData> OverridesThatAttachALocator()
	{
		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					AttachLocator();
				}

				void AttachLocator() => ViewModelLocator.Attach(this);
			""")).SetName("Bind_ContextChangedOverrideCallsAHelperThatAttachesALocator_ReportsNothing");

		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					Configure();
				}

				void Configure() => AttachLocator();

				void AttachLocator() => ViewModelLocator.Attach(this);
			""")).SetName("Bind_ContextChangedOverrideCallsAHelperTwoMethodsDeep_ReportsNothing");

		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnChildAdded(Element child)
				{
					AttachLocator(child);
					base.OnChildAdded(child);
				}

				void AttachLocator(BindableObject view) => ViewModelLocator.Attach(view);
			""")).SetName("Bind_ChildAddedOverrideCallsAHelperThatAttachesALocator_ReportsNothing");

		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnChildAdded(Element child)
				{
					Configure(child);
					base.OnChildAdded(child);
				}

				void Configure(Element child) => AttachLocator(child);

				void AttachLocator(BindableObject view) => ViewModelLocator.Attach(view);
			""")).SetName("Bind_ChildAddedOverrideCallsAHelperTwoMethodsDeep_ReportsNothing");

		yield return new TestCaseData(CreatePageWithMembers(
			"""
				protected override void OnPropertyChanging(string? propertyName = null)
				{
					base.OnPropertyChanging(propertyName);
					if (propertyName == nameof(Content))
					{
						ViewModelLocator.Attach(this);
					}
				}
			""")).SetName("Bind_PropertyChangingOverrideCallsALocator_ReportsNothing");
	}

	static IEnumerable<TestCaseData> HandlersAddedBeforeTheContext()
	{
		yield return new TestCaseData(CreatePageWithSetup("BindingContextChanged += OnContextChanged;", "void OnContextChanged(object? sender, EventArgs e) => ViewModelLocator.Attach(this);"))
			.SetName("Bind_ContextChangedMethodHandlerAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("this.BindingContextChanged += (_, _) => ViewModelLocator.Attach(this);", string.Empty))
			.SetName("Bind_ContextChangedLambdaSubscribedThroughThis_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("PropertyChanged += OnPagePropertyChanged;", "void OnPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => ViewModelLocator.Attach(this);"))
			.SetName("Bind_PropertyChangedMethodHandlerAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("PropertyChanged += (_, e) => { if (e.PropertyName == nameof(BindingContext)) { ViewModelLocator.Attach(this); } };", string.Empty))
			.SetName("Bind_PropertyChangedLambdaAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("this.OnBindingContextChanged(AttachLocator);", "void AttachLocator() => ViewModelLocator.Attach(this);"))
			.SetName("Bind_OnBindingContextChangedMethodAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("this.OnBindingContextChanged(() => ViewModelLocator.Attach(this));", string.Empty))
			.SetName("Bind_OnBindingContextChangedLambdaAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("this.OnBindingContextChanged((HomePage page, PersonViewModel person) => ViewModelLocator.Attach(page));", string.Empty))
			.SetName("Bind_TypedOnBindingContextChangedLambdaAttachesALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithSetup("this.OnChildAdded(e => ViewModelLocator.Attach(e.Element));", string.Empty))
			.SetName("Bind_OnChildAddedLambdaAttachesALocator_ReportsNothing");
	}

	static IEnumerable<TestCaseData> ControlsThatAttachALocator()
	{
		yield return new TestCaseData(CreatePageWithCard(string.Empty, "public Card() => this.UseViewModel();"))
			.SetName("Bind_ControlConstructorCallsALocatorExtension_ReportsNothing");
		yield return new TestCaseData(CreatePageWithCard(string.Empty, "public Card() => ViewModelLocator.SetAutoWire(this, true);"))
			.SetName("Bind_ControlConstructorCallsALocatorAttachedSetter_ReportsNothing");
		yield return new TestCaseData(CreatePageWithCard("Company = new CompanyViewModel(), ",
			"""
				public CompanyViewModel? Company
				{
					get;
					set
					{
						field = value;
						this.UseViewModel();
					}
				}
			""")).SetName("Bind_ControlPropertySetterCallsALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithCard("Company = new CompanyViewModel(), ",
			"""
				public static readonly BindableProperty CompanyProperty = BindableProperty.Create(nameof(Company), typeof(CompanyViewModel), typeof(Card), propertyChanged: static (card, _, _) => ViewModelLocator.Attach(card));

				public CompanyViewModel? Company
				{
					get => (CompanyViewModel?)GetValue(CompanyProperty);
					set => SetValue(CompanyProperty, value);
				}
			""")).SetName("Bind_ControlPropertyChangedCallbackCallsALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithCard(string.Empty,
			"""
				protected override void OnParentSet()
				{
					base.OnParentSet();
					if (Parent is not null)
					{
						ViewModelLocator.Attach(this);
					}
				}
			""")).SetName("Bind_ControlOnParentSetCallsALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithCard(string.Empty,
			"""
				protected override void OnBindingContextChanged()
				{
					ViewModelLocator.Attach(this);
					base.OnBindingContextChanged();
				}
			""")).SetName("Bind_ControlInAPageContentOverridesContextChangedWithALocator_ReportsNothing");
	}

	static IEnumerable<TestCaseData> BehaviorsThatSetTheContextOfTheirView()
	{
		yield return new TestCaseData(CreatePageWithStatementAfterContext("Behaviors.Add(new CompanyBehavior());"))
			.SetName("Bind_PageAddsABehaviorThatSetsItsContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatementAfterContext("this.Behaviors(new CompanyBehavior());"))
			.SetName("Bind_PageAddsAContextBehaviorWithMarkup_ReportsNothing");
		yield return new TestCaseData(CreateDerivedPage(
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel)
				{
					BindingContext = viewModel;
					Behaviors.Add(new CompanyBehavior());
				}
			}
			""")).SetName("Bind_BasePageAddsABehaviorThatSetsItsContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("companyLayout.Behaviors.Add(new CompanyBehavior());", string.Empty))
			.SetName("Bind_BehaviorAddedToAChildSetsItsContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatements($"BindingContext = viewModel; Content = new VerticalStackLayout {{ {label} }}.Behaviors(new CompanyBehavior());"))
			.SetName("Bind_ChildCreatedWithABehaviorThatSetsItsContext_ReportsNothing");
	}

	static IEnumerable<TestCaseData> StylesThatTurnOnALocator()
	{
		yield return new TestCaseData(CreatePageWithStatementAfterContext("SetValue(CompanyLocator.IsOnProperty, true);")
			+ """
			static class CompanyLocator
			{
				public static readonly BindableProperty IsOnProperty;

				static CompanyLocator() => IsOnProperty = BindableProperty.CreateAttached("IsOn", typeof(bool), typeof(CompanyLocator), false, propertyChanged: static (view, _, _) => ViewModelLocator.Attach(view));
			}

			""").SetName("Bind_LocatorPropertyCreatedInAStaticConstructor_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatementAfterContext("SetValue(StyleProperty, new Style(typeof(ContentPage)) { Setters = { new Setter { Property = ViewModelLocator.AutoWireProperty, Value = true } } });"))
			.SetName("Bind_StyleSetterSetWithSetValueTurnsOnALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatementAfterContext("SetValue(StyleProperty, (Style)new Style<HomePage>((ViewModelLocator.AutoWireProperty, true)));"))
			.SetName("Bind_MarkupStyleSetWithSetValueTurnsOnALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatementAfterContext("this.Style(new Style<HomePage>((ViewModelLocator.AutoWireProperty, true)));"))
			.SetName("Bind_MarkupStyleMethodTurnsOnALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithLayout("companyLayout.SetValue(VisualElement.StyleProperty, new Style(typeof(VerticalStackLayout)) { Setters = { new Setter { Property = ViewModelLocator.AutoWireProperty, Value = true } } });", string.Empty))
			.SetName("Bind_StyleSetterOnAChildTurnsOnALocator_ReportsNothing");
		yield return new TestCaseData(CreatePageWithMembers(
			"""
				readonly Style autoWired = new(typeof(VerticalStackLayout)) { Setters = { new Setter { Property = ViewModelLocator.AutoWireProperty, Value = true } } };

				protected override void OnChildAdded(Element child)
				{
					((VisualElement)child).Style = autoWired;
					base.OnChildAdded(child);
				}
			""")).SetName("Bind_OverrideSetsAStyleFromAFieldThatTurnsOnALocator_ReportsNothing");
	}

	static IEnumerable<TestCaseData> BaseConstructorsThatReplaceTheParameter()
	{
		yield return new TestCaseData(CreateDerivedPage(
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel)
				{
					var models = new Dictionary<string, object> { ["home"] = new CompanyViewModel() };
					models.TryGetValue("home", out viewModel);
					BindingContext = viewModel;
				}
			}
			""")).SetName("Bind_BaseConstructorReplacesTheParameterThroughOut_ReportsNothing");
		yield return new TestCaseData(CreateDerivedPage(
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object? viewModel)
				{
					ref var model = ref viewModel;
					model = new CompanyViewModel();
					BindingContext = viewModel;
				}
			}
			""")).SetName("Bind_BaseConstructorReplacesTheParameterThroughARefLocal_ReportsNothing");
	}

	static IEnumerable<TestCaseData> BasePagesThatDoNotKeepTheContext()
	{
		const string plainRoot =
			"""
			abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null) => BindingContext = viewModel;
			}

			""";

		const string passOn =
			"""
			abstract class BasePage<T>(T viewModel) : RootPage(viewModel) where T : class;

			""";

		const string genericPage =
			$$"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = {{label}};
				}
			}

			""";

		yield return new TestCaseData(genericPage + plainRoot +
			"""
			abstract class BasePage<T> : RootPage where T : class
			{
				protected BasePage(T viewModel) : base(viewModel) => ViewModelLocator.Attach(this);
			}
			""").SetName("Bind_MiddlePageWithAnExpressionBodyCallsALocator_ReportsNothing");

		yield return new TestCaseData(genericPage + passOn +
			"""
			abstract class RootPage : ContentPage
			{
				readonly Label header = new();

				protected RootPage(object? viewModel = null) => header.BindingContext = viewModel;
			}
			""").SetName("Bind_BasePageSetsOnlyTheContextOfItsOwnView_ReportsNothing");

		yield return new TestCaseData(genericPage + passOn +
			"""
			abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null)
				{
					if (viewModel is PersonViewModel)
					{
						return;
					}

					BindingContext = viewModel;
				}
			}
			""").SetName("Bind_BasePageReturnsBeforeSettingTheContext_ReportsNothing");

		yield return new TestCaseData(
			$$"""
			class HomePage : BasePage<PersonViewModel>
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = {{label}};
				}

				protected override string Header
				{
					set
					{
						Title = value;
						ViewModelLocator.Attach(this);
					}
				}
			}

			""" + passOn +
			"""
			abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				protected virtual string Header
				{
					set => Title = value;
				}
			}
			""").SetName("Bind_PageOverridesAPropertyThatTheBaseConstructorSets_ReportsNothing");

		yield return new TestCaseData(genericPage + passOn +
			"""
			abstract partial class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null)
				{
					BindingContext = viewModel;
					Header = "Home";
				}

				public partial string Header { get; set; }
			}

			abstract partial class RootPage
			{
				public partial string Header
				{
					get => Title;
					set
					{
						Title = value;
						ViewModelLocator.Attach(this);
					}
				}
			}
			""").SetName("Bind_PartialPropertyOfTheBasePageCallsALocator_ReportsNothing");

		yield return new TestCaseData(genericPage + passOn +
			"""
			abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null)
				{
					SetValue(BindingContextProperty, new CompanyViewModel());
					BindingContext ??= viewModel;
				}
			}
			""").SetName("Bind_BasePageSetsTheContextOnlyWhenNoneIsSet_ReportsNothing");

		yield return new TestCaseData(genericPage + passOn +
			"""
			abstract class RootPage : ContentPage
			{
				protected RootPage(object? viewModel = null)
				{
					BindingContext = viewModel;
					SetValue(BindingContextProperty, new CompanyViewModel());
				}
			}
			""").SetName("Bind_BasePageReplacesTheContextWithSetValue_ReportsNothing");
	}

	static IEnumerable<TestCaseData> PagesThatDoNotKeepTheirContentOrContext()
	{
		yield return new TestCaseData(CreatePageWithStatements($"Content = {label}; ClearLogicalChildren(); BindingContext = viewModel;"))
			.SetName("Bind_PageClearsItsLogicalChildrenBeforeTheContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatements($"Content = {label}; RemoveLogicalChild(Content); BindingContext = viewModel;"))
			.SetName("Bind_PageRemovesItsContentBeforeTheContext_ReportsNothing");
		yield return new TestCaseData(CreatePageWithStatements($"BindingContext = viewModel; VisualStateManager.SetVisualStateGroups(this, new VisualStateGroupList {{ new VisualStateGroup {{ Name = \"States\", States = {{ new VisualState {{ Name = \"Normal\", Setters = {{ new Setter {{ Property = BindingContextProperty, Value = new CompanyViewModel() }} }} }} }} }} }}); Content = {label};"))
			.SetName("Bind_VisualStateSetterSetsTheContext_ReportsNothing");
	}

	static IEnumerable<TestCaseData> UnfinishedCode()
	{
		const string pageWithoutViewModel =
			$$"""
			class HomePage : BasePage
			{
				public HomePage() : base()
				{
					Content = {{label}};
				}
			}

			""";

		const string pageWithViewModel =
			$$"""
			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = {{label}};
				}
			}

			""";

		yield return new TestCaseData(pageWithViewModel +
			"""
			abstract class BasePage : ContentPage
			{
				protected BasePage(object viewModel) : this(viewModel, 1) { }
				protected BasePage(object viewModel, int count) : this(viewModel) { }
			}
			""").SetName("Bind_BaseConstructorsCallEachOther_DoesNotThrow");

		yield return new TestCaseData(pageWithoutViewModel +
			"""
			class BasePage(PersonViewModel viewModel) : ContentPage
			{
				public BasePage() { BindingContext = viewModel; }
			}
			""").SetName("Bind_HalfConvertedPrimaryConstructor_DoesNotThrow");

		yield return new TestCaseData(
			$$"""
			class HomePage : BasePage
			{
				public HomePage() : base("Home")
				{
					Content = {{label}};
				}
			}

			class RootPage : ContentPage
			{
				public RootPage(object viewModel) => BindingContext = viewModel;
			}

			class BasePage(string title, PersonViewModel viewModel) : RootPage(viewModel)
			{
				public BasePage(string title) : base(viewModel) { }
			}
			""").SetName("Bind_HalfConvertedMiddlePage_DoesNotThrow");

		yield return new TestCaseData(pageWithoutViewModel +
			"""
			class BasePage : ContentPage
			{
				public BasePage() { BindingContext = viewModel; }
				public BasePage(PersonViewModel viewModel) { BindingContext = viewModel; }
			}
			""").SetName("Bind_ParameterOfAnotherConstructor_DoesNotThrow");
	}

	[TestCaseSource(nameof(NullConditionalAndTupleWrites))]
	public async Task Bind_ContextWrittenWithNullConditionalOrTuple_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(PageSettersAndExtensionProperties))]
	public async Task Bind_PageSetterOrExtensionPropertyWritesTheContext_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(ChildrenGivenTheirContextByTheApp))]
	public async Task Bind_ChildGivenItsContextByTheApp_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(OverridesThatAttachALocator))]
	public async Task Bind_PageOverrideAttachesALocator_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(HandlersAddedBeforeTheContext))]
	public async Task Bind_HandlerAddedBeforeTheContext_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(ControlsThatAttachALocator))]
	public async Task Bind_AppControlAttachesALocator_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(BehaviorsThatSetTheContextOfTheirView))]
	public async Task Bind_AppBehaviorSetsTheContextOfItsView_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(StylesThatTurnOnALocator))]
	public async Task Bind_StyleTurnsOnALocator_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(BaseConstructorsThatReplaceTheParameter))]
	public async Task Bind_BaseConstructorReplacesTheParameter_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(BasePagesThatDoNotKeepTheContext))]
	public async Task Bind_BasePageDoesNotKeepTheContext_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCaseSource(nameof(PagesThatDoNotKeepTheirContentOrContext))]
	public async Task Bind_PageDoesNotKeepItsContentOrContext_ReportsNothing(string code)
	{
		// Act & Assert
		await VerifyNothingIsReported(code);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Bind_LocatorsAndSettersInCultureWithDotlessI_ReportsNothing(string cultureName)
	{
		// Arrange
		using var culture = new TypedBindingContextTypeCultureTests.CultureScope(cultureName);
		var shapes = ChildrenGivenTheirContextByTheApp()
			.Concat(PageSettersAndExtensionProperties())
			.Concat(StylesThatTurnOnALocator())
			.Concat(ControlsThatAttachALocator())
			.Select(static testCase => (string)(testCase.Arguments[0] ?? string.Empty))
			.ToList();

		foreach (var code in shapes)
		{
			// Act & Assert
			await VerifyNothingIsReported(code);
		}
	}

	[TestCaseSource(nameof(UnfinishedCode))]
	public async Task Bind_UnfinishedCode_DoesNotThrow(string code)
	{
		// Arrange
		var test = new Test
		{
			TestCode = CreateSource(code),
			CompilerDiagnostics = CompilerDiagnostics.None
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// The constructor is still being typed, but its base call already passes the view model on, so the report is right.
	[Test]
	public async Task Bind_BaseConstructorWithABaseCallButNoBody_ReportsError()
	{
		// Arrange
		var test = new Test
		{
			TestCode = CreateSource(
				"""
				class HomePage : BasePage
				{
					public HomePage(PersonViewModel viewModel) : base({|#1:viewModel|})
					{
						Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
					}
				}

				abstract class RootPage : ContentPage
				{
					protected RootPage(object viewModel) => BindingContext = viewModel;
				}

				abstract class BasePage : RootPage
				{
					protected BasePage(object viewModel) : base(viewModel)
				}
				"""),
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.ExpectedDiagnostics.Add(CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the RootPage constructor"));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	static async Task VerifyNothingIsReported(string code)
		=> await VerifyAnalyzerAsync(CreateSource(code + contextHelpers + TypedBindingContextTypePageSetupTests.Locator));

	static string CreatePageWithStatements(string statements)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					{{statements}}
				}
			}
			""";

	static string CreatePageWithMembers(string members)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new VerticalStackLayout { {{label}} };
				}

			{{members}}
			}
			""";

	static string CreatePageWithSetup(string statementBeforeContext, string members)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					{{statementBeforeContext}}
					BindingContext = viewModel;
					Content = {{label}};
				}

				{{members}}
			}
			""";

	static string CreatePageWithStatementAfterContext(string statement)
		=> CreatePageWithStatements($"BindingContext = viewModel; {statement} Content = {label};");

	static string CreatePageWithLayout(string statementBetweenContentAndContext, string members)
		=> $$"""
			class HomePage : ContentPage
			{
				VerticalStackLayout companyLayout;

				public HomePage(PersonViewModel viewModel)
				{
					Content = new VerticalStackLayout { new VerticalStackLayout { {{label}} }.Assign(out companyLayout) };
					{{statementBetweenContentAndContext}}
					BindingContext = viewModel;
				}

				{{members}}
			}
			""";

	static string CreatePageWithCard(string cardInitializer, string cardMembers)
		=> $$"""
			class HomePage : ContentPage
			{
				public HomePage(PersonViewModel viewModel)
				{
					Content = new Card { {{cardInitializer}}Content = {{label}} };
					BindingContext = viewModel;
				}
			}

			class Card : ContentView
			{
			{{cardMembers}}
			}
			""";

	static string CreateDerivedPage(string basePage)
		=> $$"""
			class HomePage : BasePage
			{
				public HomePage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = {{label}};
				}
			}

			{{basePage}}
			""";
}