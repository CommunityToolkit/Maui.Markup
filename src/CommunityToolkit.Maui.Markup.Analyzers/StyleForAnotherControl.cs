using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A style that can never fit the control it is applied to, such as a <c>Style&lt;Label&gt;</c> on a Span.</summary>
/// <param name="Style">The style as the code passes it, without parentheses around it.</param>
/// <param name="TargetType">The type that the style is for.</param>
/// <param name="MissingPropertyName">A property that the style sets and the control doesn't have, or <see langword="null"/> when the code shows none.</param>
sealed record StyleForAnotherControl(ExpressionSyntax Style, INamedTypeSymbol TargetType, INamedTypeSymbol ControlType, string? MissingPropertyName);
