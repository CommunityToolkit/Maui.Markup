using System.Reflection;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Every method that sets a template, found in the DLL so that a new one is tested too
class TemplateMethodTests : BaseMarkupTestFixture
{
	static readonly Func<object> loadLabel = static () => new Label();

	static IEnumerable<TestCaseData> TemplateMethods => GetTemplateMethods()
		.Select(static method => new TestCaseData(method).SetArgDisplayNames($"{method.DeclaringType!.Name}.{method.Name}"));

	[Test]
	public void TemplateMethods_AreTheListedOnes()
	{
		// Act
		var methods = GetTemplateMethods().Select(static method => $"{method.DeclaringType!.Name}.{method.Name}");

		// Assert
		Assert.That(methods, Is.EquivalentTo(new[]
		{
			"BindableLayoutExtensions.EmptyViewTemplate",
			"BindableLayoutExtensions.ItemTemplate",
			"GroupableItemsViewExtensions.GroupFooterTemplate",
			"GroupableItemsViewExtensions.GroupHeaderTemplate",
			"IndicatorViewExtensions.IndicatorTemplate",
			"ItemsViewExtensions.EmptyViewTemplate",
			"ItemsViewExtensions.ItemTemplate",
			"MultiPageExtensions.ItemTemplate",
			"SearchHandlerExtensions.ItemTemplate",
			"ShellContentExtensions.ContentTemplate",
			"ShellExtensions.FlyoutContentTemplate",
			"ShellExtensions.FlyoutFooterTemplate",
			"ShellExtensions.FlyoutHeaderTemplate",
			"ShellExtensions.ItemTemplate",
			"ShellExtensions.MenuItemTemplate",
			"ShellExtensions.ShellItemTemplate",
			"ShellExtensions.ShellMenuItemTemplate",
			"StructuredItemsViewExtensions.FooterTemplate",
			"StructuredItemsViewExtensions.HeaderTemplate",
			"TemplatedPageExtensions.ControlTemplate",
			"TemplatedViewExtensions.ControlTemplate"
		}));
	}

	[TestCaseSource(nameof(TemplateMethods))]
	public void TemplateMethod_Lambda_SetsATemplateThatRunsIt(MethodInfo templateMethod)
	{
		// Arrange
		var control = CreateControl(templateMethod);
		var lambdaMethod = GetLambdaMethod(templateMethod);

		// Act
		var returned = lambdaMethod.MakeGenericMethod(control.GetType()).Invoke(null, [control, loadLabel]);
		var template = (ElementTemplate)control.GetValue(GetTemplateProperty(control, templateMethod));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(returned, Is.SameAs(control));
			Assert.That(template, Is.TypeOf(templateMethod.GetParameters()[1].ParameterType));
			Assert.That(template.CreateContent(), Is.TypeOf<Label>());
			Assert.That(lambdaMethod.GetCustomAttribute<OverloadResolutionPriorityAttribute>()?.Priority, Is.EqualTo(-1));
		}
	}

	[TestCaseSource(nameof(TemplateMethods))]
	public void TemplateMethod_NullLambda_ThrowsArgumentNullException(MethodInfo templateMethod)
	{
		// Arrange
		var control = CreateControl(templateMethod);
		var lambdaMethod = GetLambdaMethod(templateMethod).MakeGenericMethod(control.GetType());

		// Act & Assert
		Assert.That(() => lambdaMethod.Invoke(null, [control, null]), Throws.InnerException.TypeOf<ArgumentNullException>().With.InnerException.Property(nameof(ArgumentNullException.ParamName)).EqualTo("loadTemplate"));
	}

	// The compiler must choose the method that takes a template
	[Test]
	public void TemplateMethod_NullLiteral_ClearsTheTemplate()
	{
		// Arrange
		var collectionView = new CollectionView().ItemTemplate(loadLabel).HeaderTemplate(loadLabel);
		var contentView = new ContentView().ControlTemplate(loadLabel);
		var layout = new VerticalStackLayout().ItemTemplate(loadLabel).EmptyViewTemplate(loadLabel);

		// Act
		collectionView.ItemTemplate(null).HeaderTemplate(null);
		contentView.ControlTemplate(null);
		layout.ItemTemplate(null).EmptyViewTemplate(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(collectionView.ItemTemplate, Is.Null);
			Assert.That(collectionView.HeaderTemplate, Is.Null);
			Assert.That(contentView.ControlTemplate, Is.Null);
			Assert.That(BindableLayout.GetItemTemplate(layout), Is.Null);
			Assert.That(BindableLayout.GetEmptyViewTemplate(layout), Is.Null);
		}
	}

	[Test]
	public void ItemTemplate_MethodGroupSelectorAndTargetTypedNew_SetTheRightTemplate()
	{
		// Arrange
		var selector = new TemplateSelector<string>().Default(() => new Label());

		// Act
		var fromMethodGroup = new CollectionView().ItemTemplate(CreateRow).ItemTemplate;
		var fromSelector = new CollectionView().ItemTemplate(selector).ItemTemplate;
		var fromTargetTypedNew = new CollectionView().ItemTemplate(new(() => new Label())).ItemTemplate;
		var fromTypedTemplate = new CollectionView().ItemTemplate(new DataTemplate<Label>()).ItemTemplate;
		var fromConditional = new CollectionView().ItemTemplate(() => fromMethodGroup is null ? new Label() : new Button()).ItemTemplate;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fromMethodGroup.CreateContent(), Is.TypeOf<Label>());
			Assert.That(fromSelector, Is.SameAs(selector));
			Assert.That(fromTargetTypedNew.CreateContent(), Is.TypeOf<Label>());
			Assert.That(fromTypedTemplate, Is.TypeOf<DataTemplate<Label>>());
			Assert.That(fromConditional.CreateContent(), Is.TypeOf<Button>());
		}

		static Label CreateRow() => new();
	}

	[Test]
	public void ItemTemplateSelector_TypedLambda_ChoosesTheTemplateOfEachItem()
	{
		// Arrange
		var shortTemplate = new DataTemplate(() => new Label());
		var longTemplate = new DataTemplate(() => new Label());
		var collectionView = new CollectionView();

		// Act
		var returned = collectionView.ItemTemplateSelector((string text) => text.Length < 5 ? shortTemplate : longTemplate);

		// Assert
		var selector = (DataTemplateSelector)collectionView.ItemTemplate;
		using (Assert.EnterMultipleScope())
		{
			Assert.That(returned, Is.SameAs(collectionView));
			Assert.That(selector.SelectTemplate("Hi", collectionView), Is.SameAs(shortTemplate));
			Assert.That(selector.SelectTemplate("Hello", collectionView), Is.SameAs(longTemplate));
		}
	}

	[Test]
	public void ItemTemplateSelector_NullLambda_ThrowsArgumentNullException()
	{
		// Arrange
		Func<string, DataTemplate>? selectTemplate = null;

		// Act & Assert
#pragma warning disable CS8604 // An app without nullable annotations can pass null
		Assert.That(() => new CollectionView().ItemTemplateSelector(selectTemplate), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("selectTemplate"));
#pragma warning restore CS8604
	}

	[Test]
	public void ControlTemplate_WithContentPresenter_ShowsTheContent()
	{
		// Arrange
		var content = new Label();
		var contentView = new ContentView { Content = content };

		// Act
		contentView.ControlTemplate(static () => new Border { Content = new ContentPresenter(), Padding = 8 });

		// Assert
		var root = (Border)contentView.GetVisualTreeDescendants()[1];
		Assert.That(((ContentPresenter)root.Content!).Content, Is.SameAs(content));
	}

	// The XML docs of IndicatorTemplate say so
	[Test]
	public void IndicatorTemplate_ContentWithBackgroundColor_GetsTheIndicatorColors()
	{
		// Arrange
		var indicatorView = new IndicatorView().SelectedIndicatorColor(Colors.Green).IndicatorColor(Colors.Gray);

		// Act
		indicatorView.IndicatorTemplate(static () => new Border().BackgroundColor(Colors.Red)).ItemsSource(new[] { "one", "two" });

		// Assert
		var indicators = ((Layout)indicatorView.IndicatorLayout).Children.Cast<VisualElement>();
		Assert.That(indicators.Select(static indicator => indicator.BackgroundColor), Is.EqualTo([Colors.Green, Colors.Gray]));
	}

	[Test]
	public void SupportDerivedFromCollectionViewCarouselViewIndicatorViewAndContentView()
	{
		// Arrange
		var template = new DataTemplate(loadLabel);

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(new DerivedCollectionView().ItemTemplate(loadLabel).EmptyViewTemplate(loadLabel).HeaderTemplate(loadLabel).FooterTemplate(loadLabel).GroupHeaderTemplate(loadLabel).GroupFooterTemplate(loadLabel).VerticalList(8).HorizontalList().VerticalGrid(2).HorizontalGrid(2, 4, 4), Is.InstanceOf<DerivedCollectionView>());
			Assert.That(new DerivedCollectionView().ItemTemplateSelector((string _) => template).VerticalList(), Is.InstanceOf<DerivedCollectionView>());
			Assert.That(new DerivedCarouselView().ItemTemplateSelector((string _) => template).HorizontalList(), Is.InstanceOf<DerivedCarouselView>());
			Assert.That(new DerivedCarouselView().ItemTemplate(loadLabel).VerticalList(8).HorizontalList().IndicatorView(new IndicatorView()), Is.InstanceOf<DerivedCarouselView>());
			Assert.That(new DerivedIndicatorView().IndicatorTemplate(loadLabel).LinkTo(new CarouselView()), Is.InstanceOf<DerivedIndicatorView>());
			Assert.That(new DerivedContentView().ControlTemplate(loadLabel), Is.InstanceOf<DerivedContentView>());
		}
	}

	static List<MethodInfo> GetTemplateMethods() =>
	[
		.. typeof(ItemsViewExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.IsDefined(typeof(ExtensionAttribute))
				&& method.GetParameters() is [_, ParameterInfo template]
				&& (template.ParameterType == typeof(DataTemplate) || template.ParameterType == typeof(ControlTemplate)))
	];

	static MethodInfo GetLambdaMethod(MethodInfo templateMethod) => templateMethod.DeclaringType!.GetMethods()
		.Single(method => method.Name == templateMethod.Name && method.GetParameters() is [_, ParameterInfo parameter] && parameter.ParameterType == typeof(Func<object>));

	static BindableObject CreateControl(MethodInfo templateMethod)
	{
		var constraint = templateMethod.GetGenericArguments().Single().GetGenericParameterConstraints()[0];

		return constraint.Name switch
		{
			nameof(ItemsView) or nameof(StructuredItemsView) or nameof(GroupableItemsView) => new CollectionView(),
			nameof(IndicatorView) => new IndicatorView(),
			nameof(TemplatedView) => new ContentView(),
			nameof(TemplatedPage) => new ContentPage(),
			"MultiPage`1" => new TabbedPage(),
			nameof(Shell) => new Shell(),
			nameof(ShellContent) => new ShellContent(),
			nameof(SearchHandler) => new SearchHandler(),
			// The attached methods of a Shell, and the methods for the items of a layout
			nameof(BindableObject) => new VerticalStackLayout(),
			_ => throw new NotSupportedException($"Add a {constraint.Name} to CreateControl")
		};
	}

	static BindableProperty GetTemplateProperty(BindableObject control, MethodInfo templateMethod)
	{
		var isAttachedOfShell = control is not Shell && templateMethod.DeclaringType == typeof(ShellExtensions);
		var owner = isAttachedOfShell ? typeof(Shell) : control is Layout ? typeof(BindableLayout) : control.GetType();
		var name = isAttachedOfShell ? templateMethod.Name[nameof(Shell).Length..] : templateMethod.Name;
		return (BindableProperty)owner.GetField($"{name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
	}

	class DerivedCollectionView : CollectionView;

	class DerivedCarouselView : CarouselView;

	class DerivedIndicatorView : IndicatorView;

	class DerivedContentView : ContentView
	{
		public DerivedContentView() => this.ControlTemplate(() => new Label());
	}
}