using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

enum MarkupCallArgument
{
	None,
	Value,
	Elements
}

/// <summary>The Markup method that sets one member of an initializer, and what it takes from that member.</summary>
readonly record struct MarkupCall(string MethodName, MarkupCallArgument Argument);

/// <summary>An initializer whose last members Markup methods can set, one call for each. The first <see cref="KeptMemberCount"/> members have no Markup method and stay.</summary>
sealed record InitializerConversion(BaseObjectCreationExpressionSyntax Creation, INamedTypeSymbol CreatedType, int KeptMemberCount, IReadOnlyList<MarkupCall> Calls);