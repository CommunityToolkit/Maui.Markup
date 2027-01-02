using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Changes a constructor as text, so that everything it doesn't touch stays as the developer wrote it</summary>
sealed class ConstructorRewrite
{
	readonly SourceChanges changes;
	readonly CancellationToken cancellationToken;
	readonly SourceText text;
	readonly string newLine;
	readonly string memberIndentation;
	readonly string indentationUnit;

	public ConstructorRewrite(Compilation compilation, ConstructorDeclarationSyntax constructor, SourceChanges changes, CancellationToken cancellationToken)
	{
		Constructor = constructor;
		Declaration = (ClassDeclarationSyntax)(constructor.Parent ?? throw new ArgumentException("The constructor has no class.", nameof(constructor)));
		this.changes = changes;
		this.cancellationToken = cancellationToken;

#pragma warning disable RS1030 // A code fix, not an analyzer
		Model = compilation.GetSemanticModel(constructor.SyntaxTree);
#pragma warning restore RS1030

		text = constructor.SyntaxTree.GetText(cancellationToken);
		var firstLine = text.Lines[0];
		newLine = firstLine.EndIncludingLineBreak > firstLine.End ? text.ToString(TextSpan.FromBounds(firstLine.End, firstLine.EndIncludingLineBreak)) : "\n";

		memberIndentation = GetIndentation(constructor.SpanStart);
		var classIndentation = GetIndentation(Declaration.SpanStart);
		indentationUnit = memberIndentation.Length > classIndentation.Length && memberIndentation.StartsWith(classIndentation, StringComparison.Ordinal)
			? memberIndentation.Substring(classIndentation.Length)
			: "\t";
	}

	public ConstructorDeclarationSyntax Constructor { get; }

	public ClassDeclarationSyntax Declaration { get; }

	public SemanticModel Model { get; }

	public static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None ? name : $"@{name}";

	public void AddFields(IReadOnlyCollection<string> declarations)
	{
		if (declarations.Count is 0)
		{
			return;
		}

		var block = string.Join(newLine, declarations.Select(declaration => memberIndentation + declaration));
		var fieldsOfClass = Declaration.Members.OfType<FieldDeclarationSyntax>().ToList();
		var lastField = fieldsOfClass.LastOrDefault(static field => !field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword)) ?? fieldsOfClass.LastOrDefault();
		if (lastField is not null && !IsUnderOtherCondition(lastField))
		{
			AddLinesAfter(lastField.GetLastToken(), block);
		}
		else
		{
			AddLinesAfter(Declaration.OpenBraceToken, block + newLine);
		}
	}

	/// <summary>Adds a line after a statement of the constructor</summary>
	public void AddStatementAfter(StatementSyntax statement, string added)
	{
		var end = statement.FullSpan.End;
		var isOnItsOwnLine = statement.GetTrailingTrivia().Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));

		changes.Add(Constructor.SyntaxTree, new TextSpan(end, 0), isOnItsOwnLine ? GetIndentation(statement.SpanStart) + added + newLine : added + " ");
	}

	/// <summary>Adds statements at the start of the constructor, and applies the replacements to its body</summary>
	public void AddAssignments(IReadOnlyList<string> assignments, List<(TextSpan Span, string Text)> replacements)
	{
		var bodyIndentation = memberIndentation + indentationUnit;

		if (assignments.Count > 0 && Constructor.ExpressionBody is ArrowExpressionClauseSyntax arrow)
		{
			// An expression body holds one expression, so it becomes a block
			var expression = Indent(arrow.Expression.Span, replacements, memberIndentation, bodyIndentation);
			var header = Constructor.ParameterList.Span.End;
			if (Constructor.Initializer is ConstructorInitializerSyntax initializer)
			{
				header = initializer.Span.End;
			}

			var block = new StringBuilder().Append(newLine).Append(memberIndentation).Append('{').Append(newLine);
			foreach (var line in assignments.Append($"{expression};"))
			{
				block.Append(bodyIndentation).Append(line).Append(newLine);
			}

			block.Append(memberIndentation).Append('}');
			changes.Add(Constructor.SyntaxTree, TextSpan.FromBounds(header, Constructor.SemicolonToken.Span.End), block.ToString());
			return;
		}

		foreach (var replacement in replacements)
		{
			changes.Add(Constructor.SyntaxTree, replacement.Span, replacement.Text);
		}

		if (assignments.Count > 0 && Constructor.Body is BlockSyntax body)
		{
			var isOneLine = body.Statements.Count > 0 && text.Lines.GetLineFromPosition(body.OpenBraceToken.SpanStart).LineNumber == text.Lines.GetLineFromPosition(body.Statements[0].SpanStart).LineNumber;
			if (isOneLine)
			{
				changes.Add(Constructor.SyntaxTree, new TextSpan(body.OpenBraceToken.Span.End, 0), string.Concat(assignments.Select(static assignment => $" {assignment}")));
			}
			else
			{
				AddLinesAfter(body.OpenBraceToken, string.Join(newLine, assignments.Select(assignment => bodyIndentation + assignment)));
			}
		}
	}

	/// <summary>
	/// Moves the statements that build the UI into a method that the constructor calls in the place of the last one.
	/// A single <c>Content = ...</c> or <c>this.Content(...)</c> stays in the constructor, and the method returns its value
	/// </summary>
	/// <param name="statements">Top-level statements of the constructor, or the expression of an expression-bodied one, in their order. The last one can be the arguments of <c>Content(...)</c> in a chain with more calls</param>
	/// <param name="assignments">Statements to add at the start of the constructor</param>
	/// <param name="assignedMembers">The members that the constructor assigned and the method assigns now. Without the attribute, the compiler warns that the constructor leaves them null</param>
	public void MoveIntoMethod(IReadOnlyList<SyntaxNode> statements, IReadOnlyList<string> assignments, Dictionary<ISymbol, string> replacements, IReadOnlyCollection<string> assignedMembers)
	{
		var name = GetFreeMethodName();
		var bodyIndentation = memberIndentation + indentationUnit;
		var statement = statements[statements.Count - 1];
		var earlier = statements.Take(statements.Count - 1).ToList();
		var areEarlierDeclarations = earlier.All(static node => node is LocalDeclarationStatementSyntax or LocalFunctionStatementSyntax);

		var expression = statement as ExpressionSyntax ?? (statement as ExpressionStatementSyntax)?.Expression;
		var content = statement is ArgumentListSyntax arguments ? arguments.Arguments[0].Expression : areEarlierDeclarations && expression is not null ? FindContent(expression) : null;
		var moved = content ?? statement;
		var call = content is null && statement is StatementSyntax ? $"{name}();" : $"{name}()";

		var returnType = content is null ? "void" : GetReturnType(content);
		var method = new StringBuilder().Append(newLine).Append(newLine).Append(memberIndentation);
		if (assignedMembers.Count > 0)
		{
			method.Append($"[{GetNameOfMemberNotNull()}({string.Join(", ", assignedMembers.Select(static member => $"nameof({Escape(member)})"))})]").Append(newLine).Append(memberIndentation);
		}

		method.Append($"{returnType} {name}()");

		if (earlier.Count is 0 && moved is ExpressionSyntax)
		{
			method.Append(" => ").Append(Move(moved, memberIndentation, replacements)).Append(';');
		}
		else
		{
			method.Append(newLine).Append(memberIndentation).Append('{').Append(newLine);
			foreach (var node in earlier)
			{
				if (node != earlier[0] && HasBlankLineBefore(node))
				{
					method.Append(newLine);
				}

				method.Append(bodyIndentation).Append(Move(node, bodyIndentation, replacements)).Append(newLine);
			}

			if (earlier.Count > 0 && HasBlankLineBefore(statement.FirstAncestorOrSelf<StatementSyntax>() ?? statement))
			{
				method.Append(newLine);
			}

			method.Append(bodyIndentation);
			if (content is not null)
			{
				method.Append("return ").Append(Move(content, bodyIndentation, replacements)).Append(';');
			}
			else
			{
				method.Append(Move(statement, bodyIndentation, replacements, withComments: false));
				if (statement is ExpressionSyntax)
				{
					method.Append(';');
				}
			}

			method.Append(newLine).Append(memberIndentation).Append('}');
		}

		changes.Add(Constructor.SyntaxTree, new TextSpan(Constructor.Span.End, 0), method.ToString());

		foreach (var node in earlier)
		{
			changes.Add(node.SyntaxTree, node.FullSpan, "");
		}

		AddAssignments(assignments, [(moved.Span, call)]);
	}

	/// <summary>The type as it can be written in this class</summary>
	public string Display(ITypeSymbol type) =>
		type.ToMinimalDisplayString(Model, Constructor.SpanStart, SymbolDisplayFormat.MinimallyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));

	// The uses of parameters and locals that live in fields now. nameof keeps its text when the member has another name
	public IEnumerable<(TextSpan Span, string Text)> FindReplacements(SyntaxNode node, Dictionary<ISymbol, string> replacements)
	{
		foreach (var name in node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
		{
			if (name.Parent is NameColonSyntax
				|| Model.GetSymbolInfo(name, cancellationToken).Symbol is not ISymbol symbol
				|| !replacements.TryGetValue(symbol, out var replacement))
			{
				continue;
			}

			if (name.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } } nameofCall })
			{
				if (!string.Equals(replacement, $"this.{Escape(symbol.Name)}", StringComparison.Ordinal))
				{
					yield return (nameofCall.Span, SyntaxFactory.Literal(symbol.Name).Text);
				}

				continue;
			}

			yield return (name.Span, replacement);
		}
	}

	public string GetIndentation(int position)
	{
		var line = text.Lines.GetLineFromPosition(position);
		var start = text.ToString(line.Span);

		return start.Substring(0, start.Length - start.TrimStart().Length);
	}

	static bool HasBlankLineBefore(SyntaxNode node) => node.GetLeadingTrivia().Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));

	// Content = grid  and  this.Content(grid)
	static ExpressionSyntax? FindContent(ExpressionSyntax expression) => expression switch
	{
		AssignmentExpressionSyntax assignment when IsContent(assignment.Left) => assignment.Right,
		InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax target, ArgumentList.Arguments: [var argument] } when IsContent(target) => argument.Expression,
		_ => null
	};

	static bool IsContent(ExpressionSyntax target) =>
		target is IdentifierNameSyntax { Identifier.Text: "Content" }
		|| target is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax, Name.Identifier.Text: "Content" };

	// In #if DEBUG, a Release build would have the assignment without the field
	bool IsUnderOtherCondition(FieldDeclarationSyntax field)
	{
		var span = field.SpanStart < Constructor.SpanStart ? TextSpan.FromBounds(field.SpanStart, Constructor.SpanStart) : TextSpan.FromBounds(Constructor.Span.End, field.Span.End);

		return Declaration.DescendantTrivia(span, descendIntoTrivia: false).Any(trivia => span.Contains(trivia.Span) && trivia.GetStructure() is ConditionalDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax or EndIfDirectiveTriviaSyntax);
	}

	// A comment at the end of the line belongs to the token
	void AddLinesAfter(SyntaxToken token, string lines)
	{
		var isLastOnLine = token.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);

		changes.Add(Constructor.SyntaxTree, new TextSpan(isLastOnLine ? token.FullSpan.End : token.Span.End, 0), isLastOnLine ? lines + newLine : newLine + lines);
	}

	string GetNameOfMemberNotNull()
	{
		const string attribute = "Attribute";
		var name = Model.Compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.MemberNotNullAttribute") is INamedTypeSymbol type ? Display(type) : "System.Diagnostics.CodeAnalysis.MemberNotNullAttribute";

		return name.EndsWith(attribute, StringComparison.Ordinal) ? name.Substring(0, name.Length - attribute.Length) : name;
	}

	string GetReturnType(ExpressionSyntax content)
	{
		var typeInfo = Model.GetTypeInfo(content, cancellationToken);
		var type = typeInfo.Type is { TypeKind: not TypeKind.Error, IsReferenceType: true, IsAnonymousType: false } contentType ? contentType : typeInfo.ConvertedType;

		return type is null ? "object" : Display(type);
	}

	string GetFreeMethodName()
	{
		var position = Constructor.Body?.CloseBraceToken.SpanStart ?? Constructor.ExpressionBody?.Expression.SpanStart ?? Constructor.SpanStart;
		var name = "Build";
		for (var number = 1; !Model.LookupSymbols(position, name: name).IsEmpty; number++)
		{
			name = FormattableString.Invariant($"Build{number}");
		}

		return name;
	}

	// The text of a node for its new place, with the comments around it
	string Move(SyntaxNode node, string indentation, Dictionary<ISymbol, string> replacements, bool withComments = true)
	{
		var isTopLevel = node is StatementSyntax && node.Parent == Constructor.Body;
		var comments = withComments && isTopLevel ? node.GetLeadingTrivia().ToFullString().TrimStart() : "";
		var trailing = withComments && isTopLevel ? node.GetTrailingTrivia().ToFullString().TrimEnd() : "";
		var start = node.SpanStart - comments.Length;
		var span = TextSpan.FromBounds(start, node.Span.End);
		// In a chain, Content(...) can have a line of its own
		var oldIndentation = GetIndentation(node.Parent is ArgumentSyntax ? node.SpanStart : node.FirstAncestorOrSelf<StatementSyntax>()?.SpanStart ?? Constructor.SpanStart);

		return Indent(span, FindReplacements(node, replacements), oldIndentation, indentation) + trailing;
	}

	// Applies the replacements inside a span and gives its further lines the new indentation. The lines of a string keep theirs, because it is part of the text
	string Indent(TextSpan span, IEnumerable<(TextSpan Span, string Text)> replacements, string oldIndentation, string indentation)
	{
		var edits = replacements.Where(replacement => span.Contains(replacement.Span))
			.Select(static replacement => new TextChange(replacement.Span, replacement.Text))
			.ToList();

		var root = Constructor.SyntaxTree.GetRoot(cancellationToken);
		foreach (var line in text.Lines.Where(line => line.Start > span.Start && line.Start < span.End))
		{
			var isInsideString = root.FindToken(line.Start).Parent?.AncestorsAndSelf()
				.Any(node => node is InterpolatedStringExpressionSyntax or LiteralExpressionSyntax && node.SpanStart < line.Start && node.Span.End > line.Start) is true;

			// A replacement can cover several lines, such as the content that a call replaces
			var isReplaced = edits.Any(edit => edit.Span.Contains(line.Start));

			if (!isInsideString && !isReplaced && text.ToString(line.Span).StartsWith(oldIndentation, StringComparison.Ordinal) && line.Span.Length > oldIndentation.Length)
			{
				edits.Add(new TextChange(new TextSpan(line.Start, oldIndentation.Length), indentation));
			}
		}

		var changed = text.WithChanges(edits.OrderBy(static edit => edit.Span.Start));
		return changed.ToString(new TextSpan(span.Start, span.Length + changed.Length - text.Length));
	}
}