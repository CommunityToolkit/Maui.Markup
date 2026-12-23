using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

/// <summary>The cases that call Markup's methods on the page or layout itself, in its constructor.</summary>
partial class TypedBindingContextAnalyzerRuntimeTests
{
	static IEnumerable<TestCaseData> PageMethodPositiveCases()
	{
		yield return Case("ContentMethodAfterTheContext", static () => _ = new ContentMethodAfterTheContextView(new PersonViewModel()));
		yield return Case("ContentMethodBeforeTheContext", static () => _ = new ContentMethodBeforeTheContextView(new PersonViewModel()));
		yield return Case("ContentMethodInALongerChain", static () => _ = new ContentMethodInALongerChainView(new PersonViewModel()));
		yield return Case("SetOfAMauiPropertyOnThePage", static () => _ = new SetOfAMauiPropertyOnThePageView(new PersonViewModel()));
		yield return Case("ChildrenMethodAfterTheContext", static () => _ = new ChildrenMethodAfterTheContextView(new PersonViewModel()));
		yield return Case("ChildrenMethodBeforeTheContext", static () => _ = new ChildrenMethodBeforeTheContextView(new PersonViewModel()));
	}

	static IEnumerable<TestCaseData> PageMethodReplacedContextCases()
	{
		yield return ReplacedContextCase("SetOfALocatorPropertyOnThePage", static () => new SetOfALocatorPropertyOnThePagePage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetOfALocatorPropertyThenContentMethod", static () => new SetOfALocatorPropertyThenContentMethodPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("OwnHelperThenContentMethod", static () => new OwnHelperThenContentMethodPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("InvokeThenContentMethod", static () => new InvokeThenContentMethodPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetOfALocatorPropertyOnTheLabel", static () => new SetOfALocatorPropertyOnTheLabelPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetOfALocatorPropertyOnTheParent", static () => new SetOfALocatorPropertyOnTheParentPage(new PersonViewModel()).Label);
		yield return ReplacedContextCase("SetOfALocatorPropertyBeforePlacing", static () => new SetOfALocatorPropertyBeforePlacingPage(new PersonViewModel()).Label);
	}

	static IEnumerable<TestCaseData> ReplacedContentCases()
	{
		yield return new TestCaseData((Func<Label>)(static () => new ContentMethodReplacesTheContentPage(new PersonViewModel()).Label)).SetName("ReplacedContent_ContentMethodReplacesTheContent_LabelNeverGetsTheContext");
		yield return new TestCaseData((Func<Label>)(static () => new SetReplacesTheContentPage(new PersonViewModel()).Label)).SetName("ReplacedContent_SetReplacesTheContent_LabelNeverGetsTheContext");
		yield return new TestCaseData((Func<Label>)(static () => new SecondContentMethodReplacesTheContentPage(new PersonViewModel()).Label)).SetName("ReplacedContent_SecondContentMethodReplacesTheContent_LabelNeverGetsTheContext");
		yield return new TestCaseData((Func<Label>)(static () => new SecondContentMethodInTheSameChainPage(new PersonViewModel()).Label)).SetName("ReplacedContent_SecondContentMethodInTheSameChain_LabelNeverGetsTheContext");
	}

	[TestCaseSource(nameof(ReplacedContentCases))]
	public void ReplacedContent_LabelNeverGetsTheContext(Func<Label> createLabel)
	{
		// Act
		var label = createLabel();

		// Assert
		Assert.That(label.BindingContext, Is.Null);
	}

	// Deliberate mistakes, which throw at run time.
#pragma warning disable MCTM001
	sealed class ContentMethodAfterTheContextView : ContentPage
	{
		public ContentMethodAfterTheContextView(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
		}
	}

	sealed class ContentMethodBeforeTheContextView : ContentPage
	{
		public ContentMethodBeforeTheContextView(PersonViewModel viewModel)
		{
			this.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
			BindingContext = viewModel;
		}
	}

	sealed class ContentMethodInALongerChainView : ContentPage
	{
		public ContentMethodInALongerChainView(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Padding(12).Content(new VerticalStackLayout().Children(new Button(), new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name)));
		}
	}

	sealed class SetOfAMauiPropertyOnThePageView : ContentPage
	{
		public SetOfAMauiPropertyOnThePageView(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Set(Shell.NavBarIsVisibleProperty, false);
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);
		}
	}

	sealed class ChildrenMethodAfterTheContextView : VerticalStackLayout
	{
		public ChildrenMethodAfterTheContextView(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Children(new Button(), new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
		}
	}

	sealed class ChildrenMethodBeforeTheContextView : VerticalStackLayout
	{
		public ChildrenMethodBeforeTheContextView(PersonViewModel viewModel)
		{
			this.Children(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name));
			this.Children(new Button());
			BindingContext = viewModel;
		}
	}
#pragma warning restore MCTM001

	sealed class SetOfALocatorPropertyOnThePagePage : ContentPage
	{
		public SetOfALocatorPropertyOnThePagePage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Set(ViewModelLocator.AutoWireProperty, true);
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetOfALocatorPropertyThenContentMethodPage : ContentPage
	{
		public SetOfALocatorPropertyThenContentMethodPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Set(ViewModelLocator.AutoWireProperty, true).Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label));
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class OwnHelperThenContentMethodPage : ContentPage
	{
		public OwnHelperThenContentMethodPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			ViewModelLocator.Attach(this);
			this.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label));
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class InvokeThenContentMethodPage : ContentPage
	{
		public InvokeThenContentMethodPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			this.Invoke(static page => page.BindingContext = new CompanyViewModel()).Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label));
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetOfALocatorPropertyOnTheLabelPage : ContentPage
	{
		public SetOfALocatorPropertyOnTheLabelPage(PersonViewModel viewModel)
		{
			Content = new Label { BindingContext = viewModel }.Set(ViewModelLocator.AutoWireProperty, true).Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetOfALocatorPropertyOnTheParentPage : ContentPage
	{
		public SetOfALocatorPropertyOnTheParentPage(PersonViewModel viewModel)
		{
			Content = new Border { BindingContext = viewModel }.Set(ViewModelLocator.AutoWireProperty, true).Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label));
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetOfALocatorPropertyBeforePlacingPage : ContentPage
	{
		public SetOfALocatorPropertyBeforePlacingPage(PersonViewModel viewModel)
		{
			BindingContext = viewModel;
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Set(ViewModelLocator.AutoWireProperty, true).Assign(out Label label);
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class ContentMethodReplacesTheContentPage : ContentPage
	{
		public ContentMethodReplacesTheContentPage(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			this.Content(new Label());
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SetReplacesTheContentPage : ContentPage
	{
		public SetReplacesTheContentPage(PersonViewModel viewModel)
		{
			Content = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label);
			this.Set(ContentProperty, new Label());
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SecondContentMethodReplacesTheContentPage : ContentPage
	{
		public SecondContentMethodReplacesTheContentPage(PersonViewModel viewModel)
		{
			this.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label));
			this.Content(new Label());
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}

	sealed class SecondContentMethodInTheSameChainPage : ContentPage
	{
		public SecondContentMethodInTheSameChainPage(PersonViewModel viewModel)
		{
			this.Content(new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name).Assign(out Label label)).Content(new Label());
			BindingContext = viewModel;
			Label = label;
		}

		public Label Label { get; }
	}
}