using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM007 leaves a list alone when a later child reads one of these from an earlier child, so InitializerConversionFinder names the same properties.</summary>
[TestFixture, NonParallelizable]
public class AddedChildPropertiesTests
{
	[Test]
	public void AddToLayout_EveryMauiView_ChangesOnlyThePropertiesTheFinderNames()
	{
		// Arrange
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		var viewTypes = typeof(Label).Assembly.GetExportedTypes()
			.Where(static type => type.IsSubclassOf(typeof(View)) && type is { IsAbstract: false, ContainsGenericParameters: false } && type.GetConstructor(Type.EmptyTypes) is not null && type.Namespace is not "Microsoft.Maui.Controls.Compatibility")
			.ToList();
		var changedNames = new SortedSet<string>(StringComparer.Ordinal);

		// Act
		foreach (var viewType in viewTypes)
		{
			var view = (View)Activator.CreateInstance(viewType)!;
			var before = ReadProperties(view);
			// Some properties, such as Shape.StrokeDashPattern, create a new object at each read
			var stableNames = ReadProperties(view).Where(entry => Equals(entry.Value, before[entry.Key])).Select(static entry => entry.Key).ToHashSet(StringComparer.Ordinal);
			new Grid { BindingContext = "view model", IsEnabled = false, InputTransparent = true, FlowDirection = Microsoft.Maui.FlowDirection.RightToLeft, IsVisible = false, Opacity = 0.5 }.Children.Add(view);
			changedNames.UnionWith(ReadProperties(view).Where(entry => stableNames.Contains(entry.Key) && !Equals(entry.Value, before[entry.Key])).Select(static entry => entry.Key));
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(viewTypes, Has.Count.GreaterThan(40));
			Assert.That(changedNames, Is.EquivalentTo(new[] { "BindingContext", "InputTransparent", "IsEnabled", "Parent" }));
		}
	}

	static Dictionary<string, object?> ReadProperties(View view) => view.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
		.Where(static property => property.CanRead && property.GetIndexParameters().Length is 0 && property.GetCustomAttribute<ObsoleteAttribute>() is null && property.GetCustomAttribute<System.ComponentModel.EditorBrowsableAttribute>() is null)
		.DistinctBy(static property => property.Name, StringComparer.Ordinal)
		.ToDictionary(static property => property.Name, property => ReadValue(property, view), StringComparer.Ordinal);

	static object? ReadValue(PropertyInfo property, View view)
	{
		try
		{
			return property.GetValue(view);
		}
		catch (TargetInvocationException exception)
		{
			return exception.InnerException?.GetType();
		}
	}
}