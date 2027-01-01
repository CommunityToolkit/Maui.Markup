using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record RebuildModel(string HintName, string Source);

[Generator(LanguageNames.CSharp)]
class RebuildOnHotReloadGenerator : IIncrementalGenerator
{
	const string interfaceName = "CommunityToolkit.Maui.Markup.__IRebuildOnHotReload";
	const int maximumHintNameLength = 150;

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var models = context.SyntaxProvider.ForAttributeWithMetadataName(
				RebuildAnalysis.AttributeName,
				static (node, _) => node is ClassDeclarationSyntax,
				CreateModels)
			.WithTrackingName("Rebuilds")
			.SelectMany(static (models, _) => models.AsImmutableArray())
			.WithTrackingName("RebuildFiles");

		context.RegisterSourceOutput(models, static (output, model) => output.AddSource(model.HintName, SourceText.From(model.Source, Encoding.UTF8)));
	}

	// Without them, the page only shows its start values after an edit
	internal static ImmutableArray<KeptValue> FindValuesOfOtherCode(RebuildCopy copy)
	{
		try
		{
			return copy.FindValuesOfOtherCode();
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			return [];
		}
	}

	static EquatableArray<RebuildModel> CreateModels(GeneratorAttributeSyntaxContext context, CancellationToken token)
	{
		// Hot Reload is off in Release apps. The attribute is [Conditional("DEBUG")], so the code and the attribute are there together
		if (context.TargetNode.SyntaxTree.Options is not CSharpParseOptions options || !options.PreprocessorSymbolNames.Contains("DEBUG")
			|| context.TargetSymbol is not INamedTypeSymbol type)
		{
			return ImmutableArray<RebuildModel>.Empty;
		}

		try
		{
			if (!IsFirstAttributedDeclaration(type, context.TargetNode, token))
			{
				return ImmutableArray<RebuildModel>.Empty;
			}

			var result = RebuildAnalysis.Analyze(type, context.SemanticModel.Compilation, token);
			if (result.Copy is RebuildCopy copy)
			{
				var values = FindValuesOfOtherCode(copy);

				return CreateFiles(type, copy.Parts, suffixes => GetRebuildMethods(type, copy, values, suffixes), context.SemanticModel.Compilation);
			}

			// .NET Hot Reload refuses an edit that adds or removes this interface, and then every later edit in the app. So the class also has it while it has a problem, or no UI of its own
			if (!RebuildAnalysis.CanGetGeneratedCode(type, token) || (result.InheritsRebuild && !RebuildAnalysis.InheritsGeneratedCode(type, context.SemanticModel.Compilation, token)))
			{
				return ImmutableArray<RebuildModel>.Empty;
			}

			var methods = result.InheritsRebuild
				? GetRebuildContent("base.__RebuildContent(shouldRunOnDisappearing, shouldRunOnAppearing);", needsOnAppearing: false) + GetValueMembers([])
				: GetOwnRebuildMethods(type, WriteMessageOfProblem(type), needsOnAppearing: false) + GetValueMembers([]);

			ImmutableArray<RebuildCode> parts = result.UnusedCode.IsEmpty ? [new(context.TargetNode, [])] : result.UnusedCode;
			var files = CreateFiles(type, parts, _ => methods, context.SemanticModel.Compilation);

			// The copy never runs, so one that doesn't compile is worth nothing, and the developer couldn't fix its error. Its members stay, because an edit that removes a member with lambdas can crash dotnet watch
			return !result.UnusedCode.IsEmpty && HasNewError(files, type, context.SemanticModel.Compilation, options, token)
				? CreateFiles(type, [.. parts.Select(static part => part with { Statements = [] })], _ => methods, context.SemanticModel.Compilation)
				: files;
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			// A generator that throws stops the rebuild of every page, so only this one goes without
			return ImmutableArray<RebuildModel>.Empty;
		}
	}

	// An app that doesn't compile can have the attribute on two parts of a class, and a second file with the same name would throw
	static bool IsFirstAttributedDeclaration(INamedTypeSymbol type, SyntaxNode declaration, CancellationToken token) =>
		type.GetAttributes().FirstOrDefault(static attribute => attribute.AttributeClass?.ToDisplayString() is RebuildAnalysis.AttributeName)?.ApplicationSyntaxReference?.GetSyntax(token) is SyntaxNode attribute
		&& attribute.SyntaxTree == declaration.SyntaxTree && declaration.Span.Contains(attribute.Span);

	// An error that the class's own code has too is the developer's, or it goes away with the code of another generator, which this one doesn't see
	static bool HasNewError(ImmutableArray<RebuildModel> files, INamedTypeSymbol type, Compilation compilation, CSharpParseOptions options, CancellationToken token)
	{
		var trees = files.Select(file => CSharpSyntaxTree.ParseText(file.Source, options, cancellationToken: token)).ToList();
		var errors = GetErrors(compilation.AddSyntaxTrees(trees), trees, token);

		return errors.Count > 0 && !errors.IsSubsetOf(GetErrors(compilation, type.DeclaringSyntaxReferences.Select(static reference => reference.SyntaxTree).Distinct(), token));
	}

	static HashSet<(string Id, string Message)> GetErrors(Compilation compilation, IEnumerable<SyntaxTree> trees, CancellationToken token) =>
	[
		.. trees.SelectMany(tree => compilation.GetSemanticModel(tree).GetDiagnostics(cancellationToken: token))
			.Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			.Select(static diagnostic => (diagnostic.Id, diagnostic.GetMessage(CultureInfo.InvariantCulture)))
	];

	// Each part gets a file of its own, because the parts can come from files with different usings
	static ImmutableArray<RebuildModel> CreateFiles(INamedTypeSymbol type, ImmutableArray<RebuildCode> parts, Func<List<string>, string> getRebuildMethods, Compilation compilation)
	{
		var suffixes = parts.Select((_, index) => index == parts.Length - 1 ? "" : (index + 1).ToString(CultureInfo.InvariantCulture)).ToList();

		return
		[
			.. parts.Select((part, index) => new RebuildModel(
				GetHintName(type, suffixes[index]),
				Emit(type, part, suffixes[index], index == parts.Length - 1 ? getRebuildMethods(suffixes) : "", compilation.GetSemanticModel(part.Context.SyntaxTree))))
		];
	}

	// The hash keeps names apart that differ only in case, or that lose characters here
	static string GetHintName(INamedTypeSymbol type, string suffix)
	{
		var fullName = RebuildAnalysis.GetFullName(type);
		var fileName = new string([.. fullName.Take(maximumHintNameLength).Select(static character => char.IsLetterOrDigit(character) || character is '.' ? character : '_')]);

		return $"{fileName}_{RebuildAnalysis.GetHash(fullName)}.Rebuild{suffix}.g.cs";
	}

	// Repeats the namespaces, usings and containing types, so that every name in the copied code means the same as where it comes from
	static string Emit(INamedTypeSymbol type, RebuildCode code, string suffix, string rebuildMethods, SemanticModel model)
	{
		// The constructor has the same warnings, trim and AOT ones too, and only there can the developer fix or suppress them
		var builder = new StringBuilder("// <auto-generated/>\n#pragma warning disable\n");
		builder.Append(model.GetNullableContext(code.Context.SpanStart).AnnotationsEnabled() ? "#nullable enable\n" : "#nullable disable\n");

		// A file without copied code needs no usings, and one that doesn't resolve would report its error a second time here
		var needsUsings = code.Statements.Length > 0;
		var blocks = 0;
		foreach (var ancestor in code.Context.AncestorsAndSelf().Reverse())
		{
			switch (ancestor)
			{
				case CompilationUnitSyntax unit:
					AppendUsings(unit.Externs, unit.Usings);
					break;
				case BaseNamespaceDeclarationSyntax declaration:
					builder.Append($"namespace {declaration.Name}\n{{\n");
					AppendUsings(declaration.Externs, declaration.Usings);
					blocks++;
					break;
				case TypeDeclarationSyntax declaration:
					var keyword = declaration is RecordDeclarationSyntax record ? $"record {record.ClassOrStructKeyword.ValueText}" : declaration.Keyword.ValueText;
					var parameters = declaration.TypeParameterList is TypeParameterListSyntax list
						? $"<{string.Join(", ", list.Parameters.Select(static parameter => $"{parameter.VarianceKeyword.ValueText} {parameter.Identifier.Text}".Trim()))}>"
						: "";

					builder.Append($"partial {keyword} {declaration.Identifier.Text}{parameters}");
					builder.Append(rebuildMethods.Length > 0 && SymbolEqualityComparer.Default.Equals(model.GetDeclaredSymbol(declaration), type)
						? $" : global::{interfaceName}\n{{\n"
						: "\n{\n");
					blocks++;
					break;
			}
		}

		// C# lets only a constructor or an init accessor assign readonly fields, and code can call an init accessor only while it creates the object.
		// Reflection calls it on the page that is on screen. An UnsafeAccessor would be an extern method, which .NET Hot Reload refuses to add, also in a new page
		builder.Append($$"""
			[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
			byte __HotReloadContent{{suffix}}
			{
			init
			{

			""");

		// The first edit crashes dotnet watch in .NET SDK 11.0.100 when the copy loses a lambda with the same number as one of the constructor.
		// So the last member, which every class has, always contains these. Another member can disappear with an edit, and then it must not have them without need.
		// Remove them in the .NET 12 upgrade, because apps can stay on SDK 11.0.1xx, which doesn't have the fix: https://github.com/dotnet/roslyn/pull/86796
		if (suffix.Length is 0 || code.HasLambdas)
		{
			builder.Append("global::System.GC.KeepAlive(new global::System.Action[] { ").Append(string.Concat(Enumerable.Repeat("static () => { }, ", 100))).Append("});\n");
		}

		foreach (var statement in code.Statements)
		{
			builder.Append(statement).Append('\n');
		}

		builder.Append("}\n}\n");

		builder.Append(rebuildMethods);
		builder.Append('}', blocks);
		builder.Append('\n');
		return builder.ToString();

		void AppendUsings(SyntaxList<ExternAliasDirectiveSyntax> externs, SyntaxList<UsingDirectiveSyntax> usings)
		{
			if (!needsUsings)
			{
				return;
			}

			foreach (var directive in externs.Cast<SyntaxNode>().Concat(usings.Where(static directive => directive.GlobalKeyword.IsKind(SyntaxKind.None))))
			{
				builder.Append(directive).Append('\n');
			}
		}
	}

	// dotnet watch shows no analyzer warnings after an edit, so one that brings MCTM024 would look as if it did nothing
	static string WriteMessageOfProblem(INamedTypeSymbol type) => $$"""
		const string __message = "{{RebuildAnalysis.GetFullName(type)}} keeps its old UI after a Hot Reload, because Markup can't rebuild it. The build warning MCTM024 says why";
		global::System.Diagnostics.Trace.TraceWarning(__message);
		global::System.Console.Error.WriteLine(__message);
		""";

	static string GetRebuildMethods(INamedTypeSymbol type, RebuildCopy copy, ImmutableArray<KeptValue> values, List<string> suffixes)
	{
		var className = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
		var calls = suffixes.Select(suffix => $"typeof({className}).GetProperty(\"__HotReloadContent{suffix}\", global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.NonPublic).SetMethod.Invoke(this, global::System.Reflection.BindingFlags.DoNotWrapExceptions, null, new object[] {{ (byte)0 }}, null);").ToList();
		if (copy.RunsOnHandlerChanging)
		{
			// Without a handler nothing runs: the page builds its UI when .NET MAUI gives it one
			calls = ["if (this.Handler is global::Microsoft.Maui.IElementHandler handler)\n{\nthis.OnHandlerChanging(new global::Microsoft.Maui.Controls.HandlerChangingEventArgs(handler, handler));\n}"];
		}

		var flagOfBaseClass = "";
		var putBack = "previousUI.PutBack();";
		if (copy.BaseClass is INamedTypeSymbol baseClass)
		{
			calls.Insert(copy.Parts.Count(static part => part.RunsBeforeBaseClass), $"this.{RebuildAnalysis.GetNameOfRebuildMethod(baseClass)}();\ndidBaseClassFinish = true;");
			flagOfBaseClass = "var didBaseClassFinish = false;\n";
			// The new Content of the base class stays on screen then, and it can have the new views of this class
			putBack = $$"""
				if (didBaseClassFinish)
				{
				values.GiveToNewViews();
				this.__ListValuesOfOtherCode(values);
				this.__startValues = global::CommunityToolkit.Maui.Markup.__ValuesOfOtherCode.GetUnchangedStartValues(this.__startValues, __GetStartValues());
				}
				else
				{
				{{putBack}}
				}
				""";
		}

		return GetOwnRebuildMethods(type, $$"""
			var previousUI = new global::CommunityToolkit.Maui.Markup.__PreviousUI();
			{{string.Concat(copy.PreviousUI.Select(static call => $"previousUI.{call};\n"))}}var values = new global::CommunityToolkit.Maui.Markup.__ValuesOfOtherCode(this.__startValues);
			this.__ListValuesOfOtherCode(values);
			{{flagOfBaseClass}}try
			{
			{{string.Join("\n", calls)}}
			}
			catch
			{
			{{putBack}}
			throw;
			}
			{{(copy.RemovesResources ? "previousUI.PutBackResourcesOfUnchangedContent();\n" : "")}}this.__startValues = __GetStartValues();
			values.GiveToNewViews();
			this.__ListValuesOfOtherCode(values);
			""", copy.NeedsOnAppearing, copy.RunsOnSizeAllocated) + GetValueMembers(values);
	}

	// Every class has these members, because .NET Hot Reload can refuse an edit that removes one. The field initializer never changes, so no edit changes a constructor.
	// Without NoInlining, a page that opens after an edit could still get the text from before the edit
	static string GetValueMembers(ImmutableArray<KeptValue> values) => $$"""

		string __startValues = __GetStartValues();

		[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
		static string __GetStartValues() => "|{{string.Concat(values.Select(static value => $"{value.StartValue}|"))}}";

		void __ListValuesOfOtherCode(global::CommunityToolkit.Maui.Markup.__ValuesOfOtherCode values)
		{
		{{string.Concat(values.Select(static value => $"values.{value.Call};\n"))}}}

		""";

	static string GetOwnRebuildMethods(INamedTypeSymbol type, string calls, bool needsOnAppearing, bool runsOnSizeAllocated = false)
	{
		if (type.IsSealed)
		{
			return GetRebuildContent(calls, needsOnAppearing, runsOnSizeAllocated);
		}

		// A derived class that only changes this Content calls the method first
		var method = RebuildAnalysis.GetNameOfRebuildMethod(type);

		return $$"""
			{{GetRebuildContent($"this.{method}();", needsOnAppearing, runsOnSizeAllocated)}}
			[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
			protected void {{method}}()
			{
			{{calls}}
			}

			""";
	}

	static string GetRebuildContent(string calls, bool needsOnAppearing, bool runsOnSizeAllocated = false)
	{
		if (runsOnSizeAllocated)
		{
			// The size is -1 until the first layout, which calls OnSizeAllocated itself
			calls += "\nif (this.Width >= 0 && this.Height >= 0)\n{\nthis.OnSizeAllocated(this.Width, this.Height);\n}";
		}

		const string content = "this.GetValue(global::Microsoft.Maui.Controls.ContentPage.ContentProperty)";
		var hasNewContent = $"!global::System.Object.ReferenceEquals(previousContent, {content})";

		// The finally block also runs when OnDisappearing throws, and Markup logs the exception afterwards.
		// After the UI code threw, OnAppearing only starts what OnDisappearing stopped, and fills new views that are on screen all the same, such as those of a base class. For other pages, it would add its views or handlers a second time.
		// The page is asked at run time whether it has an OnDisappearing, because a derived class that isn't partial runs the code of its base class
		var body = needsOnAppearing
			? $$"""
				var previousContent = {{content}};
				try
				{
				if (shouldRunOnDisappearing)
				{
				this.OnDisappearing();
				}
				}
				finally
				{
				try
				{
				{{calls}}
				}
				catch
				{
				if (shouldRunOnAppearing && ((shouldRunOnDisappearing && ((global::System.Action)this.OnDisappearing).Method.DeclaringType != typeof(global::Microsoft.Maui.Controls.Page)) || {{hasNewContent}}))
				{
				global::CommunityToolkit.Maui.Markup.__PreviousUI.StartAgain(this.OnAppearing);
				}
				throw;
				}
				if (shouldRunOnAppearing)
				{
				this.OnAppearing();
				}
				}
				"""
			: calls;

		return $$"""

			[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
			public void __RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing)
			{
			{{body}}
			}

			""";
	}
}