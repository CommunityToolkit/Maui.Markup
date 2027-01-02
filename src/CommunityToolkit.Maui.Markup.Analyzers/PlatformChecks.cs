using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds the platforms that code runs on. Only the <c>OperatingSystem.Is...</c> methods limit it.</summary>
static class PlatformChecks
{
	/// <summary>The diagnostic property with the condition that is true where the call works. It is missing when a condition can't help.</summary>
	public const string ConditionKey = "Condition";

	const string versionCheckSuffix = "VersionAtLeast";

	static readonly MauiPlatforms[] platforms = [MauiPlatforms.Android, MauiPlatforms.iOS, MauiPlatforms.MacCatalyst, MauiPlatforms.Windows];

	/// <summary>Gets the platform that the project is compiled for, or all of them for a project without one, such as a <c>net11.0</c> library.</summary>
	public static MauiPlatforms GetCompiledPlatforms(SyntaxTree tree)
	{
		// The .NET SDK defines the symbol that `#if ANDROID` reads, also in a project that writes its own assembly attributes
		var symbols = tree.Options.PreprocessorSymbolNames;
		var platform = platforms.FirstOrDefault(platform => symbols.Contains(platform.ToString().ToUpperInvariant(), StringComparer.Ordinal));

		return platform is MauiPlatforms.None ? MauiPlatforms.All : platform;
	}

	/// <summary>Finds the platforms whose builds compile a position, as the <c>#if</c>, <c>#elif</c> and <c>#else</c> around it say.</summary>
	public static MauiPlatforms FindPlatformsThatCompile(SyntaxTree tree, int position)
	{
		// A project without a platform compiles the code once, for all of them
		if (GetCompiledPlatforms(tree) is MauiPlatforms.All)
		{
			return MauiPlatforms.All;
		}

		var branches = FindBranches(tree, position);

		return platforms.Where(platform => branches.All(branch => CanBeCompiled(branch, GetSymbol(platform)))).Aggregate(MauiPlatforms.None, static (all, platform) => all | platform);

		static string GetSymbol(MauiPlatforms platform) => platform.ToString().ToUpperInvariant();

		static bool CanBeCompiled(DirectiveTriviaSyntax branch, string platformSymbol)
			=> !branch.GetRelatedDirectives().TakeWhile(other => other != branch).OfType<ConditionalDirectiveTriviaSyntax>().Any(other => IsTrue(other.Condition, platformSymbol) is true)
				&& (branch is not ConditionalDirectiveTriviaSyntax conditional || IsTrue(conditional.Condition, platformSymbol) is not false);

		// Another symbol, such as an app's own DESKTOP, can be defined in another platform's build, so it is null: unknown
		static bool? IsTrue(ExpressionSyntax condition, string platformSymbol) => condition switch
		{
			ParenthesizedExpressionSyntax parenthesized => IsTrue(parenthesized.Expression, platformSymbol),
			PrefixUnaryExpressionSyntax negation => !IsTrue(negation.Operand, platformSymbol),
			BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.LogicalAndExpression) => IsTrue(binary.Left, platformSymbol) & IsTrue(binary.Right, platformSymbol),
			BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.LogicalOrExpression) => IsTrue(binary.Left, platformSymbol) | IsTrue(binary.Right, platformSymbol),
			// Only == and != are left
			BinaryExpressionSyntax binary => IsTrue(binary.Left, platformSymbol) is bool left && IsTrue(binary.Right, platformSymbol) is bool right ? left == right == binary.IsKind(SyntaxKind.EqualsExpression) : null,
			IdentifierNameSyntax symbol when platforms.Any(platform => string.Equals(GetSymbol(platform), symbol.Identifier.ValueText, StringComparison.Ordinal)) => string.Equals(symbol.Identifier.ValueText, platformSymbol, StringComparison.Ordinal),
			LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.TrueLiteralExpression),
			_ => null
		};
	}

	/// <summary>Finds each <c>#if</c>, <c>#elif</c> or <c>#else</c> that a position stands in.</summary>
	public static Stack<DirectiveTriviaSyntax> FindBranches(SyntaxTree tree, int position)
	{
		var branches = new Stack<DirectiveTriviaSyntax>();
		for (var directive = ((CSharpSyntaxNode)tree.GetRoot()).GetFirstDirective(); directive is not null && directive.SpanStart < position; directive = directive.GetNextDirective())
		{
			if (directive is ElifDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax or EndIfDirectiveTriviaSyntax && branches.Count > 0)
			{
				branches.Pop();
			}

			if (directive is IfDirectiveTriviaSyntax or ElifDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax)
			{
				branches.Push(directive);
			}
		}

		return branches;
	}

	public static MauiPlatforms FindPlatformsThatRun(SyntaxNode code, ControlFlowGraph graph)
		=> platforms.Where(platform => Runs(code, graph, platform)).Aggregate(MauiPlatforms.None, static (all, platform) => all | platform);

	/// <summary>Finds the platforms on which <c>OperatingSystem.Is...</c> checks in a value make it <see langword="false"/>. A constant has no checks.</summary>
	public static MauiPlatforms FindPlatformsWhereChecksMakeFalse(IOperation value)
		=> value.ConstantValue.HasValue
			? MauiPlatforms.None
			: platforms.Where(platform => GetValueOn(value, platform) is false).Aggregate(MauiPlatforms.None, static (all, platform) => all | platform);

	/// <summary>Writes the condition with the fewest checks that is true on these platforms.</summary>
	public static string CreateCondition(MauiPlatforms platforms) => platforms switch
	{
		MauiPlatforms.Android => "OperatingSystem.IsAndroid()",
		MauiPlatforms.Windows => "OperatingSystem.IsWindows()",
		// IsIOS() is also true on Mac Catalyst
		MauiPlatforms.iOS | MauiPlatforms.MacCatalyst => "OperatingSystem.IsIOS()",
		MauiPlatforms.All & ~MauiPlatforms.Android => "!OperatingSystem.IsAndroid()",
		MauiPlatforms.All & ~MauiPlatforms.MacCatalyst => "!OperatingSystem.IsMacCatalyst()",
		MauiPlatforms.All & ~MauiPlatforms.Windows => "!OperatingSystem.IsWindows()",
		_ => throw new ArgumentOutOfRangeException(nameof(platforms), platforms, null)
	};

	/// <summary>Writes the condition that limits a reported call to the platforms where it works.</summary>
	/// <returns><see langword="null"/> when a check can't help.</returns>
	public static string? CreateLimitCondition(MauiPlatforms platformsThatRun, MauiPlatforms platformsThatWork, SyntaxTree tree, int callPosition)
		// Code that runs only where the call does nothing would never run with a check for the other platforms
		// In a chain, the call starts where the chain starts, often before the #if
		=> (platformsThatRun & platformsThatWork & FindPlatformsThatCompile(tree, callPosition)) is MauiPlatforms.None
			? null
			: CreateCondition(platformsThatWork);

	/// <summary>Creates the diagnostic properties that hand the condition to a code fix.</summary>
	public static ImmutableDictionary<string, string?> CreateProperties(string? condition)
		=> condition is null ? ImmutableDictionary<string, string?>.Empty : ImmutableDictionary<string, string?>.Empty.Add(ConditionKey, condition);

	/// <summary>Writes the platforms for a message, such as "Android and Windows".</summary>
	public static string GetDisplayNames(MauiPlatforms ignored)
	{
		if (ignored is MauiPlatforms.All)
		{
			return Resources.EveryPlatform;
		}

		var names = platforms.Where(platform => ignored.HasFlag(platform)).Select(static platform => platform is MauiPlatforms.MacCatalyst ? "Mac Catalyst" : platform.ToString()).ToList();
		var lastName = names[names.Count - 1];
		names.RemoveAt(names.Count - 1);

		return names.Count is 0 ? lastName : $"{string.Join(", ", names)} and {lastName}";
	}

	// The platform never changes while an app runs, so a check outside a lambda also holds inside it
	static bool Runs(SyntaxNode code, ControlFlowGraph graph, MauiPlatforms platform)
	{
		if (graph.LocalFunctions.FirstOrDefault(function => function.DeclaringSyntaxReferences[0].Span.Contains(code.Span)) is IMethodSymbol localFunction)
		{
			return Runs(code, graph.GetLocalFunctionControlFlowGraph(localFunction), platform);
		}

		var visitedBlocks = new HashSet<BasicBlock>();
		var nextBlocks = new Stack<BasicBlock?>([graph.Blocks[0]]);
		while (nextBlocks.Count > 0)
		{
			if (nextBlocks.Pop() is not BasicBlock block || !visitedBlocks.Add(block))
			{
				continue;
			}

			foreach (var operation in block.Operations.Append(block.BranchValue).OfType<IOperation>().SelectMany(static operation => operation.DescendantsAndSelf()))
			{
				if (code.Span.Contains(operation.Syntax.Span))
				{
					return true;
				}

				if (operation is IFlowAnonymousFunctionOperation lambda && lambda.Syntax.Span.Contains(code.Span))
				{
					return Runs(code, graph.GetAnonymousFunctionControlFlowGraph(lambda), platform);
				}
			}

			var isTrue = IsTrueOn(block.BranchValue, platform);
			// No branch leads to a catch or a finally, and a catch runs only when something in its try can throw
			var canThrow = block.Operations.Length > 0 || (block.BranchValue is not null && isTrue is null);
			for (var region = block.EnclosingRegion; region is not null; region = region.EnclosingRegion)
			{
				if (region is { Kind: ControlFlowRegionKind.Try, EnclosingRegion: ControlFlowRegion tryStatement } && (canThrow || tryStatement.Kind is ControlFlowRegionKind.TryAndFinally))
				{
					foreach (var handler in tryStatement.NestedRegions.Where(handler => handler != region))
					{
						nextBlocks.Push(graph.Blocks[handler.FirstBlockOrdinal]);
					}
				}
			}

			var jumpsWhenTrue = block.ConditionKind is ControlFlowConditionKind.WhenTrue;
			if (isTrue != !jumpsWhenTrue)
			{
				nextBlocks.Push(block.ConditionalSuccessor?.Destination);
			}

			// A block without a condition always goes on to the next one
			if (isTrue != jumpsWhenTrue || block.ConditionKind is ControlFlowConditionKind.None)
			{
				nextBlocks.Push(block.FallThroughSuccessor?.Destination);
			}
		}

		return false;
	}

	/// <returns><see langword="null"/> when the platform alone doesn't decide it.</returns>
	// The control flow graph splits a condition into branches, but a value that is passed on stays whole
	static bool? GetValueOn(IOperation value, MauiPlatforms platform) => value switch
	{
		{ ConstantValue: { HasValue: true, Value: bool constant } } => constant,
		IUnaryOperation { OperatorKind: UnaryOperatorKind.Not } negation => !GetValueOn(negation.Operand, platform),
		// & and | of bool? give the answer that one known side decides
		IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } and => GetValueOn(and.LeftOperand, platform) & GetValueOn(and.RightOperand, platform),
		IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalOr } or => GetValueOn(or.LeftOperand, platform) | GetValueOn(or.RightOperand, platform),
		IConditionalOperation { WhenFalse: IOperation whenFalse } choice => GetValueOn(choice.Condition, platform) is bool isTrue ? GetValueOn(isTrue ? choice.WhenTrue : whenFalse, platform) : null,
		_ => IsTrueOn(value, platform)
	};

	/// <returns><see langword="null"/> when the platform alone doesn't decide it.</returns>
	static bool? IsTrueOn(IOperation? condition, MauiPlatforms platform) => condition switch
	{
		IInvocationOperation { TargetMethod: { ContainingType: { Name: "OperatingSystem", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } check } => IsTrueOn(check.Name, platform),
		IIsPatternOperation { Pattern: INegatedPatternOperation { Pattern: IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: bool excluded } } } } comparison => HasValueOn(comparison.Value, platform, !excluded),
		IIsPatternOperation { Pattern: IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: bool expected } } } comparison => HasValueOn(comparison.Value, platform, expected),
		IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals, RightOperand.ConstantValue: { HasValue: true, Value: bool expected } } comparison => HasValueOn(comparison.LeftOperand, platform, expected),
		IBinaryOperation { OperatorKind: BinaryOperatorKind.NotEquals, RightOperand.ConstantValue: { HasValue: true, Value: bool excluded } } comparison => HasValueOn(comparison.LeftOperand, platform, !excluded),
		IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals, LeftOperand.ConstantValue: { HasValue: true, Value: bool expected } } comparison => HasValueOn(comparison.RightOperand, platform, expected),
		IBinaryOperation { OperatorKind: BinaryOperatorKind.NotEquals, LeftOperand.ConstantValue: { HasValue: true, Value: bool excluded } } comparison => HasValueOn(comparison.RightOperand, platform, !excluded),
		_ => null
	};

	static bool? HasValueOn(IOperation condition, MauiPlatforms platform, bool expected) => IsTrueOn(condition, platform) is bool result ? result == expected : null;

	static bool? IsTrueOn(string methodName, MauiPlatforms platform)
	{
		var checksVersion = methodName.EndsWith(versionCheckSuffix, StringComparison.Ordinal);
		MauiPlatforms? checkedPlatforms = (checksVersion ? methodName.Substring(0, methodName.Length - versionCheckSuffix.Length) : methodName) switch
		{
			"IsAndroid" => MauiPlatforms.Android,
			"IsIOS" => MauiPlatforms.iOS | MauiPlatforms.MacCatalyst,
			"IsMacCatalyst" => MauiPlatforms.MacCatalyst,
			"IsWindows" => MauiPlatforms.Windows,
			_ => null
		};

		return checkedPlatforms is not MauiPlatforms trueOn ? null
			: (trueOn & platform) is MauiPlatforms.None ? false
			: checksVersion ? null
			: true;
	}
}