using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class WrongBindingContextTypeTests : BaseMarkupTestFixture
{
	[Test]
	public void Bind_WrongTypeBindingContextAlreadySet_Throws()
	{
		// Arrange
		var label = new Label { BindingContext = new OtherViewModel() };

		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
		Assert.That(exception?.Message, Does.Contain(nameof(Label)).And.Contain(nameof(Label.Text)).And.Contain(nameof(ParentViewModel)).And.Contain(nameof(OtherViewModel)));
	}

	[Test]
	public void BindingContextAssigned_WrongTypeAfterBind_ThrowsFromAssignment()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindingContextInherited_WrongTypeFromParent_ThrowsFromParentAssignment()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var layout = new VerticalStackLayout { Children = { label } };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => layout.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindingContextAssigned_Null_DoesNotThrow()
	{
		// Arrange
		var label = new Label { BindingContext = new ParentViewModel { Name = "a" } }.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.BindingContext = null;

		// Assert
		Assert.That(label.Text, Is.Not.EqualTo("a"));
	}

	[Test]
	public void Bind_NullBindingContext_DoesNotThrow()
	{
		// Arrange
		var label = new Label();

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
	}

	[Test]
	public void BindingContextAssigned_Subclass_Binds()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.BindingContext = new ChildViewModel { Name = "child" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("child"));
	}

	[Test]
	public void BindingContextAssigned_InterfaceImplementation_Binds()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (INamed viewModel) => viewModel.Name);

		// Act
		label.BindingContext = new ParentViewModel { Name = "named" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("named"));
	}

	[Test]
	public void Bind_ExplicitSource_NeverChecksBindingContext()
	{
		// Arrange
		var label = new Label { BindingContext = new OtherViewModel() };
		var source = new ParentViewModel { Name = "explicit" };

		// Act
		label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name, source: source);
		label.BindingContext = new OtherViewModel();

		// Assert
		Assert.That(label.Text, Is.EqualTo("explicit"));
	}

	[Test]
	public void Bind_ReplacedByExplicitSource_RemovesEarlierCheck()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name, source: new ParentViewModel { Name = "explicit" });

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void Bind_SamePropertyBoundAgain_ReplacesCheckForNewType()
	{
		// Arrange
		var label = new Label()
			.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name)
			.Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act
		label.BindingContext = new OtherViewModel { Title = "other" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("other"));
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new ParentViewModel());
	}

	[Test]
	public void RemoveTypedBinding_AfterBind_StopsThrowing()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.RemoveTypedBinding(Label.TextProperty);

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void RemoveBinding_AfterBind_LeavesCheckInPlace()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.RemoveBinding(Label.TextProperty);

		// Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindCommand_WrongTypeBindingContext_Throws()
	{
		// Arrange
		var button = new Button { BindingContext = new OtherViewModel() };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => button.BindCommand(static (ParentViewModel viewModel) => viewModel.Command));
	}

	[Test]
	public void BindCommand_WrongTypeAssignedLater_Throws()
	{
		// Arrange
		var button = new Button().BindCommand(static (ParentViewModel viewModel) => viewModel.Command);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => button.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindTapGesture_WrongTypeAssignedLater_Throws()
	{
		// Arrange
		var label = new Label().BindTapGesture(static (ParentViewModel viewModel) => viewModel.Command);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindingContextAssigned_RightTypeAfterWrongTypeThrew_RecordsOutcome()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());

		// Act
		label.BindingContext = new ParentViewModel { Name = "right" };

		// Assert
		Console.WriteLine($"EVIDENCE AfterThrow: BindingContext={label.BindingContext?.GetType().Name} Text={label.Text}");
		Assert.Pass();
	}

	[Test]
	public void Bind_BindingContextProperty_DoesNotCheckOwnBindingContext()
	{
		// Arrange
		var childViewModel = new OtherViewModel { Title = "child" };
		var container = new VerticalStackLayout().Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);

		var parent = new VerticalStackLayout { Children = { container } };

		// Act
		parent.BindingContext = new ParentViewModel { Child = childViewModel };

		// Assert
		Assert.That(container.BindingContext, Is.SameAs(childViewModel));
	}

	// Evidence tests: they record what happens in realistic setups and are not pass or fail targets for the design.
	[Test]
	public void BindableLayout_ItemTemplateTypedToItemUnderParentViewModel_RecordsOutcome()
	{
		// Arrange
		var layout = new VerticalStackLayout { BindingContext = new ParentViewModel() };
		BindableLayout.SetItemTemplate(layout, new DataTemplate(() => new Label().Bind(Label.TextProperty, static (OtherViewModel item) => item.Title)));

		// Act
		var exception = Record.Exception(() => BindableLayout.SetItemsSource(layout, new[] { new OtherViewModel { Title = "one" } }));

		// Assert
		Console.WriteLine($"EVIDENCE BindableLayout: {exception?.GetType().Name ?? "no exception"} {exception?.Message}");
		Assert.Pass();
	}

	[TestCase(true)]
	[TestCase(false)]
	public void ContainerWithBoundBindingContext_ChildBoundToChildViewModel_RecordsOutcome(bool isViewModelAssignedBeforeContent)
	{
		// Arrange
		var parentViewModel = new ParentViewModel { Child = new OtherViewModel { Title = "child" } };
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var container = new ContentView { Content = label }.Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);
		var page = new ContentPage();

		// Act
		var exception = Record.Exception(() =>
		{
			if (isViewModelAssignedBeforeContent)
			{
				page.BindingContext = parentViewModel;
				page.Content = container;
			}
			else
			{
				page.Content = container;
				page.BindingContext = parentViewModel;
			}
		});

		// Assert
		Console.WriteLine($"EVIDENCE BoundContainer viewModelFirst={isViewModelAssignedBeforeContent}: {exception?.GetType().Name ?? "no exception"} {exception?.Message} Text={label.Text}");
		Assert.Pass();
	}

	static IEnumerable<TestCaseData> PageHosts()
	{
		yield return new TestCaseData(new Func<Page, Element>(static page => new NavigationPage(page) { BindingContext = new OtherViewModel() })).SetArgDisplayNames(nameof(NavigationPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new TabbedPage { BindingContext = new OtherViewModel(), Children = { page } })).SetArgDisplayNames(nameof(TabbedPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new FlyoutPage { BindingContext = new OtherViewModel(), Flyout = new ContentPage { Title = "Flyout" }, Detail = page })).SetArgDisplayNames(nameof(FlyoutPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new Window(page) { BindingContext = new OtherViewModel() })).SetArgDisplayNames(nameof(Window));
		yield return new TestCaseData(new Func<Page, Element>(static page => new Shell { BindingContext = new OtherViewModel(), Items = { new ShellContent { Content = page } } })).SetArgDisplayNames(nameof(Shell));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };

		// Act
		var host = createHost(page);

		// Assert
		Assert.That(label.BindingContext, Is.SameAs(host.BindingContext));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageUnderHostWithOtherViewModel_PageSetsViewModelLater_Binds(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };
		createHost(page);

		// Act
		page.BindingContext = new ParentViewModel { Name = "page" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("page"));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageUnderHostWithOtherViewModel_PageSetsWrongViewModel_Throws(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };
		createHost(page);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => page.BindingContext = new OtherViewModel());
	}

	[Test]
	public void PageBindsOwnProperty_HostHasOtherViewModel_DoesNotThrow()
	{
		// Arrange
		var page = new ContentPage().Bind(Page.TitleProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act & Assert
		Assert.DoesNotThrow(() => _ = new NavigationPage(page) { BindingContext = new OtherViewModel() });
	}

	[Test]
	public void Bind_PageInheritsHostViewModel_DoesNotThrow()
	{
		// Arrange
		var label = new Label();
		_ = new NavigationPage(new ContentPage { Content = label }) { BindingContext = new OtherViewModel() };

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
	}

#pragma warning disable CS0618 // Type or member is obsolete
	// Same order as MAUI's Windows ListView (CellControl.SetCell): the new cell gets the ListView as its parent, then its item.
	[Test]
	public void ListViewCell_ParentSetBeforeItem_BindsToItem()
	{
		// Arrange
		var item = new OtherViewModel { Title = "item" };
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var listView = new ListView();
		_ = new ContentPage { Content = listView, BindingContext = new ParentViewModel() };

		// Act
		cell.Parent = listView;
		BindableObject.SetInheritedBindingContext(cell, item);

		// Assert
		Assert.That(label.Text, Is.EqualTo("item"));
	}

	[Test]
	public void ListViewCell_ItemHasWrongType_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var listView = new ListView();
		_ = new ContentPage { Content = listView, BindingContext = new ParentViewModel() };
		cell.Parent = listView;

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => BindableObject.SetInheritedBindingContext(cell, new ParentViewModel()));
	}

	[Test]
	public void CellOutsideListView_InheritsWrongType_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var layout = new VerticalStackLayout { BindingContext = new ParentViewModel() };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => cell.Parent = layout);
	}
#pragma warning restore CS0618 // Type or member is obsolete

	[Test]
	public void HeaderTemplateView_EmptyStringPlaceholder_DoesNotThrow()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.DoesNotThrow(() => label.BindingContext = string.Empty);
	}

	[Test]
	public void HeaderTemplateView_DataTemplatePlaceholder_DoesNotThrow()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.DoesNotThrow(() => label.BindingContext = new DataTemplate(static () => new Label()));
	}

	[Test]
	public void BindingContextAssigned_NonEmptyString_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = "Header");
	}

	[Test]
	public void ContainerBindingContextBoundAfterAttach_ChildSeesPageViewModelFirst_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var container = new ContentView { Content = label };
		var page = new ContentPage { BindingContext = new ParentViewModel { Child = new OtherViewModel() } };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => page.Content = container);
	}

	interface INamed
	{
		string? Name { get; }
	}

	class ParentViewModel : INamed
	{
		public string? Name { get; set; }

		public OtherViewModel? Child { get; set; }

		public System.Windows.Input.ICommand Command { get; } = new Command(static () => { });
	}

	class ChildViewModel : ParentViewModel;

	class OtherViewModel
	{
		public string? Title { get; set; }
	}
}

static class Record
{
	public static Exception? Exception(Action action)
	{
		try
		{
			action();
			return null;
		}
		catch (Exception ex)
		{
			return ex;
		}
	}
}
