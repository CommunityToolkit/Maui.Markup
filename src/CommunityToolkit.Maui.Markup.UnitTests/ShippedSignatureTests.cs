using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// An app that names an argument must still compile, so each replaced method is called with the parameter names it shipped with in 9.0.0
class ShippedSignatureTests : BaseMarkupTestFixture
{
	// An app can name these arguments once they ship, and three of the methods already shipped before they changed
	[Test]
	public void NamedArguments_OfMethodsForEveryElement_Compile()
	{
		// Arrange
		var label = new Label();
		var border = new Border();
		var page = new ContentPage();

		// Act
		label
			.AutomationId(automationId: "id")
			.SemanticDescription(description: "description")
			.SemanticHint(hint: "hint")
			.BindingContext(bindingContext: null)
			.ClassId(classId: "class")
			.StyleId(styleId: "style")
			.Resources(resources: null)
			.MaxWidth(maximumWidthRequest: 1)
			.MaxHeight(maximumHeightRequest: 1)
			.MaxSize(maximumWidthRequest: 1, maximumHeightRequest: 1)
			.MaxSize(maximumSizeRequest: 1)
			.Translation(translationX: 1, translationY: 1)
			.HorizontalOptions(horizontalOptions: LayoutOptions.Center)
			.VerticalOptions(verticalOptions: LayoutOptions.Center)
			.HandlerDisconnectPolicy(disconnectPolicy: HandlerDisconnectPolicy.Manual)
			.Margin(left: 1, top: 2, right: 3, bottom: 4)
			.Shadow(shadow: null)
			.Shadow(brush: Brush.Red, offsetX: 1, offsetY: 2, radius: 3, opacity: 1)
			.Behaviors(inheritBindingContext: true)
			.ToolTipText(text: "tip")
			.HideFromScreenReader(includeChildren: false);
		border.Padding(left: 1, top: 2, right: 3, bottom: 4);
		page.Padding(left: 1, top: 2, right: 3, bottom: 4);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.Margin, Is.EqualTo(new Thickness(1, 2, 3, 4)));
			Assert.That(border.Padding, Is.EqualTo(new Thickness(1, 2, 3, 4)));
			Assert.That(page.Padding, Is.EqualTo(new Thickness(1, 2, 3, 4)));
		}
	}

	[Test]
	public void NamedArguments_StillCompile()
	{
		// Arrange
		var label = new Label();
		var collectionView = new CollectionView();
		var template = new DataTemplate();
		var command = new Command(() => { });
		string[] items = ["item"];

		// Act
		label
			.Height(heightRequest: 1)
			.Width(widthRequest: 1)
			.MinHeight(minimumHeightRequest: 1)
			.MinWidth(minimumWidthRequest: 1)
			.AnchorX(anchorX: 1)
			.AnchorY(anchorY: 1)
			.Background(backgroundBrush: Brush.Red)
			.BackgroundColor(color: Colors.Red)
			.Clip(clip: new Microsoft.Maui.Controls.Shapes.RectangleGeometry())
			.FlowDirection(flowDirection: FlowDirection.RightToLeft)
			.InputTransparent(inputTransparent: true)
			.IsEnabled(isEnabled: true)
			.IsVisible(isVisible: true)
			.Opacity(opacity: 1)
			.Rotation(rotation: 1)
			.RotationX(rotationX: 1)
			.RotationY(rotationY: 1)
			.ScaleX(scaleX: 1)
			.ScaleY(scaleY: 1)
			.TranslationX(translationX: 1)
			.TranslationY(translationY: 1)
			.ZIndex(zIndex: 1)
			.Margin(margin: new Thickness(1));

		collectionView
			.EmptyView(view: "empty")
			.EmptyViewTemplate(view: template)
			.HorizontalScrollBarVisibility(visibility: ScrollBarVisibility.Never)
			.ItemsSource(itemsSource: items)
			.ItemsUpdatingScrollMode(mode: ItemsUpdatingScrollMode.KeepScrollOffset)
			.ItemTemplate(template: template)
			.RemainingItemsThreshold(threshold: 1)
			.RemainingItemsThresholdReachedCommand(command: command)
			.RemainingItemsThresholdReachedCommand(command: command, parameter: null)
			.RemainingItemsThresholdReachedCommandParameter(parameter: null)
			.VerticalScrollBarVisibility(visibility: ScrollBarVisibility.Never);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.HeightRequest, Is.EqualTo(1));
			Assert.That(label.Margin, Is.EqualTo(new Thickness(1)));
			Assert.That(collectionView.ItemsSource, Is.SameAs(items));
			Assert.That(collectionView.RemainingItemsThresholdReachedCommand, Is.SameAs(command));
		}
	}

	// The nullability comes from MAUI's annotations: without the '?', a plain null stops this test from compiling
	[Test]
	public void RelaxedSetters_Null_ClearTheProperty()
	{
		// Arrange
		var template = new DataTemplate();
		var command = new Command(() => { });
		var label = new Label()
			.Background(Brush.Red)
			.BackgroundColor(Colors.Red)
			.Clip(new Microsoft.Maui.Controls.Shapes.RectangleGeometry());
		var collectionView = new CollectionView()
			.EmptyView("empty")
			.EmptyViewTemplate(template)
			.ItemsSource(new[] { "item" })
			.ItemTemplate(template)
			.RemainingItemsThresholdReachedCommand(command);
		var collectionViewWithParameter = new CollectionView()
			.RemainingItemsThresholdReachedCommand(command, "parameter");

		// Act
		label
			.Background(null)
			.BackgroundColor(null)
			.Clip(null);
		collectionView
			.EmptyView(null)
			.EmptyViewTemplate(null)
			.ItemsSource(null)
			.ItemTemplate(null)
			.RemainingItemsThresholdReachedCommand(null);
		collectionViewWithParameter.RemainingItemsThresholdReachedCommand(null, null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.Background, Is.Null);
			Assert.That(label.BackgroundColor, Is.Null);
			Assert.That(label.Clip, Is.Null);
			Assert.That(collectionView.EmptyView, Is.Null);
			Assert.That(collectionView.EmptyViewTemplate, Is.Null);
			Assert.That(collectionView.ItemsSource, Is.Null);
			Assert.That(collectionView.ItemTemplate, Is.Null);
			Assert.That(collectionView.RemainingItemsThresholdReachedCommand, Is.Null);
			Assert.That(collectionViewWithParameter.RemainingItemsThresholdReachedCommand, Is.Null);
			Assert.That(collectionViewWithParameter.RemainingItemsThresholdReachedCommandParameter, Is.Null);
		}
	}
}