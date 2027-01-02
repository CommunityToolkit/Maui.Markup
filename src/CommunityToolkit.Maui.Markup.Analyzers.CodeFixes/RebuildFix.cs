using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The change that gets a class with <c>[RebuildOnHotReload]</c> past the reason why it isn't rebuilt</summary>
sealed record RebuildFix(string Title, string EquivalenceKey, Solution ChangedSolution)
{
	const int maximumSteps = 20;

	public static async Task<RebuildFix?> FindFixAsync(Project project, string classId, CancellationToken cancellationToken)
	{
		if (await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not Compilation compilation
			|| DocumentationCommentId.GetFirstSymbolForDeclarationId(classId, compilation) is not INamedTypeSymbol type
			|| RebuildAnalysis.Analyze(type, compilation, cancellationToken).Failure is not RebuildFailure failure)
		{
			return null;
		}

		var solution = project.Solution;
		var reason = failure.Reason;
		var title = "";
		var equivalenceKey = "";

		// One step per value: the analysis names one reason at a time, so a class can need several steps
		for (var step = 0; step < maximumSteps; step++)
		{
			var changes = new SourceChanges();
			if (!TryCreateChanges(type, compilation, failure, changes, out title, out equivalenceKey, cancellationToken)
				|| await changes.ApplyAsync(solution, cancellationToken).ConfigureAwait(false) is not Solution changedSolution
				|| changedSolution.GetProject(project.Id) is not Project changedProject
				|| await changedProject.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not Compilation changedCompilation
				|| DocumentationCommentId.GetFirstSymbolForDeclarationId(classId, changedCompilation) is not INamedTypeSymbol changedType
				|| (equivalenceKey is RebuildOnHotReloadCodeFixProvider.RemoveFileEquivalenceKey && ChangesOtherFiles(failure.Symbols.FirstOrDefault() as INamedTypeSymbol ?? type, compilation, changedCompilation, cancellationToken)))
			{
				return null;
			}

			var result = RebuildAnalysis.Analyze(changedType, changedCompilation, cancellationToken);
			solution = changedSolution;

			// Moving the UI into a method must give a rebuild at once, because nothing else is left to fix after it
			var isFixed = reason is RebuildFailureReason.SetBindingWithLambda
				? result.Copy is not null
				: result.Failure?.Reason != reason;

			if (isFixed)
			{
				return await HasNewErrorsAsync(project.Solution, solution, cancellationToken).ConfigureAwait(false)
					? null
					: new(title, equivalenceKey, solution);
			}

			if (result.Failure is not RebuildFailure next || next.MessageArguments.SequenceEqual(failure.MessageArguments, StringComparer.Ordinal))
			{
				return null;
			}

			(compilation, type, failure) = (changedCompilation, changedType, next);
		}

		return null;
	}

	static bool TryCreateChanges(INamedTypeSymbol type, Compilation compilation, RebuildFailure failure, SourceChanges changes, [NotNullWhen(true)] out string? title, [NotNullWhen(true)] out string? equivalenceKey, CancellationToken cancellationToken)
	{
		(title, equivalenceKey) = failure.Reason switch
		{
			RebuildFailureReason.NotPartial when TryAddPartial(type, changes, cancellationToken) => (CodeFixResources.AddPartialTitle, RebuildOnHotReloadCodeFixProvider.AddPartialEquivalenceKey),
			RebuildFailureReason.FileLocalClass when TryRemoveFile(type, changes, cancellationToken) => (CodeFixResources.RemoveFileTitle, RebuildOnHotReloadCodeFixProvider.RemoveFileEquivalenceKey),
			RebuildFailureReason.FileLocalTypeUsed when failure.Symbols is [INamedTypeSymbol used] && TryRemoveFile(used, changes, cancellationToken) => (CodeFixResources.RemoveFileTitle, RebuildOnHotReloadCodeFixProvider.RemoveFileEquivalenceKey),
			RebuildFailureReason.KeepInField when TryKeepInFields(type, compilation, failure, changes, cancellationToken) => (CodeFixResources.KeepInFieldTitle, RebuildOnHotReloadCodeFixProvider.KeepInFieldEquivalenceKey),
			RebuildFailureReason.ViewInHandler when TryKeepViewInField(type, compilation, failure, changes, cancellationToken) => (CodeFixResources.KeepViewInFieldTitle, RebuildOnHotReloadCodeFixProvider.KeepViewInFieldEquivalenceKey),
			RebuildFailureReason.SetBindingWithLambda when TryMoveIntoMethod(type, compilation, failure, changes, cancellationToken) => (CodeFixResources.MoveContentIntoMethodTitle, RebuildOnHotReloadCodeFixProvider.MoveIntoMethodEquivalenceKey),
			RebuildFailureReason.BaseClassWithoutAttribute when failure.BaseClass is INamedTypeSymbol baseClass && TryAddAttribute(baseClass.OriginalDefinition, compilation, changes, cancellationToken) => (CodeFixResources.AddAttributeToBaseClassTitle, RebuildOnHotReloadCodeFixProvider.AddAttributeToBaseClassEquivalenceKey),
			_ => (null, null)
		};

		return title is not null && equivalenceKey is not null;
	}

	static bool TryKeepInFields(INamedTypeSymbol type, Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		var fields = new FieldRewrite(type, compilation, changes, cancellationToken);
		if (!fields.TryKeep(failure.Symbols, out _))
		{
			return false;
		}

		fields.AddFields();
		fields.AddAssignments();
		return true;
	}

	static bool TryKeepViewInField(INamedTypeSymbol type, Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		var fields = new FieldRewrite(type, compilation, changes, cancellationToken);
		if (failure.Symbols is not [ILocalSymbol local] || !fields.TryTurnIntoField(local))
		{
			return false;
		}

		fields.AddFields();
		return true;
	}

	static bool TryMoveIntoMethod(INamedTypeSymbol type, Compilation compilation, RebuildFailure failure, SourceChanges changes, CancellationToken cancellationToken)
	{
		if (failure.Constructor is not ConstructorDeclarationSyntax constructor)
		{
			return false;
		}

		// The declarations of fields and properties stay where they are
		var statements = failure.CopiedNodes.Where(node => node.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() == constructor).Select(GetWholeStatement).ToList();
		if (statements.Count is 0
			// The method returns the value of this.BindingContext(vm).Content(grid), and the other calls stay in the constructor
			|| statements.Take(statements.Count - 1).Any(static node => node is ArgumentListSyntax)
			|| statements[statements.Count - 1] is ArgumentListSyntax { Parent: not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Content" } } }
			// Moving such a line would break its #if or #region
			|| statements.Any(static node => node.GetLeadingTrivia().Any(static trivia => trivia.IsDirective))
			// A return would end the method instead of the constructor
			|| statements.Any(static node => node.DescendantNodesAndSelf(static child => child is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Any())
			|| !CanRunAfterTheOthers(statements, constructor, failure.StatementsSharingMembers))
		{
			return false;
		}

		var fields = new FieldRewrite(type, compilation, changes, cancellationToken);

		// A local whose declaration moves can't keep its value in the constructor
		if (failure.Symbols.OfType<ILocalSymbol>().Any(local => local.DeclaringSyntaxReferences
				.Any(reference => statements.Any(node => node.SyntaxTree == reference.SyntaxTree && node.Span.Contains(reference.Span))))
			|| !fields.TryKeep(failure.Symbols, out var replacements))
		{
			return false;
		}

		foreach (var kept in failure.KeptValues)
		{
			replacements[kept.Key] = kept.Value;
		}

		fields.AddFields();
		fields.AddAssignments(constructor);
		fields.GetRewrite(constructor).MoveIntoMethod(statements, fields.GetAssignments(constructor), replacements, fields.GetAssignedMembers(statements));
		return true;
	}

	// The analysis names the arguments of this.Content(grid); because the same chain can have more calls
	static SyntaxNode GetWholeStatement(SyntaxNode node) =>
		node is ArgumentListSyntax { Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } } call } && call.Parent is StatementSyntax ? call.Parent
		: node;

	// The statements run at the place of the last one, so those in between must not depend on when that is
	static bool CanRunAfterTheOthers(List<SyntaxNode> statements, ConstructorDeclarationSyntax constructor, ImmutableArray<SyntaxNode> statementsSharingMembers)
	{
		if (constructor.Body is not BlockSyntax body || statements.Count is 1)
		{
			return true;
		}

		var last = statements[statements.Count - 1];

		return body.Statements
				.SkipWhile(statement => statement != statements[0])
				.TakeWhile(statement => !statement.Contains(last))
				.Where(statement => !statements.Contains(statement))
				.All(statement => !statementsSharingMembers.Contains(statement)
					&& statement is LocalDeclarationStatementSyntax or ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } })
			&& GetArgumentsOfEarlierCalls(last).All(arguments => !statementsSharingMembers.Contains(arguments) && !arguments.Arguments.Any(static argument => argument.Expression is AnonymousFunctionExpressionSyntax));
	}

	// (vm) and (false) for this.BindingContext(vm).NavigationPageHasNavigationBar(false).Content(grid)
	static IEnumerable<ArgumentListSyntax> GetArgumentsOfEarlierCalls(SyntaxNode last)
	{
		for (var call = last.Parent; last is ArgumentListSyntax && call is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax earlier } }; call = earlier)
		{
			yield return earlier.ArgumentList;
		}
	}

	// Without file, every file of the project sees the type and its extension methods. Another file with the same name can then mean this type, or no longer compile
	static bool ChangesOtherFiles(INamedTypeSymbol type, Compilation compilation, Compilation changedCompilation, CancellationToken cancellationToken)
	{
		// Only a type that isn't nested can be a file type
		while (type.ContainingType is INamedTypeSymbol containingType)
		{
			type = containingType;
		}

		var names = new HashSet<string>(StringComparer.Ordinal) { type.Name };
		if (type.IsStatic)
		{
			names.UnionWith(type.GetMembers().Where(static member => member is IMethodSymbol { IsExtensionMethod: true }).Concat(type.GetTypeMembers().SelectMany(static extensionBlock => extensionBlock.GetMembers())).Select(static member => member.Name));
		}

		return compilation.SyntaxTrees.Where(changedCompilation.ContainsSyntaxTree).Any(tree =>
		{
			var uses = tree.GetRoot(cancellationToken).DescendantNodes().OfType<SimpleNameSyntax>().Where(name => names.Contains(name.Identifier.ValueText)).ToList();
			return uses.Count > 0 && !GetMeanings(compilation).SequenceEqual(GetMeanings(changedCompilation), StringComparer.Ordinal);

			IEnumerable<string?> GetMeanings(Compilation current)
			{
#pragma warning disable RS1030 // A code fix, not an analyzer
				var model = current.GetSemanticModel(tree);
#pragma warning restore RS1030
				return uses.Select(name => GetId(model.GetSymbolInfo(name, cancellationToken).Symbol));
			}
		});

		static string? GetId(ISymbol? symbol) => ((symbol as IMethodSymbol)?.ReducedFrom ?? symbol)?.OriginalDefinition.GetDocumentationCommentId();
	}

	static async Task<bool> HasNewErrorsAsync(Solution solution, Solution changedSolution, CancellationToken cancellationToken)
	{
		foreach (var documentId in changedSolution.GetChanges(solution).GetProjectChanges().SelectMany(static changes => changes.GetChangedDocuments()))
		{
			var errorCount = await CountErrorsAsync(solution, documentId, cancellationToken).ConfigureAwait(false);
			if (await CountErrorsAsync(changedSolution, documentId, cancellationToken).ConfigureAwait(false) > errorCount)
			{
				return true;
			}
		}

		return false;

		static async Task<int> CountErrorsAsync(Solution solution, DocumentId documentId, CancellationToken cancellationToken) =>
			solution.GetDocument(documentId) is Document document && await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is SemanticModel model
				? model.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
				: 0;
	}

	static IEnumerable<BaseTypeDeclarationSyntax> GetDeclarations(INamedTypeSymbol type, CancellationToken cancellationToken)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			foreach (var reference in current.DeclaringSyntaxReferences)
			{
				if (reference.GetSyntax(cancellationToken) is BaseTypeDeclarationSyntax declaration)
				{
					yield return declaration;
				}
			}
		}
	}

	static bool TryAddPartial(INamedTypeSymbol type, SourceChanges changes, CancellationToken cancellationToken)
	{
		foreach (var declaration in GetDeclarations(type, cancellationToken).OfType<TypeDeclarationSyntax>().Where(static declaration => !declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
		{
			changes.Add(declaration.SyntaxTree, new TextSpan(declaration.Keyword.SpanStart, 0), "partial ");
		}

		return true;
	}

	static bool TryRemoveFile(INamedTypeSymbol type, SourceChanges changes, CancellationToken cancellationToken)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			// Without file, two types of one name would be one type or wouldn't compile
			if (current.IsFileLocal && current.ContainingNamespace.GetTypeMembers(current.Name, current.Arity).Length > 1)
			{
				return false;
			}
		}

		foreach (var declaration in GetDeclarations(type, cancellationToken))
		{
			foreach (var modifier in declaration.Modifiers.Where(static modifier => modifier.IsKind(SyntaxKind.FileKeyword)))
			{
				changes.Add(declaration.SyntaxTree, TextSpan.FromBounds(modifier.SpanStart, modifier.GetNextToken().SpanStart), "");
			}
		}

		return true;
	}

	static bool TryAddAttribute(INamedTypeSymbol baseClass, Compilation compilation, SourceChanges changes, CancellationToken cancellationToken)
	{
		if (baseClass.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is not ClassDeclarationSyntax declaration
			|| !compilation.ContainsSyntaxTree(declaration.SyntaxTree)
			|| compilation.GetTypeByMetadataName(RebuildAnalysis.AttributeName) is not INamedTypeSymbol attribute)
		{
			return false;
		}

		var text = declaration.SyntaxTree.GetText(cancellationToken);
		var firstLine = text.Lines[0];
		var newLine = firstLine.EndIncludingLineBreak > firstLine.End ? text.ToString(TextSpan.FromBounds(firstLine.End, firstLine.EndIncludingLineBreak)) : "\n";
		var line = text.ToString(text.Lines.GetLineFromPosition(declaration.SpanStart).Span);
		var indentation = line.Substring(0, line.Length - line.TrimStart().Length);

		// The attribute comes first, because partial can have the same position
		changes.Add(declaration.SyntaxTree, new TextSpan(declaration.SpanStart, 0), $"[RebuildOnHotReload]{newLine}{indentation}");

#pragma warning disable RS1030 // A code fix, not an analyzer
		var model = compilation.GetSemanticModel(declaration.SyntaxTree);
#pragma warning restore RS1030

		if (model.LookupNamespacesAndTypes(declaration.SpanStart, name: attribute.Name).IsEmpty
			&& declaration.SyntaxTree.GetRoot(cancellationToken) is CompilationUnitSyntax root)
		{
			var usingDirective = $"using {attribute.ContainingNamespace.ToDisplayString()};{newLine}";
			if (root.Usings.LastOrDefault() is UsingDirectiveSyntax last)
			{
				changes.Add(declaration.SyntaxTree, new TextSpan(last.FullSpan.End, 0), usingDirective);
			}
			else
			{
				changes.Add(declaration.SyntaxTree, new TextSpan(root.Members[0].SpanStart, 0), usingDirective + newLine);
			}
		}

		return TryAddPartial(baseClass, changes, cancellationToken);
	}
}