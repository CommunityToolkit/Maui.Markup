using System.Reflection;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TemplatePropertyTests
{
	const BindingFlags declaredMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
	const string attachedPropertySetterPrefix = "Set";

	// ListView is obsolete in .NET MAUI, so only the template that every ListView needs has a row. TemplatedItemsList is a class that ListView uses itself.
	static readonly string[] propertiesWithoutRow = ["ListView.HeaderTemplate", "ListView.FooterTemplate", "ListView.GroupHeaderTemplate", "TemplatedItemsList`2.GroupHeaderTemplate"];

	// Without its row, a template property is never checked, and nothing else shows that it's missing
	[Test]
	public void All_HasARowForEachTemplatePropertyOfMaui()
	{
		// Arrange
		var mauiProperties = typeof(BindableObject).Assembly.GetExportedTypes()
			.SelectMany(static type => GetTemplatePropertyNames(type).Select(name => $"{type.Name}.{name}"))
			.Distinct();

		// Act
		var rows = TemplateProperty.All.Where(static property => property.ContentTypeName is not null).Select(static property => $"{property.OwnerName}.{property.Name}");

		// Assert
		Assert.That(rows.Concat(propertiesWithoutRow), Is.EquivalentTo(mauiProperties));
	}

	static IEnumerable<string> GetTemplatePropertyNames(Type type) =>
	[
		.. type.GetProperties(declaredMembers)
			.Where(static property => IsTemplate(property.PropertyType) && property.SetMethod is { IsPublic: true })
			.Select(static property => property.Name),
		.. type.GetMethods(declaredMembers)
			.Where(static method => method.IsStatic && method.Name.StartsWith(attachedPropertySetterPrefix, StringComparison.Ordinal) && method.GetParameters() is [_, ParameterInfo value] && IsTemplate(value.ParameterType))
			.Select(static method => method.Name[attachedPropertySetterPrefix.Length..])
	];

	static bool IsTemplate(Type type) => type.IsAssignableTo(typeof(DataTemplate)) || type.IsAssignableTo(typeof(ControlTemplate));
}