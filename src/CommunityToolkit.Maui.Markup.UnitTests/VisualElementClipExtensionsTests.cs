using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Image))]
[TestFixture(typeof(DerivedClippedImage))]
class VisualElementClipExtensionsTests<TControl> : BaseMarkupTestFixture<TControl> where TControl : Image, new()
{
	[Test]
	public void ClipToEllipse_ElementResized_FollowsTheSize()
	{
		// Arrange
		var actual = Bindable.ClipToEllipse();

		// Act
		Arrange(100, 50);
		var widePath = GetPath();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(GetSize(widePath), Is.EqualTo(new Size(100, 50)));
		}

		// Act
		Arrange(60, 60);

		// Assert
		Assert.That(GetSize(GetPath()), Is.EqualTo(new Size(60, 60)));
	}

	[Test]
	public void ClipToRoundRectangle_OneRadius_RoundsEveryCorner()
	{
		// Arrange
		Arrange(100, 50);

		// Act
		var actual = Bindable.ClipToRoundRectangle(10);

		// Assert
		var points = GetPath().Points.ToList();
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));

			// Where each rounded corner meets the two edges beside it
			Assert.That(points, Does.Contain(new PointF(0, 10)).And.Contain(new PointF(10, 0)), "top left");
			Assert.That(points, Does.Contain(new PointF(90, 0)).And.Contain(new PointF(100, 10)), "top right");
			Assert.That(points, Does.Contain(new PointF(0, 40)).And.Contain(new PointF(10, 50)), "bottom left");
			Assert.That(points, Does.Contain(new PointF(90, 50)).And.Contain(new PointF(100, 40)), "bottom right");
		}
	}

	[Test]
	public void ClipToRoundRectangle_FourRadii_RoundsEachCorner()
	{
		// Arrange
		Arrange(100, 50);

		// Act
		var actual = Bindable.ClipToRoundRectangle(new CornerRadius(5, 10, 15, 20));

		// Assert
		var points = GetPath().Points.ToList();
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));

			// Where each rounded corner meets the two edges beside it
			Assert.That(points, Does.Contain(new PointF(0, 5)).And.Contain(new PointF(5, 0)), "top left");
			Assert.That(points, Does.Contain(new PointF(90, 0)).And.Contain(new PointF(100, 10)), "top right");
			Assert.That(points, Does.Contain(new PointF(0, 35)).And.Contain(new PointF(15, 50)), "bottom left");
			Assert.That(points, Does.Contain(new PointF(80, 50)).And.Contain(new PointF(100, 30)), "bottom right");
		}
	}

	[Test]
	public void ClipToRoundRectangle_FourNumbers_RoundsEachCorner()
	{
		// Arrange
		Arrange(100, 50);

		// Act
		var actual = Bindable.ClipToRoundRectangle(5, 10, 15, 20);

		// Assert
		var points = GetPath().Points.ToList();
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));

			// Where each rounded corner meets the two edges beside it
			Assert.That(points, Does.Contain(new PointF(0, 5)).And.Contain(new PointF(5, 0)), "top left");
			Assert.That(points, Does.Contain(new PointF(90, 0)).And.Contain(new PointF(100, 10)), "top right");
			Assert.That(points, Does.Contain(new PointF(0, 35)).And.Contain(new PointF(15, 50)), "bottom left");
			Assert.That(points, Does.Contain(new PointF(80, 50)).And.Contain(new PointF(100, 30)), "bottom right");
		}
	}

	[Test]
	public void ClipToRoundRectangle_ElementResized_FollowsTheSize()
	{
		// Arrange
		Bindable.ClipToRoundRectangle(10);

		// Act
		Arrange(100, 50);
		var widePath = GetPath();

		// Assert
		Assert.That(GetSize(widePath), Is.EqualTo(new Size(100, 50)));

		// Act
		Arrange(60, 60);

		// Assert
		Assert.That(GetSize(GetPath()), Is.EqualTo(new Size(60, 60)));
	}

	[Test]
	public void ClipToEllipse_WideElement_TouchesTheMiddleOfEachEdge()
	{
		// Arrange
		Arrange(100, 50);

		// Act
		Bindable.ClipToEllipse();

		// Assert
		var points = GetPath().Points.ToList();
		Assert.That(points, Is.SupersetOf(new[] { new PointF(50, 0), new PointF(100, 25), new PointF(50, 50), new PointF(0, 25) }).And.Not.Contain(new PointF(0, 0)));
	}

	[Test]
	public void ClipToEllipse_NoSizeYet_HasAnEmptyPath()
	{
		// Arrange
		Bindable.ClipToEllipse();

		// Act
		var path = GetPathForBounds(Rect.Zero);

		// Assert
		Assert.That(path.OperationCount, Is.Zero);
	}

	[Test]
	public void ClipToEllipse_ElementWithoutASize_UsesTheGivenBounds()
	{
		// Arrange
		Bindable.ClipToEllipse();

		// Act
		var path = GetPathForBounds(new Rect(0, 0, 40, 40));

		// Assert
		Assert.That(GetSize(path), Is.EqualTo(new Size(40, 40)));
	}

	[Test]
	public void ClipToEllipse_ElementWithASize_IgnoresTheGivenBounds()
	{
		// Arrange
		Bindable.ClipToEllipse();
		Arrange(100, 50);

		// Act
		var path = GetPathForBounds(new Rect(0, 0, 200, 100));

		// Assert
		Assert.That(GetSize(path), Is.EqualTo(new Size(100, 50)));
	}

	[Test]
	public void ClipToRoundRectangle_AfterClipToEllipse_ReplacesIt()
	{
		// Arrange
		Arrange(100, 50);
		Bindable.ClipToEllipse();

		// Act
		Bindable.ClipToRoundRectangle(10);

		// Assert
		Assert.That(GetPath().Points.ToList(), Does.Contain(new PointF(10, 0)));
	}

	[Test]
	public void Clip_SetAfterClipToEllipse_SurvivesAResize([Values] bool isClipRemoved)
	{
		// Arrange
		var clip = isClipRemoved ? null : new RectangleGeometry(new Rect(0, 0, 1, 1));
		Bindable.ClipToEllipse();

		// Act
		Bindable.Clip = clip;
		Arrange(100, 50);
		Arrange(60, 60);

		// Assert
		Assert.That(Bindable.Clip, Is.SameAs(clip));
	}

	[Test]
	public void ClipToEllipse_ElementResized_DoesNotChangeClip()
	{
		// Arrange
		Bindable.ClipToEllipse();
		var changedProperties = new List<string?>();
		Bindable.PropertyChanged += HandlePropertyChanged;

		// Act
		Arrange(100, 50);
		Arrange(60, 60);

		// Assert
		Bindable.PropertyChanged -= HandlePropertyChanged;
		Assert.That(changedProperties, Does.Contain(nameof(VisualElement.Width)).And.Not.Contain(nameof(VisualElement.Clip)));

		void HandlePropertyChanged(object? sender, PropertyChangedEventArgs e) => changedProperties.Add(e.PropertyName);
	}

	[Test]
	public void Clip_ClipIsKept_ElementIsCollected([Values] bool isEllipse)
	{
		// Arrange
		// Act
		var (element, clip) = CreateClippedElement(isEllipse);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Assert
		Assert.That(element.IsAlive, Is.False);
		GC.KeepAlive(clip);

		// In a method of its own, so that no local of the test keeps the element
		[MethodImpl(MethodImplOptions.NoInlining)]
		static (WeakReference Element, Geometry Clip) CreateClippedElement(bool isEllipse)
		{
			var element = isEllipse ? new TControl().ClipToEllipse() : new TControl().ClipToRoundRectangle(12);

			return (new(element), element.Clip);
		}
	}

	// The largest X and Y of the points, because PathF.Bounds is larger than an ellipse
	static Size GetSize(PathF path) => path.OperationCount is 0
		? Size.Zero
		: new Size(path.Points.Max(static point => point.X), path.Points.Max(static point => point.Y));

	void Arrange(double width, double height) => ((IView)Bindable).Arrange(new Rect(0, 0, width, height));

	// .NET MAUI gets a clip's path only through PathForBounds, on every platform
	PathF GetPath() => GetPathForBounds(new Rect(0, 0, Bindable.Width, Bindable.Height));

	PathF GetPathForBounds(Rect bounds) => ((IShape)Bindable.Clip).PathForBounds(bounds);
}

class VisualElementClipExtensionsDerivedTests : BaseTestFixture
{
	[Test]
	public void SupportDerivedFromVisualElement()
	{
		// Arrange
		var control = new DerivedClippedImage();

		// Act
		DerivedClippedImage actual = control.ClipToEllipse().ClipToRoundRectangle(1, 2, 3, 4).ClipToRoundRectangle(12);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(control));
			Assert.That(actual.Clip, Is.Not.Null);
		}
	}
}

class DerivedClippedImage : Image;