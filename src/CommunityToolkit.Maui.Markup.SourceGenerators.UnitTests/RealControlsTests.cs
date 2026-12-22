using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class RealControlsTests
{
	// The simple name of the registered type, and the property name
	const string registrationPattern = @"""\w+"" => [\w:.]*?(\w+)\.(\w+)Property,";

	// Properties that Markup already sets through an interface or a base type, so its method takes the call
	static readonly string[] namesThatMarkupCovers =
	[
		"Text", "TextColor", "FontSize", "FontFamily", "FontAttributes", "Padding", "Placeholder", "PlaceholderColor", "Source", "Aspect", "IsOpaque"
	];

	// Every other property whose call doesn't reach a generated method, and why
	static readonly (string Property, string Reason)[] expectedExceptions =
	[
		("AnimationBehavior.AnimateCommand: does not compile", "obsolete setter, which exists only for XAML Hot Reload"),
		("DrawingView.DrawAction: does not compile", "a delegate"),
		("Expander.Content: does not compile", "hides ContentView.Content"),
		("Expander.HandleHeaderTapped: does not compile", "a delegate"),
		("MultiValidationBehavior.Value: does not compile", "ValidationBehavior<T>, which another control opts in, declares Value again with another type"),
		("Popup.HorizontalOptions: does not compile", "hides View.HorizontalOptions"),
		("Popup.VerticalOptions: does not compile", "hides View.VerticalOptions"),
		("PopupOptions.OnTappingOutsideOfPopup: does not compile", "a delegate"),
		("RatingView.FillWhenTapped: does not compile", "obsolete"),
		("ValidationBehavior.Value: does not compile", "ValidationBehavior<T>, which another control opts in, declares Value again with another type")
	];

	// A call that reaches Markup's method without a registration or a diagnostic, and why that is right
	static readonly (string Property, string Reason)[] expectedSilentCalls =
	[
		("Popup.Padding", "has no bindable property of its own, so Markup sets the one it shares with its base type")
	];

	static readonly string[] expectedRegistrations =
	[
		"AvatarView.FontAttributes", "AvatarView.FontFamily", "AvatarView.FontSize", "AvatarView.Text", "AvatarView.TextColor", "SegmentedControl.TextColor"
	];

	static readonly string[] controlsWithoutSettableProperties = ["SelectAllTextBehavior", "SetFocusOnEntryCompletedBehavior", "ValueConverterExtension", "LazyView"];

	[Test]
	public void EveryCommunityToolkitProperty_HasAMethodOrAnExpectedReason()
	{
		// Arrange
		var references = GeneratorTestHost.CreateCompilation("Probe", []);
		var bindableObject = references.GetTypeByMetadataName("Microsoft.Maui.Controls.BindableObject")!;
		var controls = GeneratorTestHost.References
			.Select(reference => references.GetAssemblyOrModuleSymbol(reference))
			.OfType<IAssemblySymbol>()
			.Where(static assembly => assembly.Name is "CommunityToolkit.Maui" or "CommunityToolkit.Maui.Core")
			.SelectMany(static assembly => GetTypes(assembly.GlobalNamespace))
			.Where(type => type is { DeclaredAccessibility: Accessibility.Public, TypeKind: TypeKind.Class, IsStatic: false, IsGenericType: false } && IsDerivedFrom(type, bindableObject))
			.OrderBy(GetName, StringComparer.Ordinal)
			.ToList();

		var attributes = new StringBuilder();
		var statements = new StringBuilder("using CommunityToolkit.Maui.Markup;\nstatic class Calls\n{\nstatic void Run()\n{\n");
		var calls = new List<(string Name, string DeclaredName, bool HidesMauiProperty)>();

		foreach (var control in controls)
		{
			attributes.Append($"[assembly: CommunityToolkit.Maui.Markup.GenerateMarkupExtensions(typeof({GetName(control)}))]\n");

			foreach (var property in GetSettableProperties(control))
			{
				calls.Add(($"{control.Name}.{property.Name}", $"{property.ContainingType.Name}.{property.Name}", HidesMauiProperty(property)));
				statements.Append($"default({GetName(control)})!.{property.Name}(default({GetName(property.Type)})!);\n");
			}
		}

		var compilation = GeneratorTestHost.CreateCompilation("App",
		[
			GeneratorTestHost.Parse(attributes.ToString(), "Attributes.cs"),
			GeneratorTestHost.Parse(statements.Append("}\n}\n").ToString(), "Calls.cs")
		]);

		// Act
		var (output, result) = GeneratorTestHost.Run(compilation);

		// Assert
		var registrations = AppModeHost.GetMarkupFiles(result)
			.Where(static file => file.HintName is "MarkupPropertyRegistrations.g.cs")
			.SelectMany(static file => Regex.Matches(file.SourceText.ToString(), registrationPattern))
			.Select(static match => $"{match.Groups[1].Value}.{match.Groups[2].Value}")
			.ToList();
		var diagnostics = result.Diagnostics.Select(static diagnostic => (diagnostic.Id, Message: diagnostic.GetMessage(CultureInfo.InvariantCulture))).ToList();
		var callTree = output.SyntaxTrees.Single(static tree => tree.FilePath is "Calls.cs");
		var semanticModel = output.GetSemanticModel(callTree);
		var errorsElsewhere = output.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error && diagnostic.Location.SourceTree != callTree);
		var statementNodes = callTree.GetRoot().DescendantNodes().OfType<ExpressionStatementSyntax>().ToList();

		var exceptions = new List<string>();
		var silentCalls = new List<string>();
		for (var i = 0; i < calls.Count; i++)
		{
			var (name, declaredName, hidesMauiProperty) = calls[i];
			var propertyName = name.Substring(name.IndexOf('.') + 1);

			if (semanticModel.GetSymbolInfo(statementNodes[i].Expression).Symbol is not IMethodSymbol method)
			{
				exceptions.Add($"{name}: does not compile");
			}
			else if (!SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, output.Assembly))
			{
				if (!hidesMauiProperty && !namesThatMarkupCovers.Contains(propertyName, StringComparer.Ordinal))
				{
					exceptions.Add($"{name}: {method.ContainingType.Name}");
				}

				if (!registrations.Contains(declaredName) && !diagnostics.Any(diagnostic => diagnostic.Message.Contains($"'{declaredName}'", StringComparison.Ordinal)))
				{
					silentCalls.Add(declaredName);
				}
			}
		}

		using (Assert.EnterMultipleScope())
		{
			Assert.That(errorsElsewhere, Is.Empty);
			Assert.That(statementNodes, Has.Count.EqualTo(calls.Count));
			Assert.That(calls, Has.Count.GreaterThan(100));
			Assert.That(exceptions, Is.EquivalentTo(expectedExceptions.Select(static exception => exception.Property)));
			Assert.That(silentCalls.Distinct(), Is.EquivalentTo(expectedSilentCalls.Select(static call => call.Property)));
			Assert.That(registrations, Is.EqualTo(expectedRegistrations));
			Assert.That(diagnostics.Where(static diagnostic => diagnostic.Id is MarkupDiagnosticIds.HiddenMemberSkipped).Select(static diagnostic => diagnostic.Message), Is.EqualTo(new[] { "No method was generated for 'Popup.Margin', because it hides 'View.Margin' and Markup's Margin() sets the hidden property. Use .Set(Popup.MarginProperty, value)." }));
			Assert.That(diagnostics.Where(static diagnostic => diagnostic.Id is not MarkupDiagnosticIds.HiddenMemberSkipped), Is.EqualTo(controlsWithoutSettableProperties.Select(static control => (MarkupDiagnosticIds.NothingGenerated, $"No methods were generated for '{control}': its source declares no settable property that needs a method"))));
		}
	}

	static IEnumerable<INamedTypeSymbol> GetTypes(INamespaceSymbol namespaceSymbol) =>
		namespaceSymbol.GetTypeMembers().Concat(namespaceSymbol.GetNamespaceMembers().SelectMany(GetTypes));

	static bool IsDerivedFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
	{
		for (var current = type.BaseType; current is not null; current = current.BaseType)
		{
			if (SymbolEqualityComparer.Default.Equals(current, baseType))
			{
				return true;
			}
		}

		return false;
	}

	// The properties that a developer can set on the control, down to the first MAUI type
	static IEnumerable<IPropertySymbol> GetSettableProperties(INamedTypeSymbol control)
	{
		var names = new HashSet<string>(StringComparer.Ordinal);

		for (var type = control; type is not null && type.ContainingAssembly.Name is not "Microsoft.Maui.Controls" && type.SpecialType is not SpecialType.System_Object; type = type.BaseType)
		{
			foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
			{
				if (property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, IsOverride: false }
					&& names.Add(property.Name)
					&& property.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false })
				{
					yield return property;
				}
			}
		}
	}

	static bool HidesMauiProperty(IPropertySymbol property)
	{
		for (var type = property.ContainingType.BaseType; type is not null; type = type.BaseType)
		{
			if (type.ContainingAssembly.Name is "Microsoft.Maui.Controls" && type.GetMembers(property.Name).Any(static member => member.DeclaredAccessibility is Accessibility.Public))
			{
				return true;
			}
		}

		return false;
	}

	static string GetName(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}