using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class MauiOneWayToSourcePropertyTests : BaseMarkupTestFixture
{
	// MarkupSymbols lists these by name; one missing there would make MCTM001 and MCTM002 report a binding that works.
	static readonly string[] propertiesTheAnalyzerTreatsAsOneWayToSource =
	[
		"ListView.SelectedItem",
		"LongPressGestureRecognizer.State",
		"SearchHandler.SelectedItem"
	];

	[Test]
	public void ControlsProperties_DefaultingToOneWayToSourceWithPublicSetter_AreAllKnownToTheAnalyzer()
	{
		// Arrange
		var bindablePropertyFields = typeof(Label).Assembly.GetExportedTypes()
			.Where(static type => !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty) && field.Name.EndsWith("Property", StringComparison.Ordinal));

		// Act
		var oneWayToSourcePropertiesWithPublicSetter = bindablePropertyFields
			.Where(static field => field.GetValue(null) is BindableProperty { DefaultBindingMode: BindingMode.OneWayToSource })
			.Where(static field => HasPublicSetter(field.DeclaringType, field.Name[..^"Property".Length]))
			.Select(static field => $"{field.DeclaringType?.Name}.{field.Name[..^"Property".Length]}")
			.Order(StringComparer.Ordinal)
			.ToArray();

		// Assert
		Assert.That(oneWayToSourcePropertiesWithPublicSetter, Is.SubsetOf(propertiesTheAnalyzerTreatsAsOneWayToSource));
	}

	static bool HasPublicSetter(Type? declaringType, string propertyName)
	{
		for (var type = declaringType; type is not null; type = type.BaseType)
		{
			if (type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)?.SetMethod is { IsPublic: true })
			{
				return true;
			}
		}

		return false;
	}
}