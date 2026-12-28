using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>The app that the MCTM021 tests analyze: C# sources and XAML files.</summary>
static class StaticResourceTypeSources
{
	public const string AppClass = "class App : Application { }";

	public const string GlobalXmlnsAttributes = """
		[assembly: Microsoft.Maui.Controls.XmlnsDefinition("http://schemas.microsoft.com/dotnet/maui/global", "http://schemas.microsoft.com/dotnet/2021/maui")]
		""";

	const string mauiXmlns = """xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml" """;

	/// <summary>A file with the view code, and the app around it. <paramref name="members"/> are declared at the top level.</summary>
	public static string CreateSource(string statements, string members = AppClass) => $$"""
		#nullable enable
		using System;
		using System.Collections.Generic;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;
		using static CommunityToolkit.Maui.Markup.MarkupValues;

		class Views
		{
			void Build(Label label, Span span, BoxView box)
			{
				{{statements}}
			}
		}

		{{members}}
		""";

	public static string CreateDictionary(string resources, string xmlns = "") => $"""
		<ResourceDictionary {mauiXmlns}{xmlns}>
			{resources}
		</ResourceDictionary>
		""";

	public static string CreateRoot(string root, string resources) => $"""
		<?xml version="1.0" encoding="UTF-8" ?>
		<{root} {mauiXmlns}x:Class="TestProject.{root}1">
			<{root}.Resources>
				{resources}
			</{root}.Resources>
		</{root}>
		""";

	public static DiagnosticResult CreateExpectedIgnoredDiagnostic(int location, string key, string resourceType, string propertyType, string property)
		=> CreateExpectedDiagnostic(location, key, resourceType, propertyType, $".NET MAUI ignores it and doesn't set '{property}'");

	public static DiagnosticResult CreateExpectedThrowsDiagnostic(int location, string key, string resourceType, string requestedType)
		=> CreateExpectedDiagnostic(location, key, resourceType, requestedType, $"StaticResource<{requestedType}> throws an InvalidCastException");

	public static async Task VerifyAsync(string source, IReadOnlyList<string> xamlFiles, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new CSharpCodeFixVerifier<StaticResourceTypeAnalyzer, StaticResourceTypeCodeFixProvider>.Test
		{
			TestCode = source
		};

		AddXamlFiles(test.TestState, xamlFiles);
		test.ExpectedDiagnostics.AddRange(expected);
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	public static void AddXamlFiles(SolutionState state, IReadOnlyList<string> xamlFiles)
	{
		for (var i = 0; i < xamlFiles.Count; i++)
		{
			state.AdditionalFiles.Add((FormattableString.Invariant($"Resources{i}.xaml"), xamlFiles[i]));
		}
	}

	static DiagnosticResult CreateExpectedDiagnostic(int location, string key, string resourceType, string targetType, string advice)
		=> new DiagnosticResult(StaticResourceTypeAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
			.WithLocation(location)
			.WithArguments(key, resourceType, targetType, advice);
}
