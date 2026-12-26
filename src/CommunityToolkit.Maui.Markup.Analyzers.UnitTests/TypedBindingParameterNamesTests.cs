using System.Reflection;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// The typed binding analyzers read these parameters and type parameters by name, so renaming one without updating the analyzer would silently switch them off.
[TestFixture]
public class TypedBindingParameterNamesTests
{
	static readonly string[] bindingContextTypeParameterNames = ["TBindingContext", "TCommandBindingContext", "TParameterBindingContext"];

	[Test]
	public void EveryTypedBindingOverloadWithAGetterHasTheSourceParameterTheAnalyzerReads()
	{
		// Arrange
		var typedBindingMethods = GetTypedBindingMethods();

		// Act
		var methodsWithoutMatchingSource = typedBindingMethods
			.SelectMany(static method => GetBindingContextParameterPairs(method))
			.Where(static pair => !pair.HasSource)
			.Select(static pair => pair.Description)
			.ToList();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(typedBindingMethods, Is.Not.Empty);
			Assert.That(methodsWithoutMatchingSource, Is.Empty, "MCTM001 and MCTM002 skip a binding by its 'source' or 'parameterSource' parameter; keep the names, or update TypedBindingCall");
		});
	}

	[Test]
	public void EveryTypedBindingOverloadNamesItsBindingContextTypeParametersTheWayTheAnalyzerReadsThem()
	{
		// Arrange
		var typedBindingMethods = GetTypedBindingMethods();

		// Act
		var unknownTypeParameterNames = typedBindingMethods
			.SelectMany(static method => method.GetGenericArguments().Select(static argument => argument.Name))
			.Where(static name => name.EndsWith("BindingContext", StringComparison.Ordinal))
			.Where(static name => !bindingContextTypeParameterNames.Contains(name, StringComparer.Ordinal))
			.Distinct(StringComparer.Ordinal)
			.ToList();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(typedBindingMethods.SelectMany(static method => method.GetGenericArguments()).Select(static argument => argument.Name), Does.Contain("TBindingContext").And.Contain("TCommandBindingContext").And.Contain("TParameterBindingContext"));
			Assert.That(unknownTypeParameterNames, Is.Empty, "MCTM001 and MCTM002 read the type parameters named TBindingContext, TCommandBindingContext and TParameterBindingContext");
		});
	}

	static List<MethodInfo> GetTypedBindingMethods()
		=> typeof(TypedBindingExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static)
			.Concat(typeof(TypedGesturesExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static))
			.Where(static method => method.Name is "Bind" or "BindTwoWay" or "BindCommand" or "BindTapGesture" or "BindSwipeGesture")
			.ToList();

	static IEnumerable<(bool HasSource, string Description)> GetBindingContextParameterPairs(MethodInfo method)
	{
		var parameterNames = method.GetParameters().Select(static parameter => parameter.Name).ToList();

		foreach (var (getterName, sourceName) in new[] { ("getter", "source"), ("sourceProperty", "source"), ("parameterGetter", "parameterSource") })
		{
			if (parameterNames.Contains(getterName, StringComparer.Ordinal))
			{
				yield return (parameterNames.Contains(sourceName, StringComparer.Ordinal), $"{method} has '{getterName}' but no '{sourceName}'");
			}
		}
	}
}