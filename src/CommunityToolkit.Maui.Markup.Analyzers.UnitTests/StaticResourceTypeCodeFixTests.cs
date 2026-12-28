using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.StaticResourceTypeSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class StaticResourceTypeCodeFixTests
{
	const string members = """
		class App : Application
		{
			public App()
			{
				Resources.Add("Brand", Colors.Red);
				Resources.Add("Columns", 2);
				Resources.Add("Opacity", 0.5);
				Resources.Add("Headline", new Style<Label>().MauiStyle);
				Resources.Add("SpanStyle", new Style(typeof(Span)));
				Resources.Add("Primary", Colors.Blue);
				Resources.Add("PrimaryBrush", new SolidColorBrush(Colors.Blue));
				Resources.Add("PrimaryDark", Colors.Black);
				Resources.Add("PrimaryText", "text");
				Resources.Add("Prim", Colors.Black);
				Resources.Add("PrimarySize", 1);
			}
		}
		""";

	[TestCase("""var color = StaticResource<Brush>({|#0:"Brand"|});""", """var color = StaticResource<Color>("Brand");""", "Brand", "Color", "Brush")]
	public async Task Fix_ResourceThatConvertsImplicitly_ReadsItAsItsOwnType(string statement, string fixedStatement, string key, string resourceType, string requestedType)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.ReadAsResourceTypeEquivalenceKey, CreateExpectedThrowsDiagnostic(0, key, resourceType, requestedType));
	}

	[TestCase("""var padding = OnIdiom(StaticResource<Thickness>({|#0:"Opacity"|}), tablet: new Thickness(24));""", """var padding = OnIdiom((Thickness)StaticResource<double>("Opacity"), tablet: new Thickness(24));""", "Opacity", "double", "Thickness")]
	[TestCase("""var brush = OnPlatform(StaticResource<Brush>({|#0:"Brand"|}), windows: Brush.Transparent);""", """var brush = OnPlatform((Brush)StaticResource<Color>("Brand"), windows: Brush.Transparent);""", "Brand", "Color", "Brush")]
	[TestCase("""label.AppThemeBinding(Border.StrokeProperty, StaticResource<Brush>({|#0:"Brand"|}), Brush.White);""", """label.AppThemeBinding(Border.StrokeProperty, (Brush)StaticResource<Color>("Brand"), Brush.White);""", "Brand", "Color", "Brush")]
	public async Task Fix_ResourceThatConvertsImplicitlyWhereCSharpInfersTheType_CastsIt(string statement, string fixedStatement, string key, string resourceType, string requestedType)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.ReadAsResourceTypeEquivalenceKey, CreateExpectedThrowsDiagnostic(0, key, resourceType, requestedType));
	}

	[TestCase("""var opacity = StaticResource<float>({|#0:"Opacity"|});""", """var opacity = (float)StaticResource<double>("Opacity");""", "float")]
	[TestCase("""var text = StaticResource<int>({|#0:"Opacity"|}).ToString();""", """var text = ((int)StaticResource<double>("Opacity")).ToString();""", "int")]
	public async Task Fix_NumericResourceReadAsANarrowerType_CastsIt(string statement, string fixedStatement, string requestedType)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedThrowsDiagnostic(0, "Opacity", "double", requestedType));
	}

	// Reading the number as its own type would turn the division into one of two integers
	[TestCase("""var half = StaticResource<double>({|#0:"Columns"|}) / 2;""", """var half = (double)StaticResource<int>("Columns") / 2;""")]
	[TestCase("""var size = StaticResource<double>({|#0:"Columns"|}); size *= 1.5;""", """var size = (double)StaticResource<int>("Columns"); size *= 1.5;""")]
	[TestCase("""var columns = MarkupValues.StaticResource<double>({|#0:"Columns"|});""", """var columns = (double)MarkupValues.StaticResource<int>("Columns");""")]
	public async Task Fix_NumericResourceReadAsAWiderType_CastsIt(string statement, string fixedStatement)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedThrowsDiagnostic(0, "Columns", "int", "double"));
	}

	[TestCase("""label.StaticResource(Grid.RowProperty, {|#0:"Opacity"|});""", """label.Set(Grid.RowProperty, (int)StaticResource<double>("Opacity"));""")]
	[TestCase("""label?.StaticResource(Grid.RowProperty, {|#0:"Opacity"|});""", """label?.Set(Grid.RowProperty, (int)StaticResource<double>("Opacity"));""")]
	[TestCase("""new Style<Label>().StaticResource(Grid.RowProperty, {|#0:"Opacity"|});""", """new Style<Label>().Add(Grid.RowProperty, (int)StaticResource<double>("Opacity"));""")]
	[TestCase("""label.StaticResource(property: Grid.RowProperty, key: {|#0:"Opacity"|});""", """label.Set(property: Grid.RowProperty, (int)StaticResource<double>("Opacity"));""")]
	[TestCase("""new Style<Label>().StaticResource(Grid.RowProperty, key: {|#0:"Opacity"|});""", """new Style<Label>().Add(Grid.RowProperty, (int)StaticResource<double>("Opacity"));""")]
	public async Task Fix_NumericResourceForANarrowerProperty_SetsItWithACast(string statement, string fixedStatement)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedIgnoredDiagnostic(0, "Opacity", "double", "int", "Row"));
	}

	[Test]
	public async Task Fix_NumericResourceWithoutUsingStatic_NamesMarkupValues()
	{
		// Arrange
		const string statement = """label.StaticResource(Grid.RowProperty, {|#0:"Opacity"|});""";
		const string fixedStatement = """label.Set(Grid.RowProperty, (int)MarkupValues.StaticResource<double>("Opacity"));""";
		var source = RemoveUsingStatic(CreateSource(statement, members));
		var fixedSource = RemoveUsingStatic(CreateSource(fixedStatement, members));

		// Act & Assert
		await VerifySourceAsync(source, fixedSource, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, [], CreateExpectedIgnoredDiagnostic(0, "Opacity", "double", "int", "Row"));

		static string RemoveUsingStatic(string code) => code.Replace("using static CommunityToolkit.Maui.Markup.MarkupValues;", string.Empty, StringComparison.Ordinal);
	}

	[Test]
	public async Task Fix_NumericResourceDefinedByAnElement_OffersNoCast()
	{
		// Arrange
		const string statement = """label.StaticResource(Grid.RowProperty, {|#0:"Level"|});""";
		const string elementMembers = """class App : Application { public App() => Resources.Add("Level", 0.5); } class Page1 : ContentPage { public Page1() => Resources.Add("Level", 0.5); }""";
		var source = CreateSource(statement, elementMembers);
		const string level = """<x:Double x:Key="Level">0.5</x:Double>""";
		var expected = CreateExpectedIgnoredDiagnostic(0, "Level", "double", "int", "Row");

		// Act & Assert
		await VerifySourceAsync(source, source, codeActionEquivalenceKey: null, [], expected);
		await VerifySourceAsync(CreateSource(statement), CreateSource(statement), codeActionEquivalenceKey: null, [CreateDictionary(level), CreateRoot("ContentPage", level)], expected);
	}

	[Test]
	public async Task Fix_NumericResourceDefinedInXamlDictionary_CastsIt()
	{
		// Arrange
		var source = CreateSource("""label.StaticResource(Grid.RowProperty, {|#0:"Level"|});""");
		var fixedSource = CreateSource("""label.Set(Grid.RowProperty, (int)StaticResource<double>("Level"));""");

		// Act & Assert
		await VerifySourceAsync(source, fixedSource, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, [CreateDictionary("""<x:Double x:Key="Level">0.5</x:Double>""")], CreateExpectedIgnoredDiagnostic(0, "Level", "double", "int", "Row"));
	}

	[TestCase("""label.StaticResource(Label.TextColorProperty, {|#0:"Headline"|});""", """label.StaticResource(VisualElement.StyleProperty, "Headline");""", "Headline", "TextColor")]
	[TestCase("""label?.StaticResource(Label.TextColorProperty, {|#0:"Headline"|});""", """label?.StaticResource(VisualElement.StyleProperty, "Headline");""", "Headline", "TextColor")]
	[TestCase("""CommunityToolkit.Maui.Markup.BindableObjectExtensions.StaticResource(label, Label.TextColorProperty, {|#0:"Headline"|});""", """CommunityToolkit.Maui.Markup.BindableObjectExtensions.StaticResource(label, VisualElement.StyleProperty, "Headline");""", "Headline", "TextColor")]
	[TestCase("""span.StaticResource(Span.TextColorProperty, {|#0:"SpanStyle"|});""", """span.StaticResource(Span.StyleProperty, "SpanStyle");""", "SpanStyle", "TextColor")]
	public async Task Fix_StyleSetOnAnotherProperty_SetsTheStyle(string statement, string fixedStatement, string key, string property)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.SetStyleEquivalenceKey, CreateExpectedIgnoredDiagnostic(0, key, "Style", "Color", property));
	}

	[TestCase("""new Style<Label>().StaticResource(Label.TextColorProperty, {|#0:"Headline"|});""", "Headline", "Style")]
	[TestCase("""label.StaticResource(Label.TextColorProperty, {|#0:"Columns"|});""", "Columns", "int")]
	public async Task Fix_NoneApplies_ChangesNothing(string statement, string key, string resourceType)
	{
		// Act & Assert
		await VerifyFixAsync(statement, statement, codeActionEquivalenceKey: null, CreateExpectedIgnoredDiagnostic(0, key, resourceType, "Color", "TextColor"));
	}

	[TestCase("Primary", "label.StaticResource(Label.TextColorProperty, \"Primary\");")]
	[TestCase("PrimaryDark", "label.StaticResource(Label.TextColorProperty, \"PrimaryDark\");")]
	[TestCase("Prim", "label.StaticResource(Label.TextColorProperty, \"Prim\");")]
	public async Task Fix_ResourceWithASimilarKey_UsesThatKey(string key, string fixedStatement)
	{
		// Act & Assert
		await VerifyFixAsync("""label.StaticResource(Label.TextColorProperty, {|#0:"PrimaryBrush"|});""", fixedStatement, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + key, CreateExpectedIgnoredDiagnostic(0, "PrimaryBrush", "SolidColorBrush", "Color", "TextColor"));
	}

	[TestCase("""var color = StaticResource<Color>({|#0:"PrimaryBrush"|});""", """var color = StaticResource<Color>("Primary");""", "Color", "SolidColorBrush")]
	public async Task Fix_ResourceOfTWithASimilarKey_UsesThatKey(string statement, string fixedStatement, string requestedType, string resourceType)
	{
		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + "Primary", CreateExpectedThrowsDiagnostic(0, "PrimaryBrush", resourceType, requestedType));
	}

	[Test]
	public async Task Fix_SimilarKeyThatOnlyAnElementDefines_IsNotOffered()
	{
		// Arrange
		const string appMembers = """class App : Application { public App() => Resources.Add("PrimaryBrush", new SolidColorBrush(Colors.Red)); } class Page1 : ContentPage { public Page1() => Resources.Add("Primary", Colors.Red); }""";
		var source = CreateSource("""var color = StaticResource<Color>({|#0:"PrimaryBrush"|});""", appMembers);

		// Act & Assert
		await VerifySourceAsync(source, source, codeActionEquivalenceKey: null, [], CreateExpectedThrowsDiagnostic(0, "PrimaryBrush", "SolidColorBrush", "Color"));
	}

	[TestCase("\"Welcome\"")]
	[TestCase("new OnPlatform<string>()")]
	public async Task Fix_SimilarKeyOfATextThatMustBeParsed_IsNotOffered(string text)
	{
		// Arrange
		var source = CreateSource("""label.StaticResource(Label.TextColorProperty, {|#0:"TitleStyle"|});""", CreateAppWithTitle(text));

		// Act & Assert
		await VerifySourceAsync(source, source, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + "Title", [], CreateExpectedIgnoredDiagnostic(0, "TitleStyle", "Style", "Color", "TextColor"));
	}

	[Test]
	public async Task Fix_SimilarKeyOfATextThatCSharpConverts_IsOffered()
	{
		// Arrange
		var appMembers = CreateAppWithTitle("\"title.png\"");
		var source = CreateSource("""new Image().StaticResource(Image.SourceProperty, {|#0:"TitleStyle"|});""", appMembers);
		var fixedSource = CreateSource("""new Image().StaticResource(Image.SourceProperty, "Title");""", appMembers);

		// Act & Assert
		await VerifySourceAsync(source, fixedSource, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + "Title", [], CreateExpectedIgnoredDiagnostic(0, "TitleStyle", "Style", "ImageSource", "Source"));
	}

	// "Primary" and "Prim" are part of the key, "PrimaryDark" shares its start, and "PrimaryLight" is a fourth match
	[TestCase("Primary", true)]
	[TestCase("Prim", true)]
	[TestCase("PrimaryDark", true)]
	[TestCase("PrimaryLight", false)]
	public async Task Fix_MoreThanThreeSimilarKeys_OffersTheThreeClosest(string key, bool isOffered)
	{
		// Arrange
		const string statement = """label.StaticResource(Label.TextColorProperty, {|#0:"PrimaryBrush"|});""";
		var appMembers = members.Replace("Resources.Add(\"Brand\"", "Resources.Add(\"PrimaryLight\", Colors.White); Resources.Add(\"Brand\"", StringComparison.Ordinal);
		var source = CreateSource(statement, appMembers);
		var fixedSource = isOffered ? CreateSource($$"""label.StaticResource(Label.TextColorProperty, "{{key}}");""", appMembers) : source;

		// Act & Assert
		await VerifySourceAsync(source, fixedSource, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + key, [], CreateExpectedIgnoredDiagnostic(0, "PrimaryBrush", "SolidColorBrush", "Color", "TextColor"));
	}

	[TestCase("PRIMARYICON", "PrimaryIcon", "tr-TR")]
	[TestCase("primaryicon", "PRIMARYICON", "tr-TR")]
	[TestCase("TITLE", "title", "tr-TR")]
	[TestCase("MAINTITLE", "title", "tr-TR")]
	[TestCase("PRIMARYICON", "primaryimage", "tr-TR")]
	[TestCase("PRIMARYICON", "PrimaryIcon", "az-Latn-AZ")]
	[TestCase("primaryicon", "PRIMARYICON", "az-Latn-AZ")]
	[TestCase("TITLE", "title", "az-Latn-AZ")]
	public async Task Fix_TurkishCultureAndAKeyThatDiffersInCase_SuggestsIt(string usedKey, string otherKey, string culture)
	{
		// Arrange
		using var _ = new TypedBindingContextTypeCultureTests.CultureScope(culture);
		var appMembers = $$"""class App : Application { public App() { Resources.Add("{{usedKey}}", 1); Resources.Add("{{otherKey}}", Colors.Red); } }""";
		var source = CreateSource($$"""label.StaticResource(Label.TextColorProperty, {|#0:"{{usedKey}}"|});""", appMembers);
		var fixedSource = CreateSource($$"""label.StaticResource(Label.TextColorProperty, "{{otherKey}}");""", appMembers);

		// Act & Assert
		await VerifySourceAsync(source, fixedSource, StaticResourceTypeCodeFixProvider.UseKeyEquivalenceKey + otherKey, [], CreateExpectedIgnoredDiagnostic(0, usedKey, "int", "Color", "TextColor"));
	}

	[Test]
	public async Task Fix_ChainOverSeveralLines_KeepsTheFormatting()
	{
		// Arrange
		const string statement = """
			label
						.StaticResource(Grid.RowProperty, // the row
							{|#0:"Opacity"|}) // of the grid
						.Text("a");
			""";
		const string fixedStatement = """
			label
						.Set(Grid.RowProperty, // the row
							(int)StaticResource<double>("Opacity")) // of the grid
						.Text("a");
			""";

		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedIgnoredDiagnostic(0, "Opacity", "double", "int", "Row"));
	}

	[Test]
	public async Task Fix_NamedKeyOnItsOwnLine_KeepsTheIndentation()
	{
		// Arrange
		const string statement = """
			label.StaticResource(Grid.RowProperty,
							key: {|#0:"Opacity"|});
			""";
		const string fixedStatement = """
			label.Set(Grid.RowProperty,
							(int)StaticResource<double>("Opacity"));
			""";

		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedIgnoredDiagnostic(0, "Opacity", "double", "int", "Row"));
	}

	[Test]
	public async Task FixAll_SeveralStyles_SetsEachStyle()
	{
		// Arrange
		const string statement = """
			label.StaticResource(Label.TextColorProperty, {|#0:"Headline"|});
					span.StaticResource(Span.TextColorProperty, {|#1:"SpanStyle"|});
			""";
		const string fixedStatement = """
			label.StaticResource(VisualElement.StyleProperty, "Headline");
					span.StaticResource(Span.StyleProperty, "SpanStyle");
			""";

		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.SetStyleEquivalenceKey, CreateExpectedIgnoredDiagnostic(0, "Headline", "Style", "Color", "TextColor"), CreateExpectedIgnoredDiagnostic(1, "SpanStyle", "Style", "Color", "TextColor"));
	}

	[Test]
	public async Task FixAll_SeveralCasts_CastsEach()
	{
		// Arrange
		const string statement = """
			var first = StaticResource<float>({|#0:"Opacity"|});
					label.StaticResource(Grid.RowProperty, {|#1:"Opacity"|}).StaticResource(Grid.ColumnProperty, {|#2:"Opacity"|});
			""";
		const string fixedStatement = """
			var first = (float)StaticResource<double>("Opacity");
					label.Set(Grid.RowProperty, (int)StaticResource<double>("Opacity")).Set(Grid.ColumnProperty, (int)StaticResource<double>("Opacity"));
			""";

		// Act & Assert
		await VerifyFixAsync(statement, fixedStatement, StaticResourceTypeCodeFixProvider.CastResourceEquivalenceKey, CreateExpectedThrowsDiagnostic(0, "Opacity", "double", "float"), CreateExpectedIgnoredDiagnostic(1, "Opacity", "double", "int", "Row"), CreateExpectedIgnoredDiagnostic(2, "Opacity", "double", "int", "Column"));
	}

	static string CreateAppWithTitle(string title) => $$"""class App : Application { public App() { Resources.Add("Title", {{title}}); Resources.Add("TitleStyle", new Style<Label>().MauiStyle); } }""";

	static Task VerifyFixAsync(string statement, string fixedStatement, string? codeActionEquivalenceKey, params IReadOnlyList<DiagnosticResult> expected)
		=> VerifySourceAsync(CreateSource(statement, members), CreateSource(fixedStatement, members), codeActionEquivalenceKey, [], expected);

	static async Task VerifySourceAsync(string source, string fixedSource, string? codeActionEquivalenceKey, IReadOnlyList<string> xamlFiles, params IReadOnlyList<DiagnosticResult> expected)
	{
		var test = new CSharpCodeFixVerifier<StaticResourceTypeAnalyzer, StaticResourceTypeCodeFixProvider>.Test
		{
			TestCode = source,
			FixedCode = fixedSource,
			CodeActionEquivalenceKey = codeActionEquivalenceKey
		};

		AddXamlFiles(test.TestState, xamlFiles);
		test.ExpectedDiagnostics.AddRange(expected);

		// Without a fix, the diagnostics stay
		if (string.Equals(source, fixedSource, StringComparison.Ordinal))
		{
			AddXamlFiles(test.FixedState, xamlFiles);
			test.FixedState.ExpectedDiagnostics.AddRange(expected);
		}

		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}
