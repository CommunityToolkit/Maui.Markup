using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// A control can declare a property again with `new`. A method for the base declaration applies to that control too, so it must set the control's own property.
static class HiddenProperties
{
	/// <param name="declarations">The public declarations of one property name, the most derived first.</param>
	/// <param name="qualifies">Whether a declaration can have a method at all.</param>
	/// <returns>The declarations that get a method, with the more derived types that the method must test for.</returns>
	public static IEnumerable<(IPropertySymbol Property, bool IsBlocked, ImmutableArray<INamedTypeSymbol> HidingTypes)> Resolve(IReadOnlyList<IPropertySymbol> declarations, Func<IPropertySymbol, bool> qualifies)
	{
		var hidingTypes = ImmutableArray.CreateBuilder<INamedTypeSymbol>();

		for (var index = 0; index < declarations.Count; index++)
		{
			var property = declarations[index];
			if (!qualifies(property))
			{
				continue;
			}

			// Its method would change a property that a more derived type hides behind something else
			var isBlocked = declarations.Take(index).Any(moreDerived => !qualifies(moreDerived) || !HaveSameType(moreDerived, property));

			if (!isBlocked && index + 1 < declarations.Count && qualifies(declarations[index + 1]) && HaveSameType(property, declarations[index + 1]))
			{
				hidingTypes.Add(property.ContainingType);
				continue;
			}

			yield return (property, isBlocked, hidingTypes.ToImmutable());
			hidingTypes.Clear();
		}
	}

	static bool HaveSameType(IPropertySymbol first, IPropertySymbol second) => SymbolEqualityComparer.Default.Equals(first.Type, second.Type);
}