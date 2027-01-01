using System.Globalization;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingContextTypeAnalyzerTests
{
	[Test]
	public void DiagnosticId_IsMCTM001()
	{
		// Act
		var diagnosticId = TypedBindingContextTypeAnalyzer.DiagnosticId;

		// Assert
		Assert.That(diagnosticId, Is.EqualTo("MCTM001"));
	}

	[Test]
	public async Task Bind_ObjectInitializerSetsUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Text("Name")
					.FontSize(12)
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_AfterLightAndDarkColorsWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.TextColor(light: Microsoft.Maui.Graphics.Colors.Black, dark: Microsoft.Maui.Graphics.Colors.White)
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_ExplicitTypeArgumentsWithUnrelatedBindingContext_ReportsErrorOnTypeArgument()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind<Label, {|#0:CompanyViewModel|}, string>(Label.TextProperty, vm => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_DefaultPropertyWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_DefaultPropertyWithConvertAndUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(static ({|#0:CompanyViewModel|} vm) => vm.Name, convert: static (string? name) => name + "!");
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_HandlersOverloadWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name + "!", [(static vm => vm, nameof(CompanyViewModel.Name))]);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task BindSwipeGesture_ObjectInitializerSetsUnrelatedBindingContext_ReportsErrorForCommandAndParameter()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person) => new Label { BindingContext = {|#2:person|} }
					.BindSwipeGesture(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!, [(static vm => vm, nameof(CompanyViewModel.SaveCommand))], parameterGetter: static ({|#1:CompanyViewModel|} vm) => vm.Name, parameterHandlers: [(static vm => vm, nameof(CompanyViewModel.Name))], direction: Microsoft.Maui.SwipeDirection.Left);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code),
			Diagnostic().WithLocation(0).WithLocation(2).WithArguments("BindSwipeGesture getter", "CompanyViewModel", "PersonViewModel", "set on this Label", "source", AdviseAncestorBindingContext("CompanyViewModel")),
			Diagnostic().WithLocation(1).WithLocation(2).WithArguments("BindSwipeGesture parameterGetter", "CompanyViewModel", "PersonViewModel", "set on this Label", "parameterSource", AdviseAncestorBindingContext("CompanyViewModel")));
	}

	[Test]
	public async Task Bind_LocalInLocalFunctionWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person)
				{
					return Build();

					View Build()
					{
						var label = new Label { BindingContext = {|#1:person|} };
						label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
						return label;
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on 'label'"));
	}

	[Test]
	public async Task Bind_LocalInTemplateLambdaInLocalFunctionWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				DataTemplate Create(PersonViewModel person)
				{
					return Build();

					DataTemplate Build() => new DataTemplate(() =>
					{
						var label = new Label { BindingContext = {|#1:person|} };
						label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
						return label;
					});
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on 'label'"));
	}

	[Test]
	public async Task Bind_ObjectInitializerReplacesContextSetInConstructor_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class SelfCard : Label
			{
				public SelfCard()
				{
					BindingContext = new CompanyViewModel();
				}
			}

			class Views
			{
				View Create(PersonViewModel person) => new SelfCard { BindingContext = {|#1:person|} }.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this SelfCard"));
	}

	[Test]
	public async Task Bind_LocalDeclaredWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person)
				{
					var label = new Label { BindingContext = {|#1:person|} };
					label.Text = "Name";
					label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on 'label'"));
	}

	[Test]
	public async Task Bind_ChildContextSetAfterBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views : ContentPage
			{
				readonly Grid detailsGrid;

				public Views(PersonViewModel person, CompanyViewModel company)
				{
					Content = new Grid
					{
						Children = { new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name) }
					}.Assign(out detailsGrid);
					BindingContext = {|#1:person|};
					detailsGrid.SetValue(BindableObject.BindingContextProperty, company);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the Views constructor"));
	}

	[Test]
	public async Task Bind_LocalAssignedUnrelatedBindingContextBeforeBind_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person)
				{
					var label = new Label();
					label.BindingContext = {|#1:person|};
					label.TextColor(Microsoft.Maui.Graphics.Colors.Red);
					label.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on 'label'"));
	}

	[Test]
	public async Task Bind_ConstructorSetsUnrelatedBindingContextAndBuildsContent_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};

					Content = new ScrollView
					{
						Content = new VerticalStackLayout
						{
							Children =
							{
								new Border
								{
									Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)
								}
							}
						}
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[Test]
	public async Task Bind_ConstructorBuildsContentBeforeSettingUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class PersonView : ContentView
			{
				public PersonView(PersonViewModel viewModel)
				{
					Content = new Grid
					{
						new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)
					};

					Padding = 12;

					this.BindingContext = {|#1:viewModel|};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonView constructor"));
	}

	[Test]
	public async Task Bind_ThisInConstructorWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					this.Bind(TitleProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[Test]
	public async Task Bind_PageObjectInitializerWithUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Pages
			{
				Page Create(PersonViewModel person) => new ContentPage
				{
					BindingContext = {|#1:person|},
					Content = new RefreshView
					{
						Content = new HorizontalStackLayout
						{
							new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)
						}
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "inherited from the ContentPage"));
	}

	[Test]
	public async Task BindCommand_ObjectInitializerSetsUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand getter"));
	}

	[Test]
	public async Task BindCommand_ParameterGetterOfUnrelatedType_ReportsErrorOnParameterOnly()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Button Create(PersonViewModel person) => new Button { BindingContext = {|#1:person|} }
					.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Button", "BindCommand parameterGetter", "parameterSource"));
	}

	[Test]
	public async Task BindTapGesture_ObjectInitializerSetsUnrelatedBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.BindTapGesture(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label", "BindTapGesture getter"));
	}

	[Test]
	public async Task Bind_SealedBindingContextThatDoesNotImplementTheInterface_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(SealedPersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:INamed|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("INamed", "SealedPersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_ValueTypeBindingContext_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create() => new Label { BindingContext = {|#1:DateTime.Now|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "DateTime", "set on this Label"));
	}

	[Test]
	public async Task Bind_ItemTemplateOfCollectionViewWithTypedItemsSourceBinding_ReportsErrorForItemType()
	{
		// Arrange
		const string code =
			"""
			class NewsPage : ContentPage
			{
				public NewsPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;

					Content = new CollectionView()
						.ItemTemplate(new DataTemplate(() => new VerticalStackLayout
						{
							new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text)
						}))
						.Invoke(collectionView => collectionView.SelectionChanged += (sender, args) => { })
						.Bind(ItemsView.ItemsSourceProperty, {|#1:static (PersonViewModel vm) => vm.Stories|});
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}

	[Test]
	public async Task Bind_ItemTemplateOfCollectionViewWithItemsSourceInitializer_ReportsErrorForItemType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:stories|},
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}

	[Test]
	public async Task Bind_BindableLayoutItemTemplate_ReportsErrorForItemType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(StoryModel[] stories) => new ScrollView
				{
					Content = new VerticalStackLayout()
						.ItemTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text))
						.ItemsSource({|#1:stories|})
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the VerticalStackLayout's ItemsSource"));
	}

	[Test]
	public async Task Bind_ListViewViewCellTemplate_ReportsErrorForItemType()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(List<StoryModel> stories) => new ContentView
				{
					Content = new ListView
					{
						ItemsSource = {|#1:stories|},
						ItemTemplate = new DataTemplate(() => new ViewCell
						{
							View = new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} comment) => comment.Text)
						})
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the ListView's ItemsSource"));
	}

	[Test]
	public async Task Bind_UnrelatedBindingContextUnderTurkishCulture_ReportsInvariantMessage()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(SealedPersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:INamed|} vm) => vm.Name);
			}
			""";

		var originalCulture = CultureInfo.CurrentCulture;
		var originalUICulture = CultureInfo.CurrentUICulture;
		CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
		CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");

		try
		{
			// Act & Assert
			await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("INamed", "SealedPersonViewModel", "set on this Label"));
		}
		finally
		{
			CultureInfo.CurrentCulture = originalCulture;
			CultureInfo.CurrentUICulture = originalUICulture;
		}
	}
	[TestCase("PersonViewModel", "static (PersonViewModel vm) => vm.Name")]
	[TestCase("EmployeeViewModel", "static (PersonViewModel vm) => vm.Name")]
	[TestCase("PersonViewModel", "static (EmployeeViewModel vm) => vm.Name")]
	[TestCase("PersonViewModel", "static (INamed vm) => vm.Name")]
	[TestCase("INamed", "static (CompanyViewModel vm) => vm.Name")]
	[TestCase("object", "static (CompanyViewModel vm) => vm.Name")]
	[TestCase("dynamic", "static (CompanyViewModel vm) => vm.Name")]
	public async Task Bind_BindingContextThatCouldBeTheBindingType_ReportsNothing(string bindingContextType, string getter)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create({{bindingContextType}} context) => new Label { BindingContext = context }
					.Bind(Label.TextProperty, {{getter}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase("BindingContext = null")]
	[TestCase("BindingContext = default(PersonViewModel)")]
	[TestCase("BindingContext = (object)new PersonViewModel()")]
	public async Task Bind_BindingContextWithoutProvableType_ReportsNothing(string initializer)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create() => new Label { {{initializer}} }
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BindingContextThatMayBeNull_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel? person, CompanyViewModel company)
				{
					var label = new Label { BindingContext = person }
						.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
						.Assign(out Label assigned);

					assigned.BindingContext = company;
					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BindingContextKnownNotToBeNull_ReportsError()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel? person) => new Label { BindingContext = {|#1:person!|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	[Test]
	public async Task Bind_ExplicitSource_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel company) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: company)
					.BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: company);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_InvokeThatSetsTheBindingContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel company) => new Label { BindingContext = person }
					.Invoke(label => label.BindingContext = company)
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_InvokeThatCallsAMethod_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = person }
					.Invoke(label => Configure(label))
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);

				static void Configure(Label label) => label.BindingContext = new CompanyViewModel();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ChildBindingContextBinding_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Page Create(PersonViewModel person) => new ContentPage
				{
					BindingContext = person,
					Content = new Label()
						.Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => new CompanyViewModel { Name = vm.Name })
						.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ChildWithItsOwnMatchingBindingContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel, CompanyViewModel company)
				{
					BindingContext = viewModel;
					Content = new VerticalStackLayout
					{
						new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name),
						new ContentView
						{
							BindingContext = company,
							Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
						}
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BindingContextSetOnlyInBaseConstructor_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			abstract class BasePage<TViewModel> : ContentPage where TViewModel : class
			{
				protected BasePage(TViewModel viewModel) => base.BindingContext = viewModel;
			}

			class PersonPage : BasePage<PersonViewModel>
			{
				public PersonPage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ConstructorPageWithHundredMatchingBindings_ReportsNothing()
	{
		// Arrange
		var bindings = CreateHundredMatchingBindings();
		var code =
			$$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new VerticalStackLayout
					{
						{{bindings}}
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BaseContentPageWithHundredMatchingBindings_ReportsNothing()
	{
		// Arrange
		var bindings = CreateHundredMatchingBindings();
		var code =
			$$"""
			abstract class BaseContentPage<TViewModel> : ContentPage where TViewModel : class
			{
				protected BaseContentPage(TViewModel viewModel)
				{
					base.BindingContext = viewModel;
				}
			}

			sealed class PersonPage : BaseContentPage<PersonViewModel>
			{
				public PersonPage(PersonViewModel viewModel) : base(viewModel)
				{
					Content = new VerticalStackLayout
					{
						{{bindings}}
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BaseConstructorSetsUnrelatedBindingContextFromParameter_ReportsError()
	{
		// Arrange
		const string code =
			"""
			abstract class BaseContentPage<TViewModel> : ContentPage where TViewModel : class
			{
				protected BaseContentPage(TViewModel viewModel, string pageTitle)
				{
					base.BindingContext = viewModel;
					Title = pageTitle;
				}

				protected new TViewModel BindingContext => (TViewModel)base.BindingContext;
			}

			sealed class PersonPage : BaseContentPage<PersonViewModel>
			{
				public PersonPage(PersonViewModel personViewModel) : base({|#1:personViewModel|}, "People")
				{
					ToolbarItems.Add(new ToolbarItem().Text("Save"));
					Padding = 12;

					Content = new RefreshView
					{
						Content = new CollectionView()
							.Invoke(collectionView => collectionView.SelectionChanged += HandleSelectionChanged)
							.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories)
					}.BindCommand(static ({|#0:CompanyViewModel|} vm) => vm.SaveCommand!);
				}

				void HandleSelectionChanged(object? sender, SelectionChangedEventArgs e)
				{
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BaseContentPage<PersonViewModel> constructor", "BindCommand getter"));
	}

	[Test]
	public async Task Bind_BaseConstructorSetsMatchingBindingContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			abstract class BaseContentPage<TViewModel> : ContentPage where TViewModel : class
			{
				protected BaseContentPage(TViewModel viewModel, string pageTitle)
				{
					base.BindingContext = viewModel;
					Title = pageTitle;
				}
			}

			sealed class PersonPage : BaseContentPage<PersonViewModel>
			{
				public PersonPage(EmployeeViewModel employeeViewModel) : base(employeeViewModel, "People")
				{
					Content = new VerticalStackLayout
					{
						new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name),
						new Button().BindCommand(static (EmployeeViewModel vm) => vm.SaveCommand!)
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase("if (viewModel is not null) { base.BindingContext = viewModel; }", "", "")]
	[TestCase("base.BindingContext = new CompanyViewModel();", "", "")]
	[TestCase("base.BindingContext = viewModel;", "Configure(this);", "")]
	[TestCase("BindingContextChanged += (sender, args) => Reset(); base.BindingContext = viewModel;", "", "protected void Reset() => base.BindingContext = new CompanyViewModel();")]
	[TestCase("base.BindingContext = viewModel;", "", "protected override void OnBindingContextChanged() { base.OnBindingContextChanged(); if (Content is not null) { Content.BindingContext = new CompanyViewModel(); } }")]
	public async Task Bind_BaseConstructorWhereTheBindingContextIsNotCertain_ReportsNothing(string baseStatements, string derivedStatements, string baseMembers)
	{
		// Arrange
		var code =
			$$"""
			abstract class BaseContentPage : ContentPage
			{
				protected BaseContentPage(object viewModel)
				{
					{{baseStatements}}
				}

				{{baseMembers}}
			}

			sealed class PersonPage : BaseContentPage
			{
				public PersonPage(PersonViewModel personViewModel) : base(personViewModel)
				{
					{{derivedStatements}}
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}

				static void Configure(Page page) => page.BindingContext = new CompanyViewModel();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("base.BindingContext = viewModel; Title = CreateTitle();", "", TestName = "Bind_AfterHarmlessStaticMethodInTheBaseConstructor_ReportsError")]
	[TestCase("base.BindingContext = viewModel;", "Initialize();", TestName = "Bind_AfterHarmlessMethodInThePageConstructor_ReportsError")]
	public async Task Bind_AfterHarmlessMethodOfThePage_ReportsError(string baseStatements, string derivedStatements)
	{
		// Arrange
		var code =
			$$"""
			abstract class BaseContentPage : ContentPage
			{
				protected BaseContentPage(object viewModel)
				{
					{{baseStatements}}
				}

				static string CreateTitle() => "People";
			}

			sealed class PersonPage : BaseContentPage
			{
				public PersonPage(PersonViewModel personViewModel) : base({|#1:personViewModel|})
				{
					{{derivedStatements}}
					Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}

				void Initialize() => Title = "People";
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set by the BaseContentPage constructor"));
	}

	[Test]
	public async Task Bind_GenericBindingContextType_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class GenericPage<TViewModel> : ContentPage where TViewModel : class
			{
				public GenericPage(TViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase("if (viewModel is not null) { BindingContext = viewModel; }")]
	[TestCase("BindingContext = viewModel; Reset();")]
	[TestCase("BindingContext = viewModel; BindingContext = new CompanyViewModel();")]
	[TestCase("Content = new Label(); BindingContext = viewModel;")]
	[TestCase("BindingContext = viewModel; BindingContextChanged += (sender, args) => ((View)Content).BindingContext = new CompanyViewModel();")]
	public async Task Bind_ConstructorWhereTheBindingContextIsNotCertain_ReportsNothing(string statements)
	{
		// Arrange
		var code =
			$$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					{{statements}}
				}

				void Reset() => BindingContext = new CompanyViewModel();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ConstructorWhoseOverrideReplacesTheContentContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}

				protected override void OnBindingContextChanged()
				{
					base.OnBindingContextChanged();
					Content.BindingContext = new CompanyViewModel();
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("out Label label")]
	[TestCase("out var label")]
	public async Task Bind_ChildAssignedToAVariable_ReportsError(string variable)
	{
		// Arrange
		var code =
			$$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = {|#1:viewModel|};
					Content = new Label().Assign({{variable}}).Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("out Label label")]
	[TestCase("out var label")]
	public async Task Bind_ChildAssignedTheRightContextBetweenContentAndBindingContext_ReportsNothing(string variable)
	{
		// Arrange
		var code =
			$$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel, CompanyViewModel company)
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign({{variable}});
					label.BindingContext = company;
					BindingContext = viewModel;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_CustomViewThatSetsItsOwnBindingContext_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class CompanyCard : ContentView
			{
				public CompanyCard() => BindingContext = new CompanyViewModel();
			}

			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new CompanyCard().Bind(CompanyCard.IsVisibleProperty, static (CompanyViewModel vm) => vm.Name.Length > 0);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ViewInAHeaderOrAMethodCall_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					var grid = new Grid();
					grid.Add(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name), 0, 0);
					Content = new CollectionView
					{
						Header = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)
					};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemTemplateWhoseItemsMatch_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class NewsPage : ContentPage
			{
				public NewsPage(PersonViewModel viewModel)
				{
					BindingContext = viewModel;
					Content = new CollectionView()
						.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel story) => story.Title)))
						.Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase("IEnumerable stories")]
	[TestCase("IEnumerable<object> stories")]
	[TestCase("List<StoryGroup> stories")]
	public async Task Bind_ItemTemplateWithoutProvableItemType_ReportsNothing(string itemsSourceParameter)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				View Create({{itemsSourceParameter}}) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = stories,
						ItemTemplate = new DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase(".Assign(out CollectionView collectionView)")]
	[TestCase(".Assign(out var collectionView)")]
	[TestCase(".ItemsSource(new List<CommentModel>())")]
	[TestCase(".Bind(ItemsView.ItemsSourceProperty, static (PersonViewModel vm) => vm.Stories, convert: static (System.Collections.ObjectModel.ObservableCollection<StoryModel>? stories) => new List<CommentModel>())")]
	[TestCase(".Invoke(collectionView => collectionView.ItemsSource = new List<CommentModel>())")]
	public async Task Bind_ItemTemplateWhoseItemsSourceIsNotCertain_ReportsNothing(string call)
	{
		// Arrange
		var code =
			$$"""
			class NewsPage : ContentPage
			{
				public NewsPage(PersonViewModel viewModel, List<StoryModel> stories)
				{
					BindingContext = viewModel;
					Content = new CollectionView { ItemsSource = stories }
						.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)))
						{{call}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_BindableLayoutWithItemTemplateSelector_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class CommentSelector : DataTemplateSelector
			{
				protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(() => new Label());
			}

			class Views
			{
				View Create(StoryModel[] stories) => new ScrollView
				{
					Content = new VerticalStackLayout()
						.ItemTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text))
						.ItemTemplateSelector(new CommentSelector())
						.ItemsSource(stories)
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemTemplateOfCollectionViewStoredInALocal_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class NewsPage : ContentPage
			{
				public NewsPage(List<StoryModel> stories, List<CommentModel> comments)
				{
					var collectionView = new CollectionView { ItemsSource = stories }
						.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel comment) => comment.Text)));
					collectionView.ItemsSource = comments;
					Content = collectionView;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}
	[TestCase("Configure(label);")]
	[TestCase("var alias = label; alias.BindingContext = new CompanyViewModel();")]
	[TestCase("label.BindingContext = new CompanyViewModel();")]
	[TestCase("Action setContext = () => label.BindingContext = new CompanyViewModel(); setContext();")]
	public async Task Bind_LocalWhoseBindingContextMayChange_ReportsNothing(string statement)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person)
				{
					var label = new Label { BindingContext = person };
					{{statement}}
					label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					return label;
				}

				static void Configure(Label label) => label.BindingContext = new CompanyViewModel();
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_LocalThatIsNotANewObject_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				readonly Label existingLabel = new();

				Label Create(PersonViewModel person)
				{
					var label = existingLabel;
					label.BindingContext = person;
					label.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
					return label;
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ObjectBindingContextTypeArgument_ReportsNothing()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (object vm) => vm.ToString());
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	static string CreateHundredMatchingBindings()
		=> string.Join(",\n\t\t\t\t", Enumerable.Repeat("new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name)", 100));
}