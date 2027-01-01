using System.Collections;
using System.Reflection;
using System.Text;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>
/// Creates every MAUI control twice for each property, once with the initializer and once with the code that the fix writes, and compares the two objects.
/// It fails when a Markup method does anything other than set its property, so new methods need no change in the analyzer.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ObjectInitializerSameStateTests
{
	const string initializersFileName = "Initializers.cs";
	const string callsFileName = "Calls.cs";

	const string supportSource =
		"""
		public class SampleBehavior : Microsoft.Maui.Controls.Behavior<Microsoft.Maui.Controls.VisualElement>;
		public class SampleEffect : Microsoft.Maui.Controls.RoutingEffect;
		public static class Sample
		{
			public static System.Func<System.Type, object> Create = null!;
			public static T Get<T>() => (T)Create(typeof(T));
		}
		""";

	// Each sets one property, but takes a value of another type, no value, or stands next to a second method that fits.
	static readonly string[] settersThatTheFixNeverWrites =
	[
		"CommunityToolkit.Maui.Markup.DatePickerExtensions.Date<TDatePicker>(TDatePicker, System.DateOnly?)",
		"CommunityToolkit.Maui.Markup.DatePickerExtensions.MaximumDate<TDatePicker>(TDatePicker, System.DateOnly?)",
		"CommunityToolkit.Maui.Markup.DatePickerExtensions.MinimumDate<TDatePicker>(TDatePicker, System.DateOnly?)",
		"CommunityToolkit.Maui.Markup.BorderExtensions.RoundRectangle<TBorder>(TBorder, Microsoft.Maui.CornerRadius)",
		"CommunityToolkit.Maui.Markup.BorderExtensions.StrokeDashArray<TBorder>(TBorder, params double[])",
		"CommunityToolkit.Maui.Markup.CarouselViewExtensions.HorizontalList<TCarouselView>(TCarouselView, double)",
		"CommunityToolkit.Maui.Markup.CarouselViewExtensions.VerticalList<TCarouselView>(TCarouselView, double)",
		"CommunityToolkit.Maui.Markup.ElementExtensions.Bold(Microsoft.Maui.Controls.SearchHandler)",
		"CommunityToolkit.Maui.Markup.ElementExtensions.Italic(Microsoft.Maui.Controls.SearchHandler)",
		"CommunityToolkit.Maui.Markup.GraphicsViewExtensions.Drawable<TGraphicsView>(TGraphicsView, System.Action<Microsoft.Maui.Graphics.ICanvas, Microsoft.Maui.Graphics.RectF>)",
		"CommunityToolkit.Maui.Markup.GridExtensions.ColumnDefinitions<TGrid, TColumn>(TGrid, params System.ReadOnlySpan<(TColumn Name, Microsoft.Maui.GridLength Width)>)",
		"CommunityToolkit.Maui.Markup.GridExtensions.ColumnDefinitions<TGrid>(TGrid, string)",
		"CommunityToolkit.Maui.Markup.GridExtensions.RowDefinitions<TGrid, TRow>(TGrid, params System.ReadOnlySpan<(TRow Name, Microsoft.Maui.GridLength Height)>)",
		"CommunityToolkit.Maui.Markup.GridExtensions.RowDefinitions<TGrid>(TGrid, string)",
		"CommunityToolkit.Maui.Markup.SearchHandlerExtensions.ItemTemplate<TSearchHandler>(TSearchHandler, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellContentExtensions.ContentTemplate<TPage>(Microsoft.Maui.Controls.ShellContent)",
		"CommunityToolkit.Maui.Markup.ShellContentExtensions.ContentTemplate<TShellContent>(TShellContent, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellExtensions.FlyoutContentTemplate<TShell>(TShell, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellExtensions.FlyoutFooterTemplate<TShell>(TShell, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellExtensions.FlyoutHeaderTemplate<TShell>(TShell, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellExtensions.ItemTemplate<TShell>(TShell, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ShellExtensions.MenuItemTemplate<TShell>(TShell, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.PickerExtensions.ItemDisplayBinding<TPicker, TItem, TProperty>(TPicker, System.Func<TItem, TProperty>)",
		"CommunityToolkit.Maui.Markup.PathExtensions.Data(Microsoft.Maui.Controls.Shapes.Path, string)",
		"CommunityToolkit.Maui.Markup.PolygonExtensions.Points(Microsoft.Maui.Controls.Shapes.Polygon, params Microsoft.Maui.Graphics.Point[])",
		"CommunityToolkit.Maui.Markup.PolylineExtensions.Points(Microsoft.Maui.Controls.Shapes.Polyline, params Microsoft.Maui.Graphics.Point[])",
		"CommunityToolkit.Maui.Markup.ImageButtonExtensions.SourceFromStream<TImageButton>(TImageButton, System.Func<System.IO.Stream?>)",
		"CommunityToolkit.Maui.Markup.ImageButtonExtensions.SourceFromStream<TImageButton>(TImageButton, System.Func<System.Threading.CancellationToken, System.Threading.Tasks.Task<System.IO.Stream>>)",
		"CommunityToolkit.Maui.Markup.ImageExtensions.SourceFromStream<TImage>(TImage, System.Func<System.IO.Stream?>)",
		"CommunityToolkit.Maui.Markup.ImageExtensions.SourceFromStream<TImage>(TImage, System.Func<System.Threading.CancellationToken, System.Threading.Tasks.Task<System.IO.Stream>>)",
		"CommunityToolkit.Maui.Markup.GroupableItemsViewExtensions.GroupFooterTemplate<TGroupableItemsView>(TGroupableItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.GroupableItemsViewExtensions.GroupHeaderTemplate<TGroupableItemsView>(TGroupableItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.IndicatorViewExtensions.IndicatorTemplate<TIndicatorView>(TIndicatorView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ItemsViewExtensions.EmptyViewTemplate<TItemsView>(TItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ItemsViewExtensions.ItemTemplate<TItemsView>(TItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.ItemsViewExtensions.ItemTemplateSelector<TItemsView, TItem>(TItemsView, System.Func<TItem, Microsoft.Maui.Controls.DataTemplate>)",
		"CommunityToolkit.Maui.Markup.MultiPageExtensions.ItemTemplate<TMultiPage>(TMultiPage, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.SafeAreaElementMarkupExtensions.SafeAreaEdges<TSafeAreaElement>(TSafeAreaElement, Microsoft.Maui.SafeAreaRegions)",
		"CommunityToolkit.Maui.Markup.TimePickerExtensions.Time<TTimePicker>(TTimePicker, System.TimeOnly?)",
		"CommunityToolkit.Maui.Markup.ShapeExtensions.StrokeDashArray<TShape>(TShape, params double[])",
		"CommunityToolkit.Maui.Markup.VisualElementClipExtensions.ClipToEllipse<TVisualElement>(TVisualElement)",
		"CommunityToolkit.Maui.Markup.VisualElementClipExtensions.ClipToRoundRectangle<TVisualElement>(TVisualElement, Microsoft.Maui.CornerRadius)",
		"CommunityToolkit.Maui.Markup.StructuredItemsViewExtensions.FooterTemplate<TStructuredItemsView>(TStructuredItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.StructuredItemsViewExtensions.HeaderTemplate<TStructuredItemsView>(TStructuredItemsView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.StructuredItemsViewExtensions.HorizontalList<TStructuredItemsView>(TStructuredItemsView, double)",
		"CommunityToolkit.Maui.Markup.StructuredItemsViewExtensions.VerticalList<TStructuredItemsView>(TStructuredItemsView, double)",
		"CommunityToolkit.Maui.Markup.TemplatedPageExtensions.ControlTemplate<TTemplatedPage>(TTemplatedPage, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.TemplatedViewExtensions.ControlTemplate<TTemplatedView>(TTemplatedView, System.Func<object>)",
		"CommunityToolkit.Maui.Markup.VisualElementExtensions.Style<TVisualElement>(TVisualElement, CommunityToolkit.Maui.Markup.Style<TVisualElement>?)",
		"CommunityToolkit.Maui.Markup.LabelExtensions.Underline<TLabel>(TLabel)",
		"CommunityToolkit.Maui.Markup.LabelExtensions.Strikethrough<TLabel>(TLabel)",
		"CommunityToolkit.Maui.Markup.SpanExtensions.Underline<TSpan>(TSpan)",
		"CommunityToolkit.Maui.Markup.SpanExtensions.Strikethrough<TSpan>(TSpan)",
		"CommunityToolkit.Maui.Markup.LabelExtensions.AddSpans<TLabel>(TLabel, params System.ReadOnlySpan<Microsoft.Maui.Controls.Span>)"
	];

	[TestCase(true)]
	[TestCase(false)]
	public async Task Fix_EveryMauiControlAndProperty_LeavesSameStateAsInitializer(bool sampleBoolean)
	{
		// Arrange
		var previousDispatcherProvider = DispatcherProvider.Current;
		DispatcherProvider.SetCurrent(new InlineDispatcherProvider());

		try
		{
			using var workspace = new AdhocWorkspace();
			var projectInfo = await ObjectInitializerWorkspace.CreateProjectInfo("Rows");
			var project = workspace.CurrentSolution.AddProject(projectInfo).GetProject(projectInfo.Id) ?? throw new InvalidOperationException("No project");
			var compilation = await project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
			var rows = CreateRows(compilation);

			var parseOptions = (CSharpParseOptions?)project.ParseOptions;
			var declarations = compilation.AddSyntaxTrees(
				CSharpSyntaxTree.ParseText(CreateRowsSource("Initializers", rows), parseOptions, initializersFileName, cancellationToken: TestContext.CurrentContext.CancellationToken),
				CSharpSyntaxTree.ParseText(supportSource, parseOptions, cancellationToken: TestContext.CurrentContext.CancellationToken));
			var generatedTrees = CSharpGeneratorDriver.Create([new TextAlignmentExtensionsGenerator().AsSourceGenerator()], parseOptions: parseOptions)
				.RunGenerators(declarations, TestContext.CurrentContext.CancellationToken)
				.GetRunResult()
				.GeneratedTrees;

			project = project.AddDocument(initializersFileName, CreateRowsSource("Initializers", rows)).Project;
			project = project.AddDocument(callsFileName, CreateRowsSource("Calls", rows)).Project;
			project = project.AddDocument("Support.cs", supportSource).Project;
			foreach (var generatedTree in generatedTrees)
			{
				project = project.AddDocument(Path.GetFileName(generatedTree.FilePath), await generatedTree.GetTextAsync(TestContext.CurrentContext.CancellationToken)).Project;
			}

			// Act
			Assert.That(workspace.TryApplyChanges(project.Solution), Is.True);
			var callsDocument = workspace.CurrentSolution.Projects.Single().Documents.Single(static document => document.Name is callsFileName);
			await ObjectInitializerWorkspace.FixDocumentAsync(callsDocument, workspace);

			var fixedProject = workspace.CurrentSolution.Projects.Single();
			var fixedSource = await fixedProject.Documents.Single(static document => document.Name is callsFileName).GetTextAsync(TestContext.CurrentContext.CancellationToken);
			var convertedRows = GetChangedRows(rows, CreateRowsSource("Calls", rows), fixedSource);
			var differences = Compare(await LoadAsync(fixedProject), convertedRows, sampleBoolean);
			var unusedSetters = await FindUnusedSettersAsync(fixedProject);

			// Assert
			Assert.Multiple(() =>
			{
				// Without these, a change that stopped the fix from converting anything would pass.
				Assert.That(convertedRows, Has.Count.GreaterThan(1000));
				Assert.That(convertedRows.Select(static entry => entry.Row.Name), Is.SupersetOf(new[] { "Microsoft.Maui.Controls.Label.Text", "Microsoft.Maui.Controls.Grid.Children{}", "Microsoft.Maui.Controls.Grid.RowDefinitions{}", "Microsoft.Maui.Controls.Grid.ColumnDefinitions{}", "Microsoft.Maui.Controls.Label.FormattedText{}", "Microsoft.Maui.Controls.SwipeItem.TextColor", "Microsoft.Maui.Controls.Label.FontAttributes=FontAttributes.Bold" }));
				Assert.That(unusedSetters, Is.EquivalentTo(settersThatTheFixNeverWrites));
				Assert.That(differences, Is.Empty);
			});
		}
		finally
		{
			DispatcherProvider.SetCurrent(previousDispatcherProvider);
		}
	}

	static List<Row> CreateRows(Compilation compilation)
	{
		var bindableObject = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.BindableObject") ?? throw new InvalidOperationException("MAUI isn't referenced");
		var controls = GetTypes(bindableObject.ContainingAssembly.GlobalNamespace).Where(type => type is { DeclaredAccessibility: Accessibility.Public, IsAbstract: false, Arity: 0 }
			&& GetSelfAndBaseTypes(type).Contains(bindableObject, SymbolEqualityComparer.Default)
			&& (HasPublicConstructor(type) || HasPublicConstructor(type, nameof(ItemsLayoutOrientation))));

		string[] layoutOptions = ["Start", "Center", "End", "Fill"];
		string[] textAlignments = ["Start", "Center", "End", "Justify"];
		(string Property, string Value)[] knownValues =
		[
			.. layoutOptions.SelectMany(static value => new[] { ("HorizontalOptions", "LayoutOptions." + value), ("VerticalOptions", "LayoutOptions." + value) }),
			.. textAlignments.SelectMany(static value => new[] { ("HorizontalTextAlignment", "TextAlignment." + value), ("VerticalTextAlignment", "TextAlignment." + value) }),
			("FontAttributes", "FontAttributes.Bold"),
			("FontAttributes", "FontAttributes.Italic"),
			("TextTransform", "TextTransform.Uppercase"),
			("TextTransform", "TextTransform.Lowercase")
		];
		(string Property, string ElementType, string Element)[] lists =
		[
			("Children", "IView", "new Label()"),
			("Children", "Page", "new ContentPage()"),
			("Behaviors", "Behavior", "new SampleBehavior()"),
			("GestureRecognizers", "IGestureRecognizer", "new TapGestureRecognizer()"),
			("Effects", "Effect", "new SampleEffect()"),
			("KeyboardAccelerators", "KeyboardAccelerator", "new KeyboardAccelerator()"),
			("MenuBarItems", "MenuBarItem", "new MenuBarItem()"),
			("PassthroughElements", "IView", "new Label()"),
			("ToolbarItems", "ToolbarItem", "new ToolbarItem()"),
			("Spans", "Span", "new Span()"),
			("Items", "String", "\"a\""),
			("Items", "ShellItem", "new TabBar()"),
			("Items", "ShellSection", "new Tab()"),
			("Items", "ShellContent", "new ShellContent()"),
			("QueryParameters", "ShellContentQueryParameter", "new ShellContentQueryParameter()"),
			("MenuItems", "MenuItem", "new MenuItem()")
		];

		var rows = new List<Row>();
		foreach (var control in controls)
		{
			var typeName = control.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
			var properties = GetSelfAndBaseTypes(control)
				.SelectMany(static type => type.GetMembers().OfType<IPropertySymbol>())
				.Where(static property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false })
				.DistinctBy(static property => property.Name, StringComparer.Ordinal)
				.ToList();
			var settableProperties = properties.Where(static property => property.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false }
				&& !property.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "ObsoleteAttribute")).ToList();

			var arguments = HasPublicConstructor(control) ? string.Empty : "(ItemsLayoutOrientation.Vertical)";

			void AddRow(string member, string assignment) => rows.Add(new($"{control.ToDisplayString()}.{member}", $"new {typeName}{arguments} {{ {assignment} }}"));

			foreach (var property in settableProperties)
			{
				var propertyType = property.Type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
				AddRow(property.Name, $"@{property.Name} = Sample.Get<{propertyType}>()");
			}

			foreach (var (property, value) in knownValues.Where(knownValue => settableProperties.Exists(settable => string.Equals(settable.Name, knownValue.Property, StringComparison.Ordinal))))
			{
				AddRow($"{property}={value}", $"{property} = {value}");
			}

			if (settableProperties.Exists(static property => string.Equals(property.Type.Name, nameof(FormattedString), StringComparison.Ordinal)))
			{
				AddRow("FormattedText{}", "FormattedText = new Microsoft.Maui.Controls.FormattedString { Spans = { new Microsoft.Maui.Controls.Span { Text = \"a\" }, new Microsoft.Maui.Controls.Span { Text = \"b\", FontSize = 4 } } }");
			}

			foreach (var (property, _, element) in lists.Where(list => properties.Exists(candidate => IsList(candidate, list.Property, list.ElementType))))
			{
				AddRow($"{property}{{}}", $"{property} = {{ {element}, {element} }}");
			}

			// ShellContent's Content is an object, and Markup's method takes a page
			if (control.Name is "ShellContent")
			{
				AddRow("Content=ContentPage", "Content = new ContentPage()");
			}

			if (control.Name is "LinearGradientBrush" or "RadialGradientBrush")
			{
				AddRow("GradientStops{}", "GradientStops = new Microsoft.Maui.Controls.GradientStopCollection { new GradientStop(Microsoft.Maui.Graphics.Colors.Red, 0), new GradientStop(Microsoft.Maui.Graphics.Colors.Blue, 1) }");
			}

			if (control.Name is "Grid")
			{
				AddRow("RowDefinitions{}", "RowDefinitions = { new RowDefinition(5), new RowDefinition() }");
				AddRow("ColumnDefinitions{}", "ColumnDefinitions = { new ColumnDefinition(5), new ColumnDefinition() }");
			}
		}

		return rows;
	}

	static bool HasPublicConstructor(INamedTypeSymbol type, params string[] parameterTypeNames)
		=> type.InstanceConstructors.Any(constructor => constructor.DeclaredAccessibility is Accessibility.Public && constructor.Parameters.Select(static parameter => parameter.Type.Name).SequenceEqual(parameterTypeNames, StringComparer.Ordinal));

	static bool IsList(IPropertySymbol property, string name, string elementTypeName)
		=> string.Equals(property.Name, name, StringComparison.Ordinal)
			&& property is { SetMethod: null, Type: INamedTypeSymbol listType }
			// ShellContent's MenuItems is a MenuItemCollection
			&& listType.AllInterfaces.Add(listType).Any(type => type is { Name: "IList", TypeArguments: [ITypeSymbol elementType] } && string.Equals(elementType.Name, elementTypeName, StringComparison.Ordinal));

	static IEnumerable<INamedTypeSymbol> GetTypes(INamespaceSymbol namespaceSymbol)
		=> namespaceSymbol.GetTypeMembers().Concat(namespaceSymbol.GetNamespaceMembers().SelectMany(GetTypes));

	static IEnumerable<INamedTypeSymbol> GetSelfAndBaseTypes(INamedTypeSymbol type)
	{
		for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
		{
			yield return current;
		}
	}

	// One creation on each line, so that a changed line is a converted row.
	static string CreateRowsSource(string className, IReadOnlyList<Row> rows)
	{
		var source = new StringBuilder($$"""
			using System;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui;
			using Microsoft.Maui.Controls;
			public static class {{className}}
			{
				public static readonly Func<object>[] Create =
				{

			""");

		foreach (var row in rows)
		{
			source.Append("() => ").Append(row.Creation).Append(",\n");
		}

		return source.Append("};\n}\n").ToString();
	}

	static List<(Row Row, int Index)> GetChangedRows(IReadOnlyList<Row> rows, string source, SourceText fixedSource)
	{
		var lines = SourceText.From(source).Lines;
		Assert.That(fixedSource.Lines, Has.Count.EqualTo(lines.Count), "The fix keeps each creation on its line");
		var firstRowLine = lines.First(static line => line.ToString().StartsWith("() => ", StringComparison.Ordinal)).LineNumber;

		return [.. rows.Select(static (row, index) => (row, index))
			.Where(entry => !string.Equals(lines[firstRowLine + entry.index].ToString(), fixedSource.Lines[firstRowLine + entry.index].ToString(), StringComparison.Ordinal))];
	}

	static async Task<IReadOnlyList<string>> FindUnusedSettersAsync(Project fixedProject)
	{
		var compilation = await fixedProject.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		var symbols = MarkupSymbols.TryCreate(compilation, out var foundSymbols) ? foundSymbols : throw new InvalidOperationException("Markup isn't referenced");
		var callsTree = await fixedProject.Documents.Single(static document => document.Name is callsFileName).GetSyntaxTreeAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No syntax tree");
		var semanticModel = compilation.GetSemanticModel(callsTree);
		var writtenMethods = (await callsTree.GetRootAsync(TestContext.CurrentContext.CancellationToken)).DescendantNodes().OfType<InvocationExpressionSyntax>()
			.Select(call => (semanticModel.GetSymbolInfo(call).Symbol as IMethodSymbol)?.ReducedFrom?.OriginalDefinition)
			.ToHashSet(SymbolEqualityComparer.Default);
		var controls = GetTypes(symbols.ControlsAssembly.GlobalNamespace).Where(type => type.DeclaredAccessibility is Accessibility.Public && symbols.DerivesFrom(type, symbols.BindableObject)).ToList();

		return [.. symbols.TypedBindingExtensions.ContainingNamespace.GetTypeMembers()
			.SelectMany(static type => type.GetMembers().OfType<IMethodSymbol>())
			.Where(method => method is { IsExtensionMethod: true, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 or 2 }
				&& !writtenMethods.Contains(method)
				&& !method.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "ObsoleteAttribute")
				&& controls.Exists(control => method.ReduceExtensionMethod(control) is IMethodSymbol reducedMethod && MarkupMethodProperties.FindSetProperties(reducedMethod, control, symbols).Length is 1))
			.Select(static method => method.ToDisplayString())];
	}

	static async Task<Assembly> LoadAsync(Project project)
	{
		var compilation = await project.GetCompilationAsync(TestContext.CurrentContext.CancellationToken) ?? throw new InvalidOperationException("No compilation");
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: TestContext.CurrentContext.CancellationToken);
		Assert.That(result.Diagnostics.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		return Assembly.Load(stream.ToArray());
	}

	static List<string> Compare(Assembly assembly, IReadOnlyList<(Row Row, int Index)> convertedRows, bool sampleBoolean)
	{
		assembly.GetType("Sample")?.GetField("Create")?.SetValue(null, (Func<Type, object?>)(type => CreateSample(type, sampleBoolean)));
		var initializers = (Func<object>[])(assembly.GetType("Initializers")?.GetField("Create")?.GetValue(null) ?? throw new InvalidOperationException("No initializers"));
		var calls = (Func<object>[])(assembly.GetType("Calls")?.GetField("Create")?.GetValue(null) ?? throw new InvalidOperationException("No calls"));

		var differences = new List<string>();
		foreach (var (row, index) in convertedRows)
		{
			var (initialized, initializerError) = GetResultOrError(initializers[index]);
			var (called, callError) = GetResultOrError(calls[index]);

			if (initializerError is not null || callError is not null)
			{
				// Some of MAUI's old compatibility layouts throw either way. A Route contains a counter.
				if (!string.Equals(initializerError?.Split("Route")[0], callError?.Split("Route")[0], StringComparison.Ordinal))
				{
					differences.Add($"{row.Name}: initializer {initializerError ?? "succeeds"}, calls {callError ?? "succeed"}");
				}

				continue;
			}

			differences.AddRange(CompareProperties(initialized, called).Select(difference => $"{row.Name}: {difference}"));
		}

		return differences;
	}

	static (object? Result, string? Error) GetResultOrError(Func<object?> create)
	{
		try
		{
			return (create(), null);
		}
		catch (Exception exception)
		{
			var thrown = exception is TargetInvocationException { InnerException: Exception inner } ? inner : exception;
			return (null, $"{thrown.GetType().Name} {thrown.Message}");
		}
	}

	static IEnumerable<string> CompareProperties(object? initialized, object? called)
	{
		if (initialized is null || called is null)
		{
			yield break;
		}

		foreach (var property in initialized.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(static property => property.CanRead && property.GetIndexParameters().Length is 0 && property.Name is not ("Id" or "Dispatcher" or "Route")))
		{
			var (expected, expectedError) = GetResultOrError(() => property.GetValue(initialized));
			var (actual, actualError) = GetResultOrError(() => property.GetValue(called));

			if (!string.Equals(expectedError, actualError, StringComparison.Ordinal) || !AreAlike(expected, actual))
			{
				yield return $"{property.Name} is {expected} after the initializer and {actual} after the calls";
			}
		}
	}

	// Each side creates its own objects, so only their types and counts can match.
	static bool AreAlike(object? expected, object? actual) => (expected, actual) switch
	{
		(RowDefinitionCollection expectedRows, RowDefinitionCollection actualRows) => expectedRows.Select(static row => row.Height).SequenceEqual(actualRows.Select(static row => row.Height)),
		(ColumnDefinitionCollection expectedColumns, ColumnDefinitionCollection actualColumns) => expectedColumns.Select(static column => column.Width).SequenceEqual(actualColumns.Select(static column => column.Width)),
		(IList<string> expectedTexts, IList<string> actualTexts) => expectedTexts.SequenceEqual(actualTexts, StringComparer.Ordinal),
		(GradientStopCollection expectedStops, GradientStopCollection actualStops) => expectedStops.SequenceEqual(actualStops),
		_ => Equals(expected, actual)
			|| (expected is FormattedString expectedText && actual is FormattedString actualText && GetSpanValues(expectedText).SequenceEqual(GetSpanValues(actualText)))
			|| (expected is not null && actual is not null && expected.GetType() == actual.GetType()
				&& (expected is (BindableObject and not FormattedString) or ResourceDictionary or Delegate
					|| (!expected.GetType().IsValueType && expected is not string && (expected is not ICollection collection || collection.Count == ((ICollection)actual).Count))))
	};

	static IEnumerable<(string, double)> GetSpanValues(FormattedString text) => text.Spans.Select(static span => (span.Text, span.FontSize));

	// Values that differ from the defaults, so that setting them changes the object.
	static object? CreateSample(Type type, bool sampleBoolean)
	{
		type = Nullable.GetUnderlyingType(type) ?? type;

		return type switch
		{
			_ when type == typeof(string) => "tıtle",
			_ when type == typeof(bool) => sampleBoolean,
			_ when type == typeof(double) => 0.25,
			_ when type == typeof(float) => 0.25f,
			_ when type == typeof(int) => 3,
			_ when type == typeof(object) => "object",
			_ when type == typeof(Color) => Colors.Teal,
			_ when type == typeof(Thickness) => new Thickness(1, 2, 3, 4),
			_ when type == typeof(Style) => new Style(typeof(VisualElement)),
			_ when type == typeof(ImageSource) => ImageSource.FromFile("a.png"),
			_ when type == typeof(WebViewSource) => new UrlWebViewSource { Url = "https://example.com" },
			_ when type == typeof(Uri) => new Uri("https://example.com/image.png"),
			_ when type == typeof(Button.ButtonContentLayout) => new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Right, 7),
			_ when type == typeof(Brush) => new SolidColorBrush(Colors.Teal),
			_ when type == typeof(View) => new Label(),
			_ when type == typeof(Point) => new Point(0.25, 0.75),
			_ when type == typeof(CornerRadius) => new CornerRadius(1, 2, 3, 4),
			_ when type == typeof(IShape) => new Microsoft.Maui.Controls.Shapes.RoundRectangle(),
			_ when type == typeof(IDrawable) => new SampleDrawable(),
			_ when type == typeof(Microsoft.Maui.Controls.Shapes.Geometry) => new Microsoft.Maui.Controls.Shapes.RectangleGeometry(),
			_ when type == typeof(Microsoft.Maui.Controls.Shapes.Transform) => new Microsoft.Maui.Controls.Shapes.RotateTransform(45),
			_ when type == typeof(DoubleCollection) => new DoubleCollection([4]),
			_ when type == typeof(PointCollection) => new PointCollection([new Point(1, 2)]),
			_ when type == typeof(Page) => new ContentPage(),
			_ when type == typeof(IItemsLayout) || type == typeof(LinearItemsLayout) => new LinearItemsLayout(ItemsLayoutOrientation.Horizontal),
			_ when type == typeof(System.Windows.Input.ICommand) => new Command(static () => { }),
			_ when type == typeof(IEnumerable) || type == typeof(IList) => new List<string> { "a", "b", "c", "d" },
			{ IsEnum: true } => Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1),
			{ IsValueType: true } => Activator.CreateInstance(type),
			{ IsAbstract: false } when type.GetConstructor(Type.EmptyTypes) is not null => Activator.CreateInstance(type),
			_ => null
		};
	}

	sealed record Row(string Name, string Creation);

	sealed class SampleDrawable : IDrawable
	{
		public void Draw(ICanvas canvas, RectF dirtyRect) { }
	}

	sealed class InlineDispatcherProvider : IDispatcherProvider
	{
		readonly IDispatcher dispatcher = new InlineDispatcher();

		public IDispatcher GetForCurrentThread() => dispatcher;
	}

	sealed class InlineDispatcher : IDispatcher
	{
		public bool IsDispatchRequired => false;

		public bool Dispatch(Action action)
		{
			action();
			return true;
		}

		public bool DispatchDelayed(TimeSpan delay, Action action) => true;

		public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
	}
}