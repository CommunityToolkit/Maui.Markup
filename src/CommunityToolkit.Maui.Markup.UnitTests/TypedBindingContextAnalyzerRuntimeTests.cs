using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>
/// Runs the code of the MCTM001 and MCTM002 analyzer tests in a real .NET MAUI object tree, to check the analyzer's claims:
/// each binding it reports throws at run time, and where it stays silent because the BindingContext is replaced, the binding ends up with a context of its type.
/// </summary>
[TestFixture]
partial class TypedBindingContextAnalyzerRuntimeTests : BaseMarkupTestFixture
{
	// Deliberate mistakes: these cases check that the runtime throws where MCTM001 and MCTM002 report.
#pragma warning disable MCTM001, MCTM002
	static IEnumerable<TestCaseData> AnalyzerPositiveCases()
	{
		yield return Case("ObjectInitializerWithMarkupCalls", static () => new Label { BindingContext = new PersonViewModel() }.Text("Name").FontSize(12).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
		yield return Case("ExplicitTypeArguments", static () => new Label { BindingContext = new PersonViewModel() }.Bind<Label, CompanyViewModel, string>(Label.TextProperty, vm => vm.Name));
		yield return Case("HandlersOverload", static () => new Label { BindingContext = new PersonViewModel() }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name + "!", [(static vm => vm, nameof(CompanyViewModel.Name))]));
		yield return Case("LocalDeclaredWithContext", static () =>
		{
			var label = new Label { BindingContext = new PersonViewModel() };
			label.Text = "Name";
			label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
		});
		yield return Case("LocalAssignedBeforeBind", static () =>
		{
			var label = new Label();
			label.BindingContext = new PersonViewModel();
			label.TextColor(Colors.Red);
			label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
		});
		yield return Case("ConstructorNestedContent", static () => _ = new NestedContentPersonPage(new PersonViewModel()));
		yield return Case("ConstructorContentBeforeContext", static () => _ = new ContentFirstPersonView(new PersonViewModel()));
		yield return Case("ThisBindInConstructor", static () => _ = new ThisBindPersonPage(new PersonViewModel()));
		yield return Case("BaseConstructorContext", static () => _ = new DerivedPersonPage(new PersonViewModel()));
		yield return Case("ContentPageObjectInitializer", static () => _ = new ContentPage
		{
			BindingContext = new PersonViewModel(),
			Content = new RefreshView
			{
				Content = new HorizontalStackLayout
				{
					new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
				}
			}
		});
		yield return Case("BindCommand", static () => new Button { BindingContext = new PersonViewModel() }.BindCommand(static (CompanyViewModel vm) => vm.SaveCommand));
		yield return Case("BindCommandParameter", static () => new Button { BindingContext = new PersonViewModel() }.BindCommand(static (PersonViewModel vm) => vm.SaveCommand, parameterGetter: static (CompanyViewModel vm) => vm.Name));
		yield return Case("BindTapGesture", static () => new Label { BindingContext = new PersonViewModel() }.BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand));
		yield return Case("SealedContextAndInterface", static () => new Label { BindingContext = new SealedPersonViewModel() }.Bind(Label.TextProperty, static (INamed vm) => vm.Name));
		yield return Case("ValueTypeContext", static () => new Label { BindingContext = DateTime.Now }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
		yield return Case("BindableLayoutItemTemplate", static () => new VerticalStackLayout()
			.ItemTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))
			.ItemsSource(new[] { new StoryModel() }));
		yield return Case("TemplateSelectorCase", static () => new VerticalStackLayout()
			.ItemTemplateSelector(new TemplateSelector<object>().Case<StoryModel>(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)))
			.ItemsSource(new[] { new StoryModel() }));
		yield return Case("TemplateSelectorWhen", static () => new VerticalStackLayout()
			.ItemTemplateSelector(new TemplateSelector<StoryModel>().When(static _ => true, () => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)))
			.ItemsSource(new[] { new StoryModel() }));
		yield return Case("ControlTemplate", static () => new ContentView { BindingContext = new PersonViewModel() }.ControlTemplate(() => new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)));
		yield return Case("ControlTemplateWithContextOfPage", static () => _ = new ContentPage
		{
			BindingContext = new PersonViewModel(),
			Content = new ContentView().ControlTemplate(() => new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name))
		});
		yield return Case("LayoutEmptyViewTemplate", static () => _ = new ContentPage
		{
			BindingContext = new PersonViewModel(),
			Content = new VerticalStackLayout().ItemsSource(Array.Empty<StoryModel>()).EmptyViewTemplate(() => new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name))
		});
		yield return Case("TemplateSubclassPassesViewFactory", static () => new VerticalStackLayout()
			.ItemTemplate(new CommentDataTemplate())
			.ItemsSource(new[] { new StoryModel() }));
		yield return Case("TemplateSubclassPassesLambda", static () => new VerticalStackLayout()
			.ItemTemplate(new CommentLambdaDataTemplate())
			.ItemsSource(new[] { new StoryModel() }));
#pragma warning disable CS0618 // ListView is obsolete in .NET MAUI 11, but apps still use it and the analyzer checks its templates.
		yield return Case("ListViewViewCellTemplate", static () =>
		{
			var listView = new ListView
			{
				ItemsSource = new List<StoryModel> { new() },
				ItemTemplate = new DataTemplate(() => new ViewCell { View = new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text) })
			};
			_ = ((ITemplatedItemsView<Cell>)listView).TemplatedItems[0];
		});
#pragma warning restore CS0618
		yield return Case("ShellSetNavBarIsVisible", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Shell.SetNavBarIsVisible(page, false)));
		yield return Case("ShellSetTabBarIsVisible", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Shell.SetTabBarIsVisible(page, false)));
		yield return Case("NavigationPageSetHasNavigationBar", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => NavigationPage.SetHasNavigationBar(page, false)));
		yield return Case("ShellSetBackButtonBehavior", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Shell.SetBackButtonBehavior(page, new BackButtonBehavior())));
		yield return Case("ShellSetPresentationMode", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Shell.SetPresentationMode(page, PresentationMode.Modal)));
#pragma warning disable CS0618 // Obsolete in .NET MAUI 11, but apps still call it in page constructors.
		yield return Case("PlatformSetUseSafeArea", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page.SetUseSafeArea(page.On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>(), true)));
#pragma warning restore CS0618
		yield return Case("SetDynamicResource", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => page.SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground")));
		yield return Case("SetAppThemeColor", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => page.SetAppThemeColor(VisualElement.BackgroundColorProperty, Colors.White, Colors.Black)));
		yield return Case("SemanticPropertiesSetDescription", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => SemanticProperties.SetDescription(page, "Home")));
		yield return Case("SetValueOfTitle", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => page.SetValue(Page.TitleProperty, "Home")));
		yield return Case("ShellSetTitleView", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => Shell.SetTitleView(page, new Label { Text = "Home" })));
		yield return Case("ColorMath", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => page.BackgroundColor = Colors.Red.MultiplyAlpha(0.75f)));
		yield return Case("TitleFromGetType", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page => page.Title = page.GetType().Name));
		yield return Case("TwoSetupCalls", static () => _ = new SetupCallPersonPage(new PersonViewModel(), static page =>
		{
			Shell.SetNavBarIsVisible(page, false);
			Shell.SetTabBarIsVisible(page, false);
		}));
		yield return Case("SetupCallBetweenContentAndContext", static () => _ = new ContentFirstSetupCallPage(new PersonViewModel()));
		yield return Case("PageOverrideOnlyCallsAnotherObject", static () => _ = new TrackingOverridePage(new PersonViewModel()));
		yield return Case("PageOverrideOnlyCallsDebugWriteLine", static () => _ = new LoggingOverridePage(new PersonViewModel()));
		yield return Case("BasePageSetsItsOwnAutoProperty", static () => _ = new AutoPropertyDerivedPage(new PersonViewModel()));
		yield return Case("BasePageSetsAPropertyThatSetsTheTitle", static () => _ = new TitlePropertyDerivedPage(new PersonViewModel()));
		yield return Case("BasePageOverrideOfOnPropertyChangedOnlyCallsTheBase", static () => _ = new PropertyChangedDerivedPage(new PersonViewModel()));

		foreach (var testCase in BasePagePositiveCases().Concat(PageMethodPositiveCases()))
		{
			yield return testCase;
		}

		foreach (var testCase in BasePageShapePositiveCases().Concat(ContextChangePositiveCases()))
		{
			yield return testCase;
		}
	}

	[TestCaseSource(nameof(AnalyzerPositiveCases))]
	public void ReportedBinding_ThrowsInvalidOperationExceptionAtRunTime(Action runCase)
	{
		// Act & Assert
		Assert.That(() => runCase(), Throws.InvalidOperationException);
	}

	static TestCaseData Case(string name, Action runCase) => new TestCaseData(runCase).SetName(name);

	sealed class CommentDataTemplate() : DataTemplate(CreateLayout)
	{
		static VerticalStackLayout CreateLayout() => new()
		{
			new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)
		};
	}

	sealed class CommentLambdaDataTemplate() : DataTemplate(static () => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text));

	sealed class NestedContentPersonPage : ContentPage
	{
		public NestedContentPersonPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new ScrollView { Content = new VerticalStackLayout { Children = { new Border { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) } } } };
		}
	}

	sealed class ContentFirstPersonView : ContentView
	{
		public ContentFirstPersonView(PersonViewModel viewModel)
		{
			Content = new Grid { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			Padding = 12;
			this.BindingContext = viewModel;
		}
	}

	abstract class BaseContentPage<TViewModel> : ContentPage where TViewModel : class
	{
		protected BaseContentPage(TViewModel viewModel, string pageTitle)
		{
			base.BindingContext = viewModel;
			Title = pageTitle;
		}
	}

	sealed class DerivedPersonPage : BaseContentPage<PersonViewModel>
	{
		public DerivedPersonPage(PersonViewModel personViewModel) : base(personViewModel, "People")
		{
			ToolbarItems.Add(new ToolbarItem().Text("Save"));
			Padding = 12;
			Content = new RefreshView().BindCommand(static (CompanyViewModel vm) => vm.SaveCommand);
		}
	}

	sealed class ThisBindPersonPage : ContentPage
	{
		public ThisBindPersonPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Bind(TitleProperty, static (CompanyViewModel vm) => vm.Name);
		}
	}

	sealed class SetupCallPersonPage : ContentPage
	{
		public SetupCallPersonPage(PersonViewModel viewModel, Action<ContentPage> setUp)
		{
			BindingContext = viewModel;
			setUp(this);
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	sealed class ContentFirstSetupCallPage : ContentPage
	{
		public ContentFirstSetupCallPage(PersonViewModel viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
			Shell.SetNavBarIsVisible(this, false);
			BindingContext = viewModel;
		}
	}

	sealed class Analytics
	{
		public int Count { get; private set; }

		public void Track() => Count++;
	}

	sealed class TrackingOverridePage : ContentPage
	{
		readonly Analytics analytics = new();

		public TrackingOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			analytics.Track();
		}
	}

	sealed class LoggingOverridePage : ContentPage
	{
		public LoggingOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			System.Diagnostics.Debug.WriteLine("Changed");
		}
	}

	abstract class AutoPropertyBasePage : ContentPage
	{
		protected AutoPropertyBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Header = "Home";
		}

		public string Header { get; set; } = string.Empty;
	}

	sealed class AutoPropertyDerivedPage : AutoPropertyBasePage
	{
		public AutoPropertyDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class TitlePropertyBasePage : ContentPage
	{
		protected TitlePropertyBasePage(object? viewModel = null)
		{
			BindingContext = viewModel;
			Header = "Home";
		}

		public string Header
		{
			get => Title;
			set
			{
				Title = value;
				OnPropertyChanged();
			}
		}
	}

	sealed class TitlePropertyDerivedPage : TitlePropertyBasePage
	{
		public TitlePropertyDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

	abstract class PropertyChangedBasePage : ContentPage
	{
		protected PropertyChangedBasePage(object? viewModel = null) => BindingContext = viewModel;

		protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			base.OnPropertyChanged(propertyName);
		}
	}

	sealed class PropertyChangedDerivedPage : PropertyChangedBasePage
	{
		public PropertyChangedDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name) };
		}
	}

#pragma warning restore MCTM001, MCTM002

	static readonly Func<Func<object>, BindableObject>[] controlsWhoseTemplateHasNoContext =
	[
		static loadTemplate => new ContentPage { AutomationId = "Control", BindingContext = new PersonViewModel() }.ControlTemplate(loadTemplate),
		static loadTemplate => new RadioButton { AutomationId = "Control", BindingContext = new PersonViewModel() }.ControlTemplate(loadTemplate),
		static loadTemplate => new ContentPage { BindingContext = new PersonViewModel(), Content = new RadioButton { AutomationId = "Control" }.ControlTemplate(loadTemplate) }
	];

	[TestCaseSource(nameof(controlsWhoseTemplateHasNoContext))]
	public void ControlTemplateOfPageOrRadioButton_BindsOnlyToTheTemplatedParent(Func<Func<object>, BindableObject> createControl)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, BindingBase.Create(static (Element control) => control.AutomationId, source: RelativeBindingSource.TemplatedParent));

		// Act
		createControl(() => label);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.BindingContext, Is.Null);
			Assert.That(label.Text, Is.EqualTo("Control"));
		}
	}

	[Test]
	public void InvokeThatSetsTheContext_LabelEndsWithTheMatchingContext()
	{
		// Arrange
		var person = new PersonViewModel();
		var company = new CompanyViewModel();

		// Act
		var label = new Label { BindingContext = person }
			.Invoke(label => label.BindingContext = company)
			.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);

		// Assert
		Assert.That(label.Text, Is.EqualTo(company.Name));
	}

	[Test]
	public void ChildBindingContextBinding_LabelContextIsTheBindingResult()
	{
		// Arrange
		var person = new PersonViewModel { Employer = new CompanyViewModel { Name = "Ada" } };

		// Act
		_ = new ContentPage
		{
			BindingContext = person,
			Content = new Label()
				.Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Employer)
				.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
				.Assign(out Label label)
		};

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.BindingContext, Is.TypeOf<CompanyViewModel>());
			Assert.That(label.Text, Is.EqualTo("Ada"));
		});
	}

	[Test]
	public void CustomViewThatSetsItsOwnContext_KeepsItsOwnContextInsideThePage()
	{
		// Arrange
		var person = new PersonViewModel();

		// Act
		var page = new PageWithCompanyCard(person);

		// Assert
		Assert.That(page.Card.BindingContext, Is.TypeOf<CompanyViewModel>());
	}

	[Test]
	public void OverrideThatReplacesTheContentContext_ThrowsBecauseTheLabelFirstInheritsThePageContext()
	{
		// Arrange
		var person = new PersonViewModel();

		// Act & Assert
		Assert.That(() => new PageThatReplacesContentContext(person), Throws.InvalidOperationException);
	}

	[Test]
	public void ContentReplacedBeforeContextIsSet_FirstLabelNeverGetsThePageContext()
	{
		// Arrange
		var person = new PersonViewModel();

		// Act
		var page = new PageThatReplacesContentFirst(person);

		// Assert
		Assert.That(page.FirstLabel.BindingContext, Is.Null);
	}

	[Test]
	public void ChildGivenItsContextBetweenContentAndPageContext_KeepsItsOwnContext()
	{
		// Arrange
		var person = new PersonViewModel();
		var company = new CompanyViewModel();

		// Act
		var page = new PageThatSetsChildContextFirst(person, company);

		// Assert
		Assert.That(page.Label.BindingContext, Is.SameAs(company));
	}

	[Test]
	public void LocalAliasSetsTheContext_LabelEndsWithTheAliasContext()
	{
		// Arrange
		var person = new PersonViewModel();
		var company = new CompanyViewModel();

		// Act
		var label = new Label { BindingContext = person };
		var alias = label;
		alias.BindingContext = company;
		label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);

		// Assert
		Assert.That(label.BindingContext, Is.SameAs(company));
	}

	// Correct code that MCTM001 must not report.
	static IEnumerable<TestCaseData> ReplacedContextCases()
	{
		yield return ReplacedContextCase("PageOverrideCallsALocator", static () => new LocatorOverridePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PageOverrideCallsItsOwnMethodThatSetsTheContext", static () => new OwnMethodOverridePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PageOverrideCallsAnExtensionMethodOfTheApp", static () => new ExtensionOverridePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PageSubscribesToBindingContextChanged", static () => new SubscribingPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("AppViewOverrideReplacesItsOwnContext", static () => new CompanyLabel { BindingContext = new PersonViewModel() }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
		yield return ReplacedContextCase("ParentViewOverrideReplacesItsContext", static () =>
		{
			_ = new AttachingCard { BindingContext = new PersonViewModel(), Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			return label;
		});
		yield return ReplacedContextCase("AppViewConstructorCallsALocator", static () =>
		{
			_ = new ContentPage { BindingContext = new PersonViewModel(), Content = new ConstructorAttachingCard { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) } };
			return label;
		});
		yield return ReplacedContextCase("AppViewConstructorSetsALocatorProperty", static () =>
		{
			_ = new ContentPage { BindingContext = new PersonViewModel(), Content = new ConstructorAutoWiringCard { Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) } };
			return label;
		});
		yield return ReplacedContextCase("BasePageOverrideCallsALocator", static () => new LocatorOverrideDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageOwnPropertySetterCallsALocator", static () => new AttachingPropertyDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageSetsAPropertyThatHidesTheContext", static () =>
		{
			var page = new HidingPropertyDerivedPage(new PersonViewModel());
			((ContentPage)page).BindingContext = new CompanyViewModel();
			return page.Label;
		});
		yield return ReplacedContextCase("BasePageReassignsTheParameter", static () => new ReassigningDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageWritesTheParameterThroughRef", static () => new RefDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageWritesTheParameterThroughOut", static () => new OutDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageWritesTheParameterInATuple", static () => new TupleDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageWritesTheParameterWhenItIsNull", static () => new NullCoalescingDerivedPage(null).Label);
		yield return ReplacedContextCase("BasePageSetsItsOwnBindableProperty", static () => new BindableSetterDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("BasePageWithImplicitConversionOfTheArgument", static () => new ConvertingDerivedPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetValueOfBindingContext", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => page.SetValue(BindableObject.BindingContextProperty, new CompanyViewModel())).Label);
		yield return ReplacedContextCase("SetValueOfOwnAttachedProperty", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => page.SetValue(ViewModelLocator.AutoWireProperty, true)).Label);
		yield return ReplacedContextCase("OwnHelper", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => ViewModelLocator.Attach(page)).Label);
		yield return ReplacedContextCase("SetupCallThenOwnHelper", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page =>
		{
			Shell.SetNavBarIsVisible(page, false);
			ViewModelLocator.Attach(page);
		}).Label);
		yield return ReplacedContextCase("AppClassNamedLikeShell", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => AppShell.SetNavBarIsVisible(page, false)).Label);
		yield return ReplacedContextCase("BindingOnTheContext", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => page.SetBinding(BindableObject.BindingContextProperty, new Binding(".", source: new CompanyViewModel()))).Label);
		yield return ReplacedContextCase("PropertyInALocal", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page =>
		{
			var property = ViewModelLocator.AutoWireProperty;
			page.SetValue(property, true);
		}).Label);
#pragma warning disable CS0618 // Obsolete in .NET MAUI 11, but apps still call it in page constructors.
		yield return ReplacedContextCase("OwnExtensionAfterOn", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page.SetUseSafeArea(page.On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>(), true).AttachLocator(page)).Label);
#pragma warning restore CS0618
		yield return ReplacedContextCase("ReadOnlyPropertyKey", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => page.SetValue(Keys.WiredPropertyKey, true)).Label);
		yield return ReplacedContextCase("LambdaReplacesTheContext", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => Shell.SetTitleView(page, new Label().Invoke(_ => page.BindingContext = new CompanyViewModel()))).Label);
		yield return ReplacedContextCase("AttachedPropertyOfAPackage", static () => new ContextReplacingSetupPage(new PersonViewModel(), static page => page.SetValue(ViewModelLocator.ViewModelProperty, new CompanyViewModel())).Label);
		yield return ReplacedContextCase("SetupCallOnPageWhoseOnPropertyChangedReplacesTheContext", static () => new PropertyChangedLocatorPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("PageOverrideOfOnPropertyChangedCallsALocator", static () => new ContextPropertyChangedLocatorPage(new PersonViewModel()).Label);

		foreach (var testCase in BasePageReplacedContextCases().Concat(PageMethodReplacedContextCases()))
		{
			yield return testCase;
		}

		foreach (var testCase in BasePageShapeReplacedContextCases().Concat(ContextChangeReplacedContextCases()))
		{
			yield return testCase;
		}
	}

	[TestCaseSource(nameof(ReplacedContextCases))]
	public void ReplacedContext_LabelEndsWithTheMatchingContext(Func<Label> createLabel)
	{
		// Act
		var label = createLabel();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.BindingContext, Is.InstanceOf<CompanyViewModel>());
			Assert.That(label.Text, Is.EqualTo(new CompanyViewModel().Name));
		});
	}

	[Test]
	public void BasePageWithParamsParameter_LabelContextIsTheArray()
	{
		// Arrange
		var person = new PersonViewModel();

		// Act
		var page = new ParamsDerivedPage(person);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Label.BindingContext, Is.EqualTo(new object[] { person }));
			Assert.That(page.Label.Text, Is.EqualTo("1"));
		});
	}

	static TestCaseData ReplacedContextCase(string name, Func<Label> createLabel) => new TestCaseData(createLabel).SetName($"ReplacedContext_{name}_LabelEndsWithTheMatchingContext");

	sealed class LocatorOverridePage : ContentPage
	{
		public LocatorOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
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

	sealed class OwnMethodOverridePage : ContentPage
	{
		public OwnMethodOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			AttachCompany();
		}

		void AttachCompany()
		{
			if (BindingContext is not CompanyViewModel)
			{
				BindingContext = new CompanyViewModel();
			}
		}
	}

	sealed class ExtensionOverridePage : ContentPage
	{
		public ExtensionOverridePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			this.UseViewModel();
		}
	}

	sealed class SubscribingPage : ContentPage
	{
		public SubscribingPage(PersonViewModel viewModel)
		{
			BindingContextChanged += (_, _) => ViewModelLocator.Attach(this);
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class CompanyLabel : Label
	{
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	sealed class AttachingCard : ContentView
	{
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	sealed class ConstructorAttachingCard : ContentView
	{
		public ConstructorAttachingCard() => ViewModelLocator.Attach(this);
	}

	sealed class ConstructorAutoWiringCard : ContentView
	{
		public ConstructorAutoWiringCard() => SetValue(ViewModelLocator.AutoWireProperty, true);
	}

	abstract class LocatorOverrideBasePage : ContentPage
	{
		protected LocatorOverrideBasePage(object? viewModel = null) => BindingContext = viewModel;

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();
			ViewModelLocator.Attach(this);
		}
	}

	sealed class LocatorOverrideDerivedPage : LocatorOverrideBasePage
	{
		public LocatorOverrideDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class AttachingPropertyBasePage : ContentPage
	{
		protected AttachingPropertyBasePage(object? viewModel = null)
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

	sealed class AttachingPropertyDerivedPage : AttachingPropertyBasePage
	{
		public AttachingPropertyDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class HidingPropertyBasePage : ContentPage
	{
		protected HidingPropertyBasePage(object? viewModel = null) => BindingContext = viewModel;

		protected new object? BindingContext { get; set; }
	}

	sealed class HidingPropertyDerivedPage : HidingPropertyBasePage
	{
		public HidingPropertyDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class ReassigningBasePage : ContentPage
	{
		protected ReassigningBasePage(object? viewModel = null)
		{
			viewModel = ViewModelLocator.Resolve(viewModel);
			BindingContext = viewModel;
		}
	}

	sealed class ReassigningDerivedPage : ReassigningBasePage
	{
		public ReassigningDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class RefBasePage : ContentPage
	{
		protected RefBasePage(object? viewModel = null)
		{
			ViewModelLocator.Replace(ref viewModel);
			BindingContext = viewModel;
		}
	}

	sealed class RefDerivedPage : RefBasePage
	{
		public RefDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class OutBasePage : ContentPage
	{
		protected OutBasePage(object? viewModel = null)
		{
			ViewModelLocator.Create(out viewModel);
			BindingContext = viewModel;
		}
	}

	sealed class OutDerivedPage : OutBasePage
	{
		public OutDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class TupleBasePage : ContentPage
	{
		protected TupleBasePage(object? viewModel = null)
		{
			(viewModel, Title) = (new CompanyViewModel(), "Home");
			BindingContext = viewModel;
		}
	}

	sealed class TupleDerivedPage : TupleBasePage
	{
		public TupleDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class NullCoalescingBasePage : ContentPage
	{
		protected NullCoalescingBasePage(object? viewModel = null)
		{
			viewModel ??= new CompanyViewModel();
			BindingContext = viewModel;
		}
	}

	sealed class NullCoalescingDerivedPage : NullCoalescingBasePage
	{
		public NullCoalescingDerivedPage(PersonViewModel? viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class BindableSetterBasePage : ContentPage
	{
		public static readonly BindableProperty HeaderProperty = BindableProperty.Create(nameof(Header), typeof(string), typeof(BindableSetterBasePage), null, propertyChanged: static (view, _, _) => ViewModelLocator.Attach(view));

		protected BindableSetterBasePage(object? viewModel = null)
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

	sealed class BindableSetterDerivedPage : BindableSetterBasePage
	{
		public BindableSetterDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class CompanyWrapper : CompanyViewModel
	{
		public static implicit operator CompanyWrapper(PersonViewModel person) => new();
	}

	abstract class ConvertingBasePage : ContentPage
	{
		protected ConvertingBasePage(CompanyWrapper viewModel) => BindingContext = viewModel;
	}

	sealed class ConvertingDerivedPage : ConvertingBasePage
	{
		public ConvertingDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	abstract class ParamsBasePage : ContentPage
	{
		protected ParamsBasePage(params object[] viewModels) => BindingContext = viewModels;
	}

	sealed class ParamsDerivedPage : ParamsBasePage
	{
		public ParamsDerivedPage(PersonViewModel viewModel) : base(viewModel)
		{
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (object[] viewModels) => viewModels.LongLength).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ContextReplacingSetupPage : ContentPage
	{
		public ContextReplacingSetupPage(PersonViewModel viewModel, Action<ContentPage> setUp)
		{
			BindingContext = viewModel;
			setUp(this);
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class PropertyChangedLocatorPage : ContentPage
	{
		public PropertyChangedLocatorPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Shell.SetNavBarIsVisible(this, false);
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			base.OnPropertyChanged(propertyName);

			// The base constructor raises this too, before a new context can be applied.
			if (propertyName == Shell.NavBarIsVisibleProperty.PropertyName)
			{
				ViewModelLocator.Attach(this);
			}
		}
	}

	sealed class ContextPropertyChangedLocatorPage : ContentPage
	{
		public ContextPropertyChangedLocatorPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new VerticalStackLayout { new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label) };
			Label = label;
		}

		public Label Label { get; }

		protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			base.OnPropertyChanged(propertyName);
			if (propertyName == nameof(BindingContext))
			{
				ViewModelLocator.Attach(this);
			}
		}
	}

	static class AppShell
	{
		public static void SetNavBarIsVisible(BindableObject page, bool isVisible) => ViewModelLocator.Attach(page);
	}

	static class Keys
	{
		public static readonly BindablePropertyKey WiredPropertyKey = BindableProperty.CreateAttachedReadOnly("Wired", typeof(bool), typeof(Keys), false, propertyChanged: static (view, _, _) => ViewModelLocator.Attach(view));
	}

	internal static class ViewModelLocator
	{
		public static readonly BindableProperty AutoWireProperty = BindableProperty.CreateAttached("AutoWire", typeof(bool), typeof(ViewModelLocator), false, propertyChanged: static (view, _, _) => Attach(view));

		public static readonly BindableProperty ViewModelProperty = BindableProperty.CreateAttached("ViewModel", typeof(object), typeof(ViewModelLocator), null, propertyChanged: static (view, _, newValue) => view.BindingContext = newValue);

		public static void SetAutoWire(BindableObject view, bool value) => view.SetValue(AutoWireProperty, value);

		public static void Attach(BindableObject view)
		{
			// Without the check, attaching from a BindingContext change would recurse forever.
			if (view.BindingContext is not CompanyViewModel)
			{
				view.BindingContext = new CompanyViewModel();
			}
		}

		public static object Resolve(object? viewModel) => new CompanyViewModel();

		public static void Replace(ref object? viewModel) => viewModel = new CompanyViewModel();

		public static void Create(out object? viewModel) => viewModel = new CompanyViewModel();
	}

	sealed class CompanyCard : ContentView
	{
		public CompanyCard() => BindingContext = new CompanyViewModel();
	}

	sealed class PageWithCompanyCard : ContentPage
	{
		public PageWithCompanyCard(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new CompanyCard().Bind(IsVisibleProperty, static (CompanyViewModel vm) => vm.IsListed).Assign(out CompanyCard card);
			Card = card;
		}

		public CompanyCard Card { get; }
	}

	sealed class PageThatReplacesContentContext : ContentPage
	{
		public PageThatReplacesContentContext(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
			BindingContext = viewModel;
		}

		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();

			if (Content is not null)
			{
				Content.BindingContext = new CompanyViewModel();
			}
		}
	}

	sealed class PageThatReplacesContentFirst : ContentPage
	{
		public PageThatReplacesContentFirst(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label firstLabel);
			Content = new Label();
			BindingContext = viewModel;
			FirstLabel = firstLabel;
		}

		public Label FirstLabel { get; }
	}

	sealed class PageThatSetsChildContextFirst : ContentPage
	{
		public PageThatSetsChildContextFirst(PersonViewModel viewModel, CompanyViewModel company)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			label.BindingContext = company;
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	interface INamed
	{
		string Name { get; }
	}

	sealed class SealedPersonViewModel : KeptAliveViewModel
	{
		public string Name { get; set; } = string.Empty;
	}

	sealed class PersonViewModel : KeptAliveViewModel
	{
		public string Name { get; set; } = string.Empty;

		public CompanyViewModel? Employer { get; set; }

		public ICommand SaveCommand { get; } = new Command(static () => { });
	}

	class CompanyViewModel : KeptAliveViewModel
	{
		public string Name { get; set; } = "Contoso";

		public bool IsListed { get; set; } = true;

		public ICommand SaveCommand { get; } = new Command(static () => { });
	}

	sealed class StoryModel : KeptAliveViewModel;

	sealed class CommentModel : KeptAliveViewModel
	{
		public string Text { get; set; } = string.Empty;
	}
}

// An extension method of the app has to be in a top-level class.
static class AnalyzerViewModelExtensions
{
	public static T UseViewModel<T>(this T view) where T : BindableObject
	{
		TypedBindingContextAnalyzerRuntimeTests.ViewModelLocator.Attach(view);
		return view;
	}

	public static void AttachLocator(this Microsoft.Maui.Controls.IPlatformElementConfiguration<Microsoft.Maui.Controls.PlatformConfiguration.iOS, Page> configuration, Page page) => TypedBindingContextAnalyzerRuntimeTests.ViewModelLocator.Attach(page);
}