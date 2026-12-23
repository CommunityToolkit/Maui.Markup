using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A typed binding in a view that a DataTemplate subclass creates, and the constructors that create that view.</summary>
readonly record struct TemplateSubclassBinding(ImmutableArray<IMethodSymbol> Constructors, string MethodName, TypedBindingContextUse Use);

/// <summary>A new DataTemplate subclass placed as an ItemTemplate, and the item it gets there.</summary>
readonly record struct TemplateSubclassPlacement(IMethodSymbol Constructor, Location CreationLocation, string PlacedInTypeName, ProvenBindingContext ItemContext);

/// <summary>A binding that can't take the items of any placement of its template: the binding is the mistake.</summary>
readonly record struct WrongTemplateBinding(TemplateSubclassBinding Binding, IReadOnlyList<TemplateSubclassPlacement> Placements);

/// <summary>A placement whose items some bindings of the template can never take, although the template's other placements fit or may fit them: the placement is the mistake.</summary>
readonly record struct WrongTemplatePlacement(TemplateSubclassPlacement Placement, IReadOnlyList<TemplateSubclassBinding> Bindings);

/// <summary>
/// Checks the bindings of DataTemplate subclasses against the items each placement gives them. The template and the page that uses it
/// are usually in different files, and an analyzer reads one file's semantic model at a time, so each file adds what it proves and the check runs when the compilation ends.
/// </summary>
sealed class TemplateSubclassChecker
{
	readonly ConcurrentQueue<TemplateSubclassBinding> bindings = new();
	readonly ConcurrentQueue<TemplateSubclassPlacement> placements = new();
	readonly ConcurrentQueue<IMethodSymbol> constructorsPlacedWithUnprovenItems = new();

	public void AddBinding(TemplateSubclassBinding binding) => bindings.Enqueue(binding);

	public void AddPlacement(TemplateSubclassPlacement placement) => placements.Enqueue(placement);

	public void AddPlacementWithUnprovenItems(IMethodSymbol constructor) => constructorsPlacedWithUnprovenItems.Enqueue(constructor.OriginalDefinition);

	public (IReadOnlyList<WrongTemplateBinding> Bindings, IReadOnlyList<WrongTemplatePlacement> Placements) FindMismatches(Compilation compilation, CancellationToken cancellationToken)
	{
		var placementsByConstructor = OrderByPosition(placements, static placement => placement.CreationLocation)
			.ToLookup(static placement => placement.Constructor.OriginalDefinition, SymbolEqualityComparer.Default);
		var constructorsWithUnprovenItems = new HashSet<ISymbol>(constructorsPlacedWithUnprovenItems, SymbolEqualityComparer.Default);

		var wrongBindings = new List<WrongTemplateBinding>();
		var wrongPlacements = new List<(TemplateSubclassPlacement Placement, TemplateSubclassBinding Binding)>();

		foreach (var binding in OrderByPosition(bindings, static binding => binding.Use.TypeLocation))
		{
			cancellationToken.ThrowIfCancellationRequested();

			var templatePlacements = binding.Constructors.SelectMany(constructor => placementsByConstructor[constructor]).ToList();
			var mismatchedPlacements = templatePlacements.Where(placement => !compilation.ClassifyConversion(placement.ItemContext.Type, binding.Use.BindingContextType).Exists).ToList();

			if (mismatchedPlacements.Count is 0)
			{
				continue;
			}

			var mayFitAnotherPlacement = mismatchedPlacements.Count < templatePlacements.Count || binding.Constructors.Any(constructorsWithUnprovenItems.Contains);
			if (!mayFitAnotherPlacement)
			{
				wrongBindings.Add(new(binding, mismatchedPlacements));
			}
			else
			{
				wrongPlacements.AddRange(mismatchedPlacements.Select(placement => (placement, binding)));
			}
		}

		return (wrongBindings, wrongPlacements
			.GroupBy(static mismatch => mismatch.Placement.CreationLocation)
			.Select(static mismatches => new WrongTemplatePlacement(mismatches.First().Placement, mismatches.Select(static mismatch => mismatch.Binding).ToList()))
			.ToList());
	}

	// Files are analyzed at the same time, so the order facts arrive in changes from build to build.
	static IEnumerable<TFact> OrderByPosition<TFact>(IEnumerable<TFact> facts, Func<TFact, Location> getLocation)
		=> facts
			.OrderBy(fact => getLocation(fact).SourceTree?.FilePath, StringComparer.Ordinal)
			.ThenBy(fact => getLocation(fact).SourceSpan.Start);
}