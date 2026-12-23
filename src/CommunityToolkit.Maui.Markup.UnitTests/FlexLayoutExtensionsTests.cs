using System.Globalization;
using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Layouts;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class FlexLayoutExtensionsTests : BaseMarkupTestFixture<BoxView>
{
	[Test]
	public void AlignSelf()
	{
		FlexLayout.SetAlignSelf(Bindable, FlexAlignSelf.End);
		Bindable.AlignSelf(FlexAlignSelf.Start);

		Assert.That(FlexLayout.GetAlignSelf(Bindable), Is.EqualTo(FlexAlignSelf.Start));
	}

	[Test]
	public void Basis()
	{
		FlexLayout.SetBasis(Bindable, FlexBasis.Auto);
		Bindable.Basis(50);

		Assert.That(FlexLayout.GetBasis(Bindable), Is.EqualTo(new FlexBasis(50)));
	}

	[Test]
	public void BasisWithPrimitives()
	{
		FlexLayout.SetBasis(Bindable, FlexBasis.Auto);
		Bindable.Basis(0.5f, true);

		Assert.That(FlexLayout.GetBasis(Bindable), Is.EqualTo(new FlexBasis(0.5f, true)));

		Bindable.Basis(55, false);
		Assert.That(FlexLayout.GetBasis(Bindable), Is.EqualTo(new FlexBasis(55)));
	}

	[Test]
	public void Grow()
	{
		FlexLayout.SetGrow(Bindable, 0f);
		Bindable.Grow(1f);

		Assert.That(FlexLayout.GetGrow(Bindable), Is.EqualTo(1f));
	}

	[Test]
	public void Order()
	{
		FlexLayout.SetOrder(Bindable, 0);
		Bindable.Order(1);

		Assert.That(FlexLayout.GetOrder(Bindable), Is.EqualTo(1));
	}

	[Test]
	public void Shrink()
	{
		FlexLayout.SetShrink(Bindable, 1f);
		Bindable.Shrink(0f);

		Assert.That(FlexLayout.GetShrink(Bindable), Is.EqualTo(0f));
	}

	[TestCase(0, 0f)]
	[TestCase(12.5, 0.125f)]
	[TestCase(50, 0.5f)]
	[TestCase(100, 1f)]
	public void BasisPercentage_ZeroToOneHundred_SetsARelativeBasis(double percentage, float expectedLength)
	{
		// Arrange
		FlexLayout.SetBasis(Bindable, FlexBasis.Auto);

		// Act
		var actual = Bindable.BasisPercentage(percentage);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(Bindable));
			Assert.That(FlexLayout.GetBasis(Bindable), Is.EqualTo(new FlexBasis(expectedLength, true)));
		}
	}

	[TestCase(150)]
	[TestCase(-10)]
	[TestCase(double.NaN)]
	public void BasisPercentage_OutOfRange_ThrowsArgumentException(double percentage)
	{
		// Act & Assert
		Assert.That(() => Bindable.BasisPercentage(percentage), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("percentage"));
	}

	[TestCase("tr-TR")]
	[TestCase("de-DE")]
	public void BasisPercentage_CommaDecimalCulture_SetsTheSameBasis(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);

		// Act
		Bindable.BasisPercentage(12.5);

		// Assert
		Assert.That(FlexLayout.GetBasis(Bindable), Is.EqualTo(new FlexBasis(0.125f, true)));
	}

	[Test]
	public void BasisPercentage_DerivedLabel_ReturnsTheDerivedType()
	{
		// Arrange
		var label = new DerivedFlexLabel();

		// Act
		DerivedFlexLabel actual = label.BasisPercentage(50);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(label));
			Assert.That(FlexLayout.GetBasis(actual), Is.EqualTo(new FlexBasis(0.5f, true)));
		}
	}

	[TestCase(1.5f)]
	[TestCase(-0.5f)]
	public void Basis_RelativeLengthOutsideZeroToOne_ThrowsArgumentException(float length)
	{
		// Act & Assert
		Assert.That(() => Bindable.Basis(length, isRelative: true), Throws.ArgumentException);
	}

	[Test]
	public void FlexLayoutExtensions_Position_IsNotAMarkupMethod()
	{
		// Act
		var methods = typeof(FlexLayoutExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static);

		// Assert
		Assert.That(methods.Select(static method => method.Name), Does.Not.Contain(nameof(FlexLayout.Position)));
	}

	class DerivedFlexLabel : Label;
}