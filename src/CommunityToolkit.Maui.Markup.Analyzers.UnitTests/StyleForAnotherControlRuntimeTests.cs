using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Checks what MCTM017 and its code fix know about .NET MAUI, so that an upgrade that changes it fails here.</summary>
[TestFixture]
public class StyleForAnotherControlRuntimeTests
{
	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetDispatcherProvider() => DispatcherProvider.SetCurrent(null);

	// The analyzer calls a setter useless, and the code fix leaves it out, when the control has no property with its name and type
	[Test]
	public void BindableProperties_OfUnrelatedControls_AreNeverSharedUnderAnotherNameOrType()
	{
		// Arrange
		var elements = typeof(Element).Assembly.GetExportedTypes()
			.Where(static type => typeof(Element).IsAssignableFrom(type) && !type.ContainsGenericParameters)
			.Select(static type => (Type: type, Properties: GetBindableProperties(type).ToList(), Fields: GetBindablePropertyFields(type).Select(static field => field.GetValue(null)).ToHashSet()))
			.ToList();

		// Act
		var sharedProperties =
			from target in elements
			from control in elements
			where !target.Type.IsAssignableFrom(control.Type) && !control.Type.IsAssignableFrom(target.Type)
			from property in target.Properties
			where !control.Properties.Any(other => other.Name == property.Name && other.Type == property.Type)
				&& control.Fields.Contains(property.Property)
			select $"{target.Type.Name}.{property.Name} on {control.Type.Name}";

		// Assert
		Assert.That(sharedProperties, Is.Empty);
	}

	[Test]
	public void LabelStyle_OnAnotherControl_WorksThrowsOrIsIgnored()
	{
		// Arrange
		var maxLinesStyle = new Style<Label>((Label.TextColorProperty, Colors.Red), (Label.MaxLinesProperty, 2));
		var verticalTextAlignmentStyle = new Style<Label>(Label.VerticalTextAlignmentProperty, TextAlignment.End);
		var textColorStyle = new Style<Label>(Label.TextColorProperty, Colors.Red);

		// Act & Assert
		Assert.Multiple(() =>
		{
			Assert.That(() => new Span().Style(maxLinesStyle), Throws.InstanceOf<InvalidCastException>());
			Assert.That(() => new Button().Style(maxLinesStyle), Throws.InstanceOf<InvalidCastException>());
			Assert.That(() => new Button().Style(verticalTextAlignmentStyle), Throws.Nothing);
			Assert.That(new Span().Style(textColorStyle).TextColor, Is.EqualTo(Colors.Red));
			Assert.That(new Button().Style(textColorStyle).TextColor, Is.EqualTo(Colors.Red));
		});
	}

	// The description tells developers to share a style like this
	[Test]
	public void ElementStyle_OnALabelASpanAndAButton_SetsAllOfThem()
	{
		// Arrange
		Style textStyle = new Style<Element>((Label.TextColorProperty, Colors.Red));

		// Act
		Color[] textColors = [new Label().Style(textStyle).TextColor, new Span().Style(textStyle).TextColor, new Button().Style(textStyle).TextColor];

		// Assert
		Assert.That(textColors, Is.All.EqualTo(Colors.Red));
	}

	static IEnumerable<(string Name, Type Type, object? Property)> GetBindableProperties(Type type)
		=> from field in GetBindablePropertyFields(type)
		   let property = type.GetProperties().FirstOrDefault(property => property.Name + "Property" == field.Name)
		   where property is not null
		   select (property.Name, property.PropertyType, field.GetValue(null));

	static IEnumerable<FieldInfo> GetBindablePropertyFields(Type type)
		=> type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).Where(static field => field.FieldType == typeof(BindableProperty));
}