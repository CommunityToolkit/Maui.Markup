using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>
/// Runs the code of the MCTM001 and MCTM002 analyzer tests in a real .NET MAUI object tree, to check the analyzer's claims:
/// each binding it reports throws at run time, and where it stays silent because the BindingContext is replaced, the binding ends up with a context of its type.
/// </summary>
[TestFixture]
class TypedBindingContextAnalyzerRuntimeTests : BaseMarkupTestFixture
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

#pragma warning restore MCTM001, MCTM002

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

	sealed class SealedPersonViewModel
	{
		public string Name { get; set; } = string.Empty;
	}

	sealed class PersonViewModel
	{
		public string Name { get; set; } = string.Empty;

		public CompanyViewModel? Employer { get; set; }

		public ICommand SaveCommand { get; } = new Command(static () => { });
	}

	sealed class CompanyViewModel
	{
		public string Name { get; set; } = "Contoso";

		public bool IsListed { get; set; } = true;

		public ICommand SaveCommand { get; } = new Command(static () => { });
	}

	sealed class StoryModel;

	sealed class CommentModel
	{
		public string Text { get; set; } = string.Empty;
	}
}