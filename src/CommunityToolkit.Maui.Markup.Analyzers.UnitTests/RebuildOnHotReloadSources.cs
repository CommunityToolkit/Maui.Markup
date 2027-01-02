using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class RebuildOnHotReloadSources
{
	public static string Source(string declarations) => $"""
		using System;
		using System.Linq;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Demo;

		{declarations}
		""";

	public static DiagnosticResult Expected(string reason, int location, params object[] arguments) =>
		new DiagnosticResult(RebuildOnHotReloadAnalyzer.DiagnosticId, DiagnosticSeverity.Warning)
			.WithLocation(location)
			.WithMessage(string.Format(CultureInfo.InvariantCulture, Resources.ResourceManager.GetString($"Rebuild{reason}MessageFormat", CultureInfo.InvariantCulture) ?? "", arguments));
}