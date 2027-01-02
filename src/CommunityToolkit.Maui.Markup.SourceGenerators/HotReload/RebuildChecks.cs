using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the reasons why the statements that build the UI can't run again</summary>
sealed class RebuildChecks(UiStatements ui, CodeSymbols symbols, ObjectReferenceFinder references, KeptValues keptValues)
{
	const int maximumLengthOfCodeInMessage = 60;

	readonly ImmutableArray<SyntaxNode> copiedNodes = [.. ui.Copied.Select(static statement => statement.Node)];

	public RebuildFailure? FindFailure() =>
		FindUnrepeatableCode()
		?? FindWorkThatWouldHappenTwice()
		?? FindHandlerThatWouldKeepOldView()
		?? FindBindingWithLambda()
		?? FindValueWithoutField()
		?? FindUseOfFileLocalType();

	/// <summary>The member that the copy uses for each parameter and local that it can't reach</summary>
	public ImmutableDictionary<ISymbol, string> GetKeptValues() => FindNeededValues()
		.Select(needed => (needed.Value, Member: keptValues.FindMember(needed.Value)))
		.Where(static kept => kept.Member is not null)
		.ToImmutableDictionary<(ISymbol Value, ISymbol? Member), ISymbol, string>(static kept => kept.Value, static kept => $"this.{CopyWriter.Escape(kept.Member?.Name ?? "")}", SymbolEqualityComparer.Default);

	/// <summary>Whether the code would compile in an init accessor of another file</summary>
	public bool CanBeCopied(SyntaxNode node) => node is MethodDeclarationSyntax
		|| node.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().All(name => FindFileLocalType(name) is null);

	string GetCodeForMessage(SyntaxNode site)
	{
		var code = site switch
		{
			// The handler of an event can be long, and the event says enough
			AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.AddAssignmentExpression) => $"{assignment.Left} += ...",
			// The calls before it aren't the problem, and can be long
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call when references.IsInChainWithContent(call) =>
				$"{ObjectReferenceFinder.FindStartOfChain(call)}.{access.Name}{call.ArgumentList}",
			_ => site.ToString()
		};
		var line = Regex.Replace(code, @"\s+", " ");

		return line.Length <= maximumLengthOfCodeInMessage ? line : $"{line.Substring(0, maximumLengthOfCodeInMessage)}...";
	}

	RebuildFailure CreateFailure(RebuildFailureReason reason, SyntaxNode site, string? detail, params ImmutableArray<ISymbol> values) =>
		new(reason, references.GetLocation(site), detail is null ? [symbols.NameOfType] : [symbols.NameOfType, detail])
		{
			Constructor = ui.Copied.LastOrDefault(static statement => statement.Constructor is not null)?.Constructor,
			CopiedNodes = copiedNodes,
			StatementsSharingMembers = [.. ui.SharingMembersWithCopied.Select(static statement => statement.Node)],
			Symbols = values,
			KeptValues = GetKeptValues()
		};

	RebuildFailure? FindUnrepeatableCode() => ui.Copied.SelectMany(static statement => statement.UnrepeatableCode).FirstOrDefault() is UnrepeatableCode code
		// A method of a base class can contain the code
		? CreateFailure(code.Reason, symbols.GetClassDeclarations().Any(declaration => declaration.Contains(code.Site)) ? code.Site : code.Call, GetCodeForMessage(code.Site))
		: null;

	RebuildFailure? FindWorkThatWouldHappenTwice()
	{
		foreach (var change in ui.Copied.SelectMany(static statement => statement.Changes))
		{
			if (IsHarmlessTwice(change))
			{
				continue;
			}

			return change.Handler is LaterCode handler && ui.FindCopiedLocalView(handler) is (ISymbol view, IdentifierNameSyntax use)
				? CreateFailure(RebuildFailureReason.ViewInHandler, use, view.Name, view)
				: CreateFailure(RebuildFailureReason.OtherWork, change.Call, GetCodeForMessage(change.Site));
		}

		return null;
	}

	bool IsHarmlessTwice(Change change)
	{
		// A method that sets Content runs again as a whole
		if (change.IsInContentMethod || change.Target.IsNew || ui.IsCopied(change.Target))
		{
			return true;
		}

		// The view parameter of a method that the UI calls belongs to the UI too
		var getsCopiedView = change.Given.Any(given => given.IsNew || ui.IsCopiedView(given));

		return change.Kind switch
		{
			ChangeKind.CallsForResult or ChangeKind.SetsValue => true,
			ChangeKind.CreatesState => getsCopiedView,
			ChangeKind.Calls => getsCopiedView || change.IsPageSetting,
			ChangeKind.Subscribes => change.Handler is LaterCode handler
				? ui.FindCopiedLocalView(handler) is not null && ui.OnlyChangesCopiedObjects(handler)
				: getsCopiedView,
			_ => false
		};
	}

	RebuildFailure? FindHandlerThatWouldKeepOldView()
	{
		foreach (var code in ui.NotCopied.SelectMany(static statement => statement.LaterCode))
		{
			if (ui.FindCopiedLocalView(code) is (ISymbol view, IdentifierNameSyntax use))
			{
				return CreateFailure(RebuildFailureReason.ViewInHandler, use, view.Name, view);
			}
		}

		return null;
	}

	// Comes before the check of the parameters, because the code fix that moves the UI into a method keeps them too
	RebuildFailure? FindBindingWithLambda()
	{
		var call = copiedNodes.Where(static node => node is not MethodDeclarationSyntax)
			.SelectMany(static node => node.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
			.FirstOrDefault(IsMauiBindingWithLambda);

		return call is null ? null : CreateFailure(RebuildFailureReason.SetBindingWithLambda, call, detail: null, [.. FindValuesWithoutField().Select(static needed => needed.Value)]);
	}

	bool IsMauiBindingWithLambda(InvocationExpressionSyntax call)
	{
		if (symbols.GetSymbol(call) is not IMethodSymbol symbol)
		{
			return false;
		}

		var method = (symbol.ReducedFrom ?? symbol).OriginalDefinition;
		var isMauiBinding = (method.Name, method.ContainingType.ToDisplayString()) is
			("SetBinding", "Microsoft.Maui.Controls.BindableObjectExtensions") or ("Create", "Microsoft.Maui.Controls.Binding" or "Microsoft.Maui.Controls.BindingBase");

		return isMauiBinding && method.Parameters.Any(static parameter => parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, Name: "Func" });
	}

	RebuildFailure? FindValueWithoutField()
	{
		var needed = FindValuesWithoutField().ToList();

		return needed.Count is 0
			? null
			: CreateFailure(RebuildFailureReason.KeepInField, needed[0].Use, needed[0].Value.Name, [.. needed.Select(static value => value.Value)]);
	}

	IEnumerable<(ISymbol Value, SyntaxNode Use)> FindValuesWithoutField() => FindNeededValues().Where(needed => keptValues.FindMember(needed.Value) is null);

	// The parameters of the constructor, and the state that other code uses too
	IEnumerable<(ISymbol Value, SyntaxNode Use)> FindNeededValues()
	{
		var found = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
		foreach (var used in ui.Copied.SelectMany(static statement => statement.UsedValues.OrderBy(static used => used.Value.SpanStart)))
		{
			var isNeeded = used.Key is ILocalSymbol local ? ui.NeedsMember(local) : used.Key is IParameterSymbol parameter && keptValues.NeedsMember(parameter);
			if (isNeeded && found.Add(used.Key))
			{
				yield return (used.Key, used.Value);
			}
		}
	}

	RebuildFailure? FindUseOfFileLocalType() => copiedNodes.Where(static node => node is not MethodDeclarationSyntax)
		.SelectMany(static node => node.DescendantNodesAndSelf().OfType<SimpleNameSyntax>())
		.Select(name => FindFileLocalType(name) is INamedTypeSymbol used ? CreateFailure(RebuildFailureReason.FileLocalTypeUsed, name, used.Name, used) : null)
		.FirstOrDefault(static failure => failure is not null);

	// Sizes.Title, new Header(), and also label.Big() when a file static class has the extension method
	INamedTypeSymbol? FindFileLocalType(SimpleNameSyntax name)
	{
		var symbol = symbols.GetSymbol(name);
		for (var current = symbol as INamedTypeSymbol ?? symbol?.ContainingType; current is not null; current = current.ContainingType)
		{
			if (current.IsFileLocal)
			{
				return current;
			}
		}

		return null;
	}
}