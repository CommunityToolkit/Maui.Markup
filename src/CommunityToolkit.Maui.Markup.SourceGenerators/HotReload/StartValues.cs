using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Turns the code that gives a view its first value into a text that changes with every edit of that code</summary>
sealed class StartValues(UiCode ui, CodeSymbols symbols)
{
	public const string NotSet = "-";

	/// <summary>Returns null when an edit of the code could stay unnoticed</summary>
	public string? Find(IReadOnlyList<ViewSetting> settingsOfView, string property)
	{
		var settingsOfProperty = settingsOfView.Where(setting => setting.Kind is ViewSettingKind.Sets && (setting.Property is null || AreSameProperty(setting.Property, property))).ToList();

		return settingsOfProperty.Count is 0 ? NotSet
			: GetText(settingsOfProperty.SelectMany(static setting => setting.Code)) is string text ? RebuildAnalysis.GetHash(text)
			: null;
	}

	// The last one of the two wins
	static bool AreSameProperty(string first, string second) =>
		string.Equals(first, second, StringComparison.Ordinal) || (first, second) is ("Text", "FormattedText") or ("FormattedText", "Text");

	static bool IsPartOfDotNet(ISymbol symbol) =>
		symbol.ContainingAssembly?.Name is not string name || name is "netstandard" or "mscorlib"
		|| name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft.", StringComparison.Ordinal) || name.StartsWith("CommunityToolkit.", StringComparison.Ordinal);

	/// <summary>The code, and everything in this project that it uses</summary>
	string? GetText(IEnumerable<SyntaxNode> codeOfValue)
	{
		var texts = new List<string>();
		foreach (var (node, isCondition) in ui.Follow(codeOfValue))
		{
			texts.AddRange(node.DescendantTokens().Select(static token => token.Text));
			foreach (var (use, symbol) in ui.GetUsedSymbols(node).Where(used => used.Symbol is not IParameterSymbol && !symbols.IsInThisProject(used.Symbol)))
			{
				if (use is ExpressionSyntax expression && symbols.GetConstantValue(expression) is object constant)
				{
					texts.Add(FormattableString.Invariant($"{constant}"));
				}
				// A condition that calls another library still shows its own edits, and most apps check something there
				else if (!isCondition && !IsPartOfDotNet(symbol))
				{
					return null;
				}
			}
		}

		return string.Join(" ", texts);
	}
}