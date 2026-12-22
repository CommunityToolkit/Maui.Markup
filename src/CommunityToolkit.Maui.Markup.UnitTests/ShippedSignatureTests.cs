using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// An app that names an argument must still compile, so each replaced method is called with the parameter names it shipped with in 9.0.0
class ShippedSignatureTests : BaseMarkupTestFixture
{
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
}