using CommunityToolkit.Maui.Markup.SourceGenerators;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// MCTM007's fix turns `Content = ...` and `Children = { ... }` into these calls, and MCTM001 must still find the same mistakes.
[TestFixture]
public class TypedBindingContextTypePlacingCallTests
{
	[TestCase("new VerticalStackLayout { Children = { LABEL } }")]
	[TestCase("new VerticalStackLayout().Children(LABEL)")]
	[TestCase("new VerticalStackLayout().Spacing(5).Children(new Button(), LABEL.Row(1)).Margin(4)")]
	[TestCase("new ScrollView().Content(new Border().Content(new Grid { RowSpacing = 1 }.Children(LABEL)))")]
	public async Task Bind_InsideParentOfPage_ReportsPageContext(string view)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = {{view.Replace("LABEL", "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)", StringComparison.Ordinal)}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("new VerticalStackLayout { BindingContext = person }.Children(new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name))")]
	[TestCase("new VerticalStackLayout { BindingContext = person }.Children(new Label { BindingContext = company }.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name))")]
	[TestCase("new VerticalStackLayout().Children(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name))")]
	[TestCase("new VerticalStackLayout().Children(new CollectionView { ItemsSource = person.Stories }.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (StoryModel m) => m.Title))))")]
	public async Task Bind_InsideParentWithMatchingContext_ReportsNothing(string view)
	{
		// Arrange
		var code = $"class Views {{ View Create(PersonViewModel person, CompanyViewModel company) => {view}; }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("new Border { Content = LIST }")]
	[TestCase("new Border().Content(LIST)")]
	public async Task Bind_ItemTemplateOfListInsideParent_ReportsItemType(string view)
	{
		// Arrange
		const string list = "new CollectionView { ItemsSource = {|#1:person.Stories|} }.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static ({|#0:CommentModel|} m) => m.Text)))";
		var code = $"class Views {{ View Create(PersonViewModel person) => {view.Replace("LIST", list, StringComparison.Ordinal)}; }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CommentModel", "StoryModel", "an item of the CollectionView's ItemsSource"));
	}

	// The call between the initializer and Children replaces the context that the children get.
	[TestCase(".Invoke(layout => layout.BindingContext = company)")]
	[TestCase(".Bind(BindableObject.BindingContextProperty, static (CompanyViewModel vm) => vm, source: company)")]
	public async Task Bind_ParentContextReplacedBeforeChildren_ReportsNothing(string replaceContext)
	{
		// Arrange
		var code = $"class Views {{ View Create(PersonViewModel person, CompanyViewModel company) => new VerticalStackLayout {{ BindingContext = person }}{replaceContext}.Children(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)); }}";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// The page is an argument of Content and Children here, and another view inside it names BindingContextProperty.
	[TestCase("new VerticalStackLayout().Children(LABEL, new Border().Padding(8).Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Stories))")]
	[TestCase("new VerticalStackLayout().Children(LABEL, new Entry().Behaviors(new TypingBehavior().Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm)))")]
	[TestCase("new ScrollView().Content(new VerticalStackLayout().Children(new Border().Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Stories), LABEL))")]
	[TestCase("new VerticalStackLayout().Children(new CollectionView().ItemTemplate(new DataTemplate(() => new Border().Bind(BindableObject.BindingContextProperty, static (StoryModel story) => story.Title))), LABEL)")]
	public async Task Bind_NextToViewThatBindsItsOwnBindingContext_ReportsPageContext(string view)
	{
		// Arrange
		var code = $$"""
			class TypingBehavior : Behavior<Entry>;
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = {{view.Replace("LABEL", "new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)", StringComparison.Ordinal)}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("new Border().Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Stories).Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name))")]
	[TestCase("new Border().Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)).Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Stories)")]
	[TestCase("new Label().Style(new Style<Label>(BindableObject.BindingContextProperty, person)).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)")]
	[TestCase("new Label().Style(new Style<Label>().Add(BindableObject.BindingContextProperty, person)).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)")]
	[TestCase("new Label().Invoke(label => label.Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Stories)).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)")]
	public async Task Bind_BindingContextSetByViewOrParent_ReportsNothing(string view)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = person;
					Content = {{view}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// The argument of a call before the Bind sets the context of its own object, so the Bind still reads the page's context.
	[TestCase("new CollectionView().ItemTemplate(new DataTemplate(() => new Border().Bind(BindableObject.BindingContextProperty, static (StoryModel story) => story.Title))).Bind(ItemsView.EmptyViewProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)")]
	[TestCase("new Entry().Behaviors(new TypingBehavior().Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm)).Bind(Entry.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)")]
	public async Task Bind_AfterCallWhoseArgumentBindsItsOwnBindingContext_ReportsPageContext(string view)
	{
		// Arrange
		var code = $$"""
			class TypingBehavior : Behavior<Entry>;
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = {{view}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[Test]
	public async Task Bind_ParentContextReplacedAfterChildren_ReportsParentContext()
	{
		// Arrange
		const string code = "class Views { View Create(PersonViewModel person, CompanyViewModel company) => new VerticalStackLayout { BindingContext = {|#1:person|} }.Children(new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name)).Invoke(layout => layout.BindingContext = company); }";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "inherited from the VerticalStackLayout"));
	}

	[Test]
	public async Task Bind_AfterGeneratedMethodOfAppControl_ReportsPageContext()
	{
		// Arrange
		var source = CreateSource("""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = new Card().Heading("a").Bind(Card.HeadingProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}

			class Card : ContentView
			{
				public static readonly BindableProperty HeadingProperty = BindableProperty.Create(nameof(Heading), typeof(string), typeof(Card));
				public string? Heading { get => (string?)GetValue(HeadingProperty); set => SetValue(HeadingProperty, value); }
			}
			""").Replace("namespace Sample;", "[assembly: GenerateMarkupExtensions(typeof(Sample.Card))]\n\nnamespace Sample;", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[TestCase("this.Model(new CompanyViewModel()); Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);")]
	[TestCase("this.Model(new CompanyViewModel()).Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));")]
	[TestCase("this.Model(new CompanyViewModel()).Bind(TitleProperty, static (CompanyViewModel vm) => vm.Name);")]
	public async Task Bind_AfterGeneratedMethodWhosePropertySetsTheContext_ReportsNothing(string statements)
	{
		// Arrange
		var source = CreatePageWithGeneratedMethod(
			"BindingContext = person; " + statements,
			"propertyChanged: static (page, _, model) => page.BindingContext = model");

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task Bind_AfterGeneratedMethodOfBasePageWhosePropertySetsTheContext_ReportsNothing()
	{
		// Arrange
		var source = CreateSource("""
			class HomePage : PersonPage
			{
				public HomePage(PersonViewModel person) : base(person)
				{
					Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
				}
			}

			""") + CreatePageMembers("BindingContext = person; this.Model(new CompanyViewModel());", "propertyChanged: static (page, _, _) => ViewModelLocator.Attach(page)") + TypedBindingContextTypePageSetupTests.Locator;

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(OptIn(source), typeof(GenerateMarkupExtensionsGenerator));
	}

	[Test]
	public async Task Bind_AfterGeneratedMethodWhosePropertySetsTheTitle_ReportsPageContext()
	{
		// Arrange
		var source = CreatePageWithGeneratedMethod(
			"BindingContext = {|#1:person|}; this.Model(new CompanyViewModel()); Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);",
			"propertyChanged: static (page, _, model) => ((PersonPage)page).Title = ((CompanyViewModel)model).Name");

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	// Following the callback of each nested FolderView again would never end.
	[TestCase("Content = new FolderView().Bind(FolderProperty, static (Folder folder) => folder.Child, source: Folder);")]
	[TestCase("Content = new FolderView().Set(FolderProperty, Folder?.Child);")]
	[TestCase("Content = new FolderView().Folder(Folder?.Child);")]
	public async Task Bind_ControlWhosePropertyChangedCallbackNestsAnotherOfItself_ReportsPageContext(string showChild)
	{
		// Arrange
		var code =
			$$"""
			class Folder
			{
				public Folder? Child { get; set; }
			}

			class FolderView : ContentView
			{
				public static readonly BindableProperty FolderProperty = BindableProperty.Create(nameof(Folder), typeof(Folder), typeof(FolderView), propertyChanged: static (view, _, _) => ((FolderView)view).ShowChild());

				public Folder? Folder
				{
					get => (Folder?)GetValue(FolderProperty);
					set => SetValue(FolderProperty, value);
				}

				void ShowChild()
				{
					if (Folder?.Child is not null)
					{
						{{showChild}}
					}
				}
			}

			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = new FolderView().Bind(FolderView.FolderProperty, static ({|#0:Folder|} folder) => folder.Child);
				}
			}
			""";
		var source = CreateSource(code).Replace("namespace Sample;", "[assembly: GenerateMarkupExtensions(typeof(Sample.FolderView))]\n\nnamespace Sample;", StringComparison.Ordinal);

		// Act & Assert
		await VerifyAnalyzerWithGeneratorAsync(source, typeof(GenerateMarkupExtensionsGenerator), CreateExpectedDiagnostic("Folder", "PersonViewModel", "set in the PersonPage constructor"));
	}

	[Test]
	public async Task Bind_InsideContentMethodOfTheApp_ReportsNothing()
	{
		// Arrange
		const string code = """
			static class AppExtensions
			{
				public static Border Content(this Border border, View view)
				{
					border.Content = new ContentView { BindingContext = new CompanyViewModel(), Content = view };
					return border;
				}
			}

			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = person;
					Content = new Border { BindingContext = person }.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ItemTemplateOfListPassedToMethodOfTheApp_ReportsNothing()
	{
		// Arrange
		const string code = """
			class Views
			{
				View ShowComments(PersonViewModel person, CommentModel[] comments)
				{
					return Fill(new CollectionView { ItemsSource = person.Stories }.ItemTemplate(new DataTemplate(() => new Label().Bind(Label.TextProperty, static (CommentModel m) => m.Text))));

					View Fill(CollectionView list)
					{
						list.ItemsSource = comments;
						return list;
					}
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// The constraint of TNode names TNode itself, so following it without a check never ends.
	[Test]
	public async Task Bind_PagePassesATreeWhoseTypeParameterNamesItself_ReportsPageContext()
	{
		// Arrange
		const string code = """
			abstract class TreeNode<TNode> : List<TNode>
				where TNode : TreeNode<TNode>;

			class Folder : TreeNode<Folder>;

			static class TreeExtensions
			{
				public static int CountAll<TNode>(this TNode node)
					where TNode : TreeNode<TNode>
				{
					var count = 1;
					foreach (var child in node)
					{
						count += CountAll(child);
					}

					return count;
				}
			}

			class FoldersPage : ContentPage
			{
				readonly Folder folder = [];

				public FoldersPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Title = $"{TreeExtensions.CountAll(folder)} folders";
					Content = new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the FoldersPage constructor"));
	}

	// `Content = ...` isn't followed to a ContentPresenter or a RadioButton, so `.Content(...)` isn't either.
	[TestCase("new ContentPresenter { Content = LABEL }")]
	[TestCase("new ContentPresenter().Content(LABEL)")]
	[TestCase("new RadioButton { Content = LABEL }")]
	[TestCase("new RadioButton().Content(LABEL)")]
	public async Task Bind_InsideContentPresenterOrRadioButton_ReportsNothing(string view)
	{
		// Arrange
		var code = $$"""
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = person;
					Content = {{view.Replace("LABEL", "new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)", StringComparison.Ordinal)}};
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// OnColor is named like a method that handles an event, such as OnClicked, and Switch has no such event
	[Test]
	public async Task Bind_PageWithSwitchOnColor_ReportsTheWrongContextType()
	{
		// Arrange
		const string code = """
			class PersonPage : ContentPage
			{
				public PersonPage(PersonViewModel person)
				{
					BindingContext = {|#1:person|};
					Content = new VerticalStackLayout().Children(
						new Switch().OnColor(Microsoft.Maui.Graphics.Colors.Green),
						new Label().Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name));
				}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set in the PersonPage constructor"));
	}

	static string CreatePageWithGeneratedMethod(string constructorStatements, string propertyChangedArgument)
		=> OptIn(CreateSource(CreatePageMembers(constructorStatements, propertyChangedArgument)));

	static string CreatePageMembers(string constructorStatements, string propertyChangedArgument)
		=> $$"""
			class PersonPage : ContentPage
			{
				public static readonly BindableProperty ModelProperty = BindableProperty.Create(nameof(Model), typeof(CompanyViewModel), typeof(PersonPage), {{propertyChangedArgument}});

				public PersonPage(PersonViewModel person)
				{
					{{constructorStatements}}
				}

				public CompanyViewModel? Model
				{
					get => (CompanyViewModel?)GetValue(ModelProperty);
					set => SetValue(ModelProperty, value);
				}
			}
			""";

	static string OptIn(string source)
		=> source.Replace("namespace Sample;", "[assembly: GenerateMarkupExtensions(typeof(Sample.PersonPage))]\n\nnamespace Sample;", StringComparison.Ordinal);
}