using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class VisualElementExtensionsTests : BaseMarkupTestFixture<BoxView>
{
	[Test]
	public void Height()
	{
		Bindable.HeightRequest = 1;
		Bindable.Height(2);
		Assert.That(Bindable.HeightRequest, Is.EqualTo(2));
	}

	[Test]
	public void Width()
	{
		Bindable.WidthRequest = 1;
		Bindable.Width(2);
		Assert.That(Bindable.WidthRequest, Is.EqualTo(2));
	}

	[Test]
	public void MinHeight()
	{
		Bindable.MinimumHeightRequest = 1;
		Bindable.MinHeight(2);
		Assert.That(Bindable.MinimumHeightRequest, Is.EqualTo(2));
	}

	[Test]
	public void MinWidth()
	{
		Bindable.MinimumWidthRequest = 1;
		Bindable.MinWidth(2);
		Assert.That(Bindable.MinimumWidthRequest, Is.EqualTo(2));
	}

	[Test]
	public void SizeNotUniform()
	{
		Bindable.WidthRequest = Bindable.HeightRequest = 1;
		Bindable.Size(2, 3);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.WidthRequest, Is.EqualTo(2));
			Assert.That(Bindable.HeightRequest, Is.EqualTo(3));
		});
	}

	[Test]
	public void SizeUniform()
	{
		Bindable.WidthRequest = Bindable.HeightRequest = 1;
		Bindable.Size(2);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.WidthRequest, Is.EqualTo(2));
			Assert.That(Bindable.HeightRequest, Is.EqualTo(2));
		});
	}

	[Test]
	public void MinSizeNotUniform()
	{
		Bindable.MinimumWidthRequest = Bindable.MinimumHeightRequest = 1;
		Bindable.MinSize(2, 3);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.MinimumWidthRequest, Is.EqualTo(2));
			Assert.That(Bindable.MinimumHeightRequest, Is.EqualTo(3));
		});
	}

	[Test]
	public void MinSizeUniform()
	{
		Bindable.MinimumWidthRequest = Bindable.MinimumHeightRequest = 1;
		Bindable.MinSize(2);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.MinimumWidthRequest, Is.EqualTo(2));
			Assert.That(Bindable.MinimumHeightRequest, Is.EqualTo(2));
		});
	}

	[Test]
	public void AnchorX()
	{
		Bindable.AnchorX(200);
		Assert.That(Bindable.AnchorX, Is.EqualTo(200));
	}

	[Test]
	public void AnchorY()
	{
		Bindable.AnchorY(100);
		Assert.That(Bindable.AnchorY, Is.EqualTo(100));
	}

	[Test]
	public void Anchor()
	{
		Bindable.Anchor(50, 75);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.AnchorX, Is.EqualTo(50));
			Assert.That(Bindable.AnchorY, Is.EqualTo(75));
		});
	}

	[Test]
	public void Background()
	{
		var bgBrush = new SolidColorBrush(Colors.HotPink);

		Bindable.Background(bgBrush);
		Assert.That(Bindable.Background, Is.EqualTo(bgBrush));
	}

	[Test]
	public void BackgroundColor()
	{
		Bindable.BackgroundColor(Colors.Goldenrod);
		Assert.That(Bindable.BackgroundColor, Is.EqualTo(Colors.Goldenrod));
	}

	[Test]
	public void Clip()
	{
		var ellipse = new EllipseGeometry { Center = new Point(50, 50), RadiusX = 50, RadiusY = 50 };

		Bindable.Clip(ellipse);
		Assert.That(Bindable.Clip, Is.EqualTo(ellipse));
	}

	[Test]
	public void FlowDirection_LeftToRight()
	{
		Bindable.FlowDirection(FlowDirection.LeftToRight);
		Assert.That(Bindable.FlowDirection, Is.EqualTo(FlowDirection.LeftToRight));
	}

	[Test]
	public void FlowDirection_RightToLeft()
	{
		Bindable.FlowDirection(FlowDirection.RightToLeft);
		Assert.That(Bindable.FlowDirection, Is.EqualTo(FlowDirection.RightToLeft));
	}

	[Test]
	public void FlowDirection_MatchParent()
	{
		Bindable.FlowDirection(FlowDirection.MatchParent);
		Assert.That(Bindable.FlowDirection, Is.EqualTo(FlowDirection.MatchParent));
	}

	[Test]
	public void Opacity()
	{
		Bindable.Opacity(0.5);
		Assert.That(Bindable.AnchorX, Is.EqualTo(0.5));
	}

	[Test]
	public void InputTransparent_False()
	{
		Bindable.InputTransparent(false);
		Assert.That(Bindable.InputTransparent, Is.False);
	}

	[Test]
	public void InputTransparent_True()
	{
		Bindable.InputTransparent(true);
		Assert.That(Bindable.InputTransparent, Is.True);
	}

	[Test]
	public void IsEnabled_False()
	{
		Bindable.IsEnabled(false);
		Assert.That(Bindable.IsEnabled, Is.False);
	}

	[Test]
	public void IsEnabled_True()
	{
		Bindable.IsEnabled(true);
		Assert.That(Bindable.IsEnabled, Is.True);
	}

	[Test]
	public void IsVisible_False()
	{
		Bindable.IsVisible(false);
		Assert.That(Bindable.IsVisible, Is.False);
	}

	[Test]
	public void IsVisible_True()
	{
		Bindable.IsVisible(true);
		Assert.That(Bindable.IsVisible, Is.True);
	}

	[Test]
	public void RotationX()
	{
		Bindable.RotationX(2);
		Assert.That(Bindable.RotationX, Is.EqualTo(2));
	}

	[Test]
	public void RotationY()
	{
		Bindable.RotationY(1.5);
		Assert.That(Bindable.RotationY, Is.EqualTo(1.5));
	}

	[Test]
	public void Rotation()
	{
		Bindable.Rotation(2.5);
		Assert.That(Bindable.Rotation, Is.EqualTo(2.5));
	}

	[Test]
	public void ScaleX()
	{
		Bindable.ScaleX(2);
		Assert.That(Bindable.ScaleX, Is.EqualTo(2));
	}

	[Test]
	public void ScaleY()
	{
		Bindable.ScaleY(1.5);
		Assert.That(Bindable.ScaleY, Is.EqualTo(1.5));
	}

	[Test]
	public void Scale_Different()
	{
		Bindable.Scale(2, 3);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.ScaleX, Is.EqualTo(2));
			Assert.That(Bindable.ScaleY, Is.EqualTo(3));
		});
	}

	[Test]
	public void Scale_Same()
	{
		Bindable.Scale(1.25);

		Assert.Multiple(() =>
		{
			Assert.That(Bindable.ScaleX, Is.EqualTo(1.25));
			Assert.That(Bindable.ScaleY, Is.EqualTo(1.25));
		});
	}

	[Test]
	public void TranslationX()
	{
		Bindable.TranslationX(2);
		Assert.That(Bindable.TranslationX, Is.EqualTo(2));
	}

	[Test]
	public void TranslationY()
	{
		Bindable.TranslationY(1.5);
		Assert.That(Bindable.TranslationY, Is.EqualTo(1.5));
	}

	[Test]
	public void ZIndex()
	{
		Bindable.ZIndex(99);
		Assert.That(Bindable.ZIndex, Is.EqualTo(99));
	}

	[Test]
	public void Style()
	{
		var style = new Style<BoxView>();
		Bindable.Style(style);
		Assert.That(Bindable.Style, Is.EqualTo(style.MauiStyle));
	}

	[Test]
	public void SupportDerivedFromBoxView()
	{
		Assert.That(new DerivedFromBoxView()
								.Height(2)
								.Width(2)
								.MinHeight(2)
								.MinWidth(2)
								.Size(2, 3)
								.Size(2)
								.MinSize(2, 3)
								.MinSize(2)
								.Style(new Style<DerivedFromBoxView>()),
					Is.InstanceOf<DerivedFromBoxView>());
	}

	[Test]
	public void Behaviors()
	{
		var behavior = new BoxViewBehavior();
		Bindable.Behaviors(behavior);
		Assert.That(Bindable.Behaviors, Is.EquivalentTo(new[] { behavior }));
	}

	[Test]
	public void MaxSize_WidthAndHeight_SetsEachMaximum()
	{
		// Act & Assert
		TestPropertiesSet(element => element.MaxSize(2, 3), (VisualElement.MaximumWidthRequestProperty, 2.0), (VisualElement.MaximumHeightRequestProperty, 3.0));
	}

	[Test]
	public void MaxSize_OneSize_SetsBothMaximums()
	{
		// Act & Assert
		TestPropertiesSet(element => element.MaxSize(2), (VisualElement.MaximumWidthRequestProperty, 2.0), (VisualElement.MaximumHeightRequestProperty, 2.0));
	}

	[Test]
	public void Translation_SetsXAndY()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Translation(2, 3), (VisualElement.TranslationXProperty, 2.0), (VisualElement.TranslationYProperty, 3.0));
	}

	[Test]
	public void Shadow_FromAShadow_SetsIt()
	{
		// Arrange
		var shadow = new Shadow();

		// Act & Assert
		TestPropertiesSet(element => element.Shadow(shadow), (VisualElement.ShadowProperty, shadow));
	}

	[Test]
	public void ShadowNull_RemovesTheShadow()
	{
		// Arrange
		Bindable.Shadow = new Shadow();

		// Act
		var result = Bindable.Shadow(null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(Bindable));
			Assert.That(Bindable.GetValue(VisualElement.ShadowProperty), Is.Null);
		}
	}

	[Test]
	public void ShadowFromANullColor_RemovesTheShadow()
	{
		// Arrange
		Color? noColor = null;
		Bindable.Shadow = new Shadow();

		// Act
		Bindable.Shadow(noColor, offsetY: 4);

		// Assert
		Assert.That(Bindable.GetValue(VisualElement.ShadowProperty), Is.Null);
	}

	[Test]
	public void ShadowFromANullBrush_RemovesTheShadow()
	{
		// Arrange
		Brush? noBrush = null;
		Bindable.Shadow = new Shadow();

		// Act
		Bindable.Shadow(noBrush, offsetY: 4);

		// Assert
		Assert.That(Bindable.GetValue(VisualElement.ShadowProperty), Is.Null);
	}

	[Test]
	public void ShadowFromABrushWithoutAColorYet_SetsTheShadow()
	{
		// Arrange
		var brush = new SolidColorBrush();

		// Act
		Bindable.Shadow(brush);

		// Assert
		Assert.That(Bindable.Shadow.Brush, Is.SameAs(brush));
	}

	[Test]
	public void Shadow_FromArguments_SetsEachProperty()
	{
		// Arrange
		var brush = new SolidColorBrush(Colors.Red);

		// Act
		var result = Bindable.Shadow(brush, 2, 3, 4, 0.5);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(Bindable));
			Assert.That(Bindable.Shadow.Brush, Is.SameAs(brush));
			Assert.That(Bindable.Shadow.Offset, Is.EqualTo(new Point(2, 3)));
			Assert.That(Bindable.Shadow.Radius, Is.EqualTo(4f));
			Assert.That(Bindable.Shadow.Opacity, Is.EqualTo(0.5f));
		}
	}

	[Test]
	public void ShadowFromBrushAlone_HasMauisDefaults()
	{
		// Arrange
		var mauiDefaults = new Shadow();

		// Act
		Bindable.Shadow(Colors.Black);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((SolidColorBrush)Bindable.Shadow.Brush).Color, Is.EqualTo(Colors.Black));
			Assert.That(Bindable.Shadow.Offset, Is.EqualTo(mauiDefaults.Offset));
			Assert.That(Bindable.Shadow.Radius, Is.EqualTo(mauiDefaults.Radius));
			Assert.That(Bindable.Shadow.Opacity, Is.EqualTo(mauiDefaults.Opacity));
		}
	}

	[Test]
	public void AutomationId_ElementThatIsNotAVisualElement_SetsIt()
	{
		// Arrange
		var menuItem = new MenuItem();
		var toolbarItem = new ToolbarItem();

		// Act
		var menuItemResult = menuItem.AutomationId("Delete");
		var toolbarItemResult = toolbarItem.AutomationId("Add");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(menuItemResult, Is.SameAs(menuItem));
			Assert.That(menuItem.AutomationId, Is.EqualTo("Delete"));
			Assert.That(toolbarItemResult, Is.SameAs(toolbarItem));
			Assert.That(toolbarItem.AutomationId, Is.EqualTo("Add"));
		}
	}

	[Test]
	public void AutomationId_SetTwice_Throws()
	{
		// Arrange
		var menuItem = new MenuItem().AutomationId("Delete");

		// Act & Assert
		Assert.That(() => menuItem.AutomationId("Remove"), Throws.InvalidOperationException);
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_FollowsTheElementsContext()
	{
		// Arrange
		var behavior = new BoxViewBehavior();
		var first = new object();
		var second = new object();

		// Act
		var result = Bindable.Behaviors(true, behavior);
		var contextBeforeItIsSet = behavior.BindingContext;
		Bindable.BindingContext = first;
		var contextAfterItIsSet = behavior.BindingContext;
		Bindable.BindingContext = second;
		var contextAfterTheFirstChange = behavior.BindingContext;
		Bindable.BindingContext = null;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(Bindable));
			Assert.That(Bindable.Behaviors, Is.EqualTo(new[] { behavior }));
			Assert.That(contextBeforeItIsSet, Is.Null);
			Assert.That(contextAfterItIsSet, Is.SameAs(first));
			Assert.That(contextAfterTheFirstChange, Is.SameAs(second));
			Assert.That(behavior.BindingContext, Is.Null);
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_ContextSetBeforeTheCall_IsThereWhenTheBehaviorIsAttached()
	{
		// Arrange
		var viewModel = new object();
		Bindable.BindingContext = viewModel;
		var behavior = new ContextRecordingBehavior();

		// Act
		Bindable.Behaviors(true, behavior);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(behavior.ContextWhenAttached, Is.SameAs(viewModel));
			Assert.That(behavior.BindingContext, Is.SameAs(viewModel));
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_GetsTheContextOfTheParent()
	{
		// Arrange
		var behavior = new BoxViewBehavior();
		var viewModel = new object();
		var layout = new VerticalStackLayout { Bindable.Behaviors(true, behavior) };

		// Act
		layout.BindingContext = viewModel;

		// Assert
		Assert.That(behavior.BindingContext, Is.SameAs(viewModel));
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_TwoBehaviors_BothGetTheContext()
	{
		// Arrange
		var first = new BoxViewBehavior();
		var second = new BoxViewBehavior();
		var viewModel = new object();

		// Act
		Bindable.Behaviors(true, first, second);
		Bindable.BindingContext = viewModel;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Behaviors, Is.EqualTo(new[] { first, second }));
			Assert.That(first.BindingContext, Is.SameAs(viewModel));
			Assert.That(second.BindingContext, Is.SameAs(viewModel));
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_KeepsTheBehaviorsOwnContext()
	{
		// Arrange
		var ownContext = new object();
		var behavior = new BoxViewBehavior { BindingContext = ownContext };
		Bindable.BindingContext = new object();

		// Act
		Bindable.Behaviors(true, behavior);
		var contextAfterAdding = behavior.BindingContext;
		Bindable.BindingContext = new object();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(contextAfterAdding, Is.SameAs(ownContext));
			Assert.That(behavior.BindingContext, Is.SameAs(ownContext));
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_KeepsABindingOnTheBehaviorsContext()
	{
		// Arrange
		var behavior = new BoxViewBehavior().Bind(BindableObject.BindingContextProperty, static (string text) => text.Length);
		Bindable.BindingContext = "one";

		// Act
		Bindable.Behaviors(true, behavior);
		var contextAfterAdding = behavior.BindingContext;
		Bindable.BindingContext = "three";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(contextAfterAdding, Is.EqualTo(3));
			Assert.That(behavior.BindingContext, Is.EqualTo(5));
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_WorksInADataTemplate()
	{
		// Arrange
		var template = new DataTemplate(static () => new BoxView().Behaviors(true, new BoxViewBehavior()));
		var first = (BoxView)template.CreateContent();
		var second = (BoxView)template.CreateContent();
		var firstItem = new object();
		var secondItem = new object();

		// Act
		first.BindingContext = firstItem;
		second.BindingContext = secondItem;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(first.Behaviors.Single().BindingContext, Is.SameAs(firstItem));
			Assert.That(second.Behaviors.Single().BindingContext, Is.SameAs(secondItem));
		}
	}

	[Test]
	public void BehaviorsWithoutInheritedBindingContext_GetsNoContext()
	{
		// Arrange
		var behavior = new BoxViewBehavior();

		// Act
		Bindable.Behaviors(false, behavior);
		Bindable.BindingContext = new object();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.Behaviors, Is.EqualTo(new[] { behavior }));
			Assert.That(behavior.BindingContext, Is.Null);
		}
	}

	[TestCase(true, 1)]
	[TestCase(false, 0)]
	public void Behaviors_ConditionalList_AddsTheBehaviorOnlyWhenTheConditionIsTrue(bool isNumeric, int expectedCount)
	{
		// Act
		var boxView = new BoxView().Behaviors(isNumeric ? [new BoxViewBehavior()] : []);
		var inheritingBoxView = new BoxView().Behaviors(true, isNumeric ? [new BoxViewBehavior()] : []);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(boxView.Behaviors, Has.Count.EqualTo(expectedCount));
			Assert.That(inheritingBoxView.Behaviors, Has.Count.EqualTo(expectedCount));
		}
	}

	[Test]
	public void BehaviorsWithInheritedBindingContext_DoesNotKeepTheElementAlive()
	{
		// Arrange
		var behavior = new BoxViewBehavior();
		var viewModel = new object();

		// Act
		var element = CreateElementWithBehavior(behavior, viewModel);
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(element.IsAlive, Is.False);
			GC.KeepAlive(behavior);
			GC.KeepAlive(viewModel);
		}
	}

	[Test]
	public void SupportDerivedFromBoxView_EveryElementMethods()
	{
		// Act & Assert
		Assert.That(new DerivedFromBoxView()
			.MaxSize(1, 2)
			.MaxSize(1)
			.Translation(1, 2)
			.Shadow(null)
			.Shadow(Colors.Red)
			.Behaviors(true)
			.AutomationId("id"),
			Is.InstanceOf<DerivedFromBoxView>());
	}

	// In a method of its own, so that no local of the test keeps the element alive
	[MethodImpl(MethodImplOptions.NoInlining)]
	static WeakReference CreateElementWithBehavior(Behavior behavior, object bindingContext)
	{
		var element = new BoxView().Behaviors(true, behavior);
		element.BindingContext = bindingContext;
		return new WeakReference(element);
	}

	class DerivedFromBoxView : BoxView
	{
	}

	class BoxViewBehavior : Behavior<BoxView>
	{

	}

	class ContextRecordingBehavior : Behavior<BoxView>
	{
		public object? ContextWhenAttached { get; private set; }

		protected override void OnAttachedTo(BoxView bindable)
		{
			base.OnAttachedTo(bindable);
			ContextWhenAttached = BindingContext;
		}
	}
}