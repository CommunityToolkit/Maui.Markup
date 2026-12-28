using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class CallBindingTests
{
	// Nullability and default values are left out on purpose: relaxing them doesn't change what a call binds to
	static readonly SymbolDisplayFormat typeFormat = new(
		typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
		genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
		miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

	static readonly Lazy<(Compilation Compilation, IReadOnlyList<Call> Calls)> boundCalls = new(BindCallShapes);

	[Test]
	public void EveryCallShape_BindsToTheMethodInTheSnapshot()
	{
		// Arrange
		var bindings = new StringBuilder();
		var currentUsing = "";

		// Act
		foreach (var call in boundCalls.Value.Calls)
		{
			if (call.UsingDirective != currentUsing)
			{
				currentUsing = call.UsingDirective;
				bindings.Append('[').Append(currentUsing).Append("]\n");
			}

			bindings.Append(call.Statement).Append(" => ").Append(Describe(call.Method)).Append('\n');
		}

		// Assert
		Snapshot.AssertMatches("CallBindings.txt", bindings.ToString());
	}

	[Test]
	public void CallShapes_CoverEveryPublicMethod()
	{
		// Arrange
		var markupAssembly = boundCalls.Value.Compilation.GetTypeByMetadataName("CommunityToolkit.Maui.Markup.VisualElementExtensions")?.ContainingAssembly
			?? throw new InvalidOperationException("Markup isn't referenced");
		var calledMethods = new HashSet<ISymbol>(boundCalls.Value.Calls.Select(static call => call.Method), SymbolEqualityComparer.Default);

		// Act
		var uncalledMethods = GetPublicTypes(markupAssembly.GlobalNamespace)
			.SelectMany(static type => type.GetMembers().OfType<IMethodSymbol>())
			.Where(static method => method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public })
			.Where(method => !calledMethods.Contains(method) && !IsGeneratedEventMethod(method))
			.Select(Describe);

		// Assert
		Assert.That(uncalledMethods, Is.Empty, "Add a call for each of these methods to Snapshots/CallShapes.txt, or a MarkupSkip row to MarkupSetters.cs for a property that Markup shouldn't have a method for");
	}

	[Test]
	public void CallShapes_CoverEveryAlignmentMethodOfMauisControls()
	{
		// Arrange
		string[] controls = ["Editor", "Entry", "EntryCell", "Label", "Picker", "SearchBar"];
		string[] mainMethods = ["TextStart", "TextCenterHorizontal", "TextEnd", "TextJustify", "TextTop", "TextCenterVertical", "TextBottom", "TextCenter"];
		string[] directions = ["LeftToRight", "RightToLeft"];
		var expected = controls.SelectMany(control => mainMethods.Select(method => $"CommunityToolkit.Maui.Markup.{method}({control})")
			.Concat(directions.SelectMany(direction => new[] { $"CommunityToolkit.Maui.Markup.{direction}.TextLeft({control})", $"CommunityToolkit.Maui.Markup.{direction}.TextRight({control})" })));

		// Act
		var actual = boundCalls.Value.Calls.Where(static call => call.Method.Name.StartsWith("Text", StringComparison.Ordinal) && call.Method.Parameters.Length is 1)
			.Select(static call => $"{call.Method.ContainingNamespace}.{call.Method.Name}({GetReceiverTypeName(call.Method)})")
			.ToList();

		// Assert
		Assert.That(expected.Except(actual, StringComparer.Ordinal), Is.Empty);
	}

	// All events have the same overloads, so CallShapes.txt has one event of each kind and EventMethodTests runs every method
	static bool IsGeneratedEventMethod(IMethodSymbol method) => method is { Parameters: [_, { Type.TypeKind: TypeKind.Delegate }] }
		&& method.Name.StartsWith("On", StringComparison.Ordinal)
		&& method.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "GeneratedCodeAttribute");

	static string GetReceiverTypeName(IMethodSymbol method) => method.Parameters[0].Type switch
	{
		ITypeParameterSymbol typeParameter => typeParameter.ConstraintTypes[0].Name,
		var type => type.Name
	};

	static string Describe(IMethodSymbol method)
	{
		var typeParameters = method.TypeParameters.Length is 0 ? "" : $"<{string.Join(", ", method.TypeParameters.Select(static parameter => parameter.Name))}>";
		var parameters = method.Parameters.Select((parameter, index) =>
			$"{(index is 0 && method.IsExtensionMethod ? "this " : "")}{(parameter.IsParams ? "params " : "")}{parameter.Type.ToDisplayString(typeFormat)} {parameter.Name}");

		return $"{method.ContainingType.ToDisplayString(typeFormat)}.{method.Name}{typeParameters}({string.Join(", ", parameters)})";
	}

	static IEnumerable<INamedTypeSymbol> GetPublicTypes(INamespaceOrTypeSymbol container)
	{
		foreach (var member in container.GetMembers())
		{
			if (member is INamespaceSymbol namespaceSymbol)
			{
				foreach (var type in GetPublicTypes(namespaceSymbol))
				{
					yield return type;
				}
			}
			else if (member is INamedTypeSymbol { DeclaredAccessibility: Accessibility.Public } type)
			{
				yield return type;

				foreach (var nestedType in GetPublicTypes(type))
				{
					yield return nestedType;
				}
			}
		}
	}

	static (Compilation, IReadOnlyList<Call>) BindCallShapes()
	{
		var statements = new List<(string UsingDirective, string Statement)>();
		var usingDirective = "";

		foreach (var line in Snapshot.Read("CallShapes.txt").Split('\n'))
		{
			if (line.StartsWith('['))
			{
				usingDirective = line.Trim('[', ']');
			}
			else if (line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal))
			{
				statements.Add((usingDirective, line));
			}
		}

		// A file for each using directive, and a method for each statement, so that local names don't clash
		var callFiles = statements.Select(static (statement, index) => (statement, index))
			.GroupBy(static pair => pair.statement.UsingDirective)
			.Select((section, sectionIndex) => GeneratorTestHost.Parse(
				$"{section.Key}\nstatic partial class Calls\n{{\n{string.Concat(section.Select(static pair => $"static void Call{pair.index}() {{ {pair.statement.Statement} }}\n"))}}}\n",
				$"Calls{sectionIndex}.cs"));

		var compilation = GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse(Snapshot.Read("CallFixtures.txt"), "CallFixtures.cs"), .. callFiles]);
		var (output, _) = GeneratorTestHost.Run(compilation);

		var errors = output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(static diagnostic => diagnostic.ToString()).ToList();
		Assert.That(errors, Is.Empty, "Each call in Snapshots/CallShapes.txt must keep compiling, because apps can make it too. Change one only for a method that hasn't shipped, or for a planned breaking change.");

		var calls = new Call?[statements.Count];
		foreach (var syntaxTree in output.SyntaxTrees.Where(static tree => tree.FilePath.StartsWith("Calls", StringComparison.Ordinal) && tree.FilePath.EndsWith(".cs", StringComparison.Ordinal) && tree.FilePath != "CallFixtures.cs"))
		{
			var semanticModel = output.GetSemanticModel(syntaxTree);
			foreach (var declaration in syntaxTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
			{
				var index = int.Parse(declaration.Identifier.Text.AsSpan("Call".Length), System.Globalization.CultureInfo.InvariantCulture);

				// The outermost call of the statement, or the method group when the statement makes no call
				var expression = (ExpressionSyntax?)declaration.DescendantNodes().OfType<InvocationExpressionSyntax>().FirstOrDefault()
					?? declaration.DescendantNodes().OfType<MemberAccessExpressionSyntax>().First();
				var symbol = semanticModel.GetSymbolInfo(expression).Symbol as IMethodSymbol ?? throw new InvalidOperationException($"No method is called by: {statements[index].Statement}");

				calls[index] = new Call(statements[index].UsingDirective, statements[index].Statement, (symbol.ReducedFrom ?? symbol).OriginalDefinition);
			}
		}

		return (output, [.. calls.Select(static call => call ?? throw new InvalidOperationException("A call shape wasn't bound"))]);
	}

	sealed record Call(string UsingDirective, string Statement, IMethodSymbol Method);
}