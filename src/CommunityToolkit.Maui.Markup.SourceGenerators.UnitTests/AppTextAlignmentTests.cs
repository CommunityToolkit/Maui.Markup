using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Maui;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// The alignment methods of an app's own ITextAlignment classes. An app can name their classes and parameters, so those names must not change.
[TestFixture]
class AppTextAlignmentTests
{
	const string markupNamespaceName = "CommunityToolkit.Maui.Markup";
	const string settableProperties = "{ public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } }";
	const string otherControl = $"public class OtherControl : View, ITextAlignment {settableProperties}";

	static readonly string[] horizontalMethodNames = ["TextStart", "TextCenterHorizontal", "TextEnd", "TextJustify", "TextLeft", "TextRight", "TextLeft", "TextRight"];
	static readonly string[] verticalMethodNames = ["TextTop", "TextCenterVertical", "TextBottom"];

	static IEnumerable<TestCaseData> ControlsThatGeneratedCodeCanName =>
	[
		CreateCase("NoNamespace", $"public class Badge : View, ITextAlignment {settableProperties}", new CalledControl("Badge")),
		CreateCase("NamespaceThatStartsWithMaui", $"namespace Maui.Demo {{ public class Badge : View, ITextAlignment {settableProperties} }}", new CalledControl("Maui.Demo.Badge")),
		CreateCase("NestedInAPublicClass", $"namespace Demo {{ public class Page {{ public class Badge : View, ITextAlignment {settableProperties} }} }}", new CalledControl("Demo.Page.Badge")),
		CreateCase("NestedInAnInternalClass", $"namespace Demo {{ class Page {{ public class Badge : View, ITextAlignment {settableProperties} }} }}", new CalledControl("Demo.Page.Badge")),
		CreateCase("Sealed", $"namespace Demo {{ public sealed class Badge : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Badge")),
		CreateCase("SealedGeneric", $"namespace Demo {{ public sealed class Choice<T> : View, ITextAlignment where T : class, IComparable<T> {settableProperties} }}", new CalledControl("Demo.Choice<string>")),
		CreateCase("SameNameInTwoNamespaces", $"namespace Demo.Lists {{ public class Badge : View, ITextAlignment {settableProperties} }} namespace Demo.Cards {{ class Badge : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Lists.Badge"), new CalledControl("Demo.Cards.Badge")),
		CreateCase("SameNameInTwoClasses", $"namespace Demo {{ class List {{ public class Badge : View, ITextAlignment {settableProperties} }} class Card {{ public class Badge : View, ITextAlignment {settableProperties} }} }}", new CalledControl("Demo.List.Badge"), new CalledControl("Demo.Card.Badge")),
		CreateCase("SameNameWithATypeParameter", $"namespace Demo {{ public class Choice : View, ITextAlignment {settableProperties} public class Choice<T> : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Choice"), new CalledControl("Demo.Choice<int>", "<Demo.Choice<int>, int>")),
		CreateCase("SameNameInAnotherCase", $"namespace Demo.Lists {{ public class CheckLabel : View, ITextAlignment {settableProperties} }} namespace Demo.Cards {{ public class Checklabel : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Lists.CheckLabel"), new CalledControl("Demo.Cards.Checklabel")),
		CreateCase("GetterOnlyOverrideOfABaseClassProperty", "namespace Demo { public class Field : View { public TextAlignment HorizontalTextAlignment { get; set; } public virtual TextAlignment VerticalTextAlignment { get; set; } } public class Badge : Field, ITextAlignment { public override TextAlignment VerticalTextAlignment => base.VerticalTextAlignment; } }", new CalledControl("Demo.Badge")),
		CreateCase("TypeParameterThatConstrainsAnother", $"namespace Demo {{ public class Choice<TItem, TBase> : View, ITextAlignment where TItem : TBase {settableProperties} }}", new CalledControl("Demo.Choice<string, object>", "<Demo.Choice<string, object>, string, object>")),
		CreateCase("ConstraintWithATypeArgument", $"namespace Demo {{ public class Choice<T> : View, ITextAlignment where T : struct, IComparable<T> {settableProperties} }}", new CalledControl("Demo.Choice<int>", "<Demo.Choice<int>, int>")),
		CreateCase("ConstraintInANamespaceThatStartsWithMaui", $"namespace Maui.Demo {{ public class Item {{ }} public class Choice<T> : View, ITextAlignment where T : Item {settableProperties} }}", new CalledControl("Maui.Demo.Choice<Maui.Demo.Item>", "<Maui.Demo.Choice<Maui.Demo.Item>, Maui.Demo.Item>")),
		CreateCase("AppTypeNamedTextAlignment", "public enum TextAlignment { Left } namespace Demo { public class Badge : View, ITextAlignment { public Microsoft.Maui.TextAlignment HorizontalTextAlignment { get; set; } public Microsoft.Maui.TextAlignment VerticalTextAlignment { get; set; } } }", new CalledControl("Demo.Badge")),
		CreateCase("PartialWithTheBaseListOnTheSecondDeclaration", $"namespace Demo {{ public partial class Badge {{ }} public partial class Badge : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Badge")),
		CreateCase("PartialWithABaseListOnEachDeclaration", $"namespace Demo {{ public partial class Badge : View {{ }} public partial class Badge : ITextAlignment {settableProperties} }}", new CalledControl("Demo.Badge")),
		CreateCase("BothPropertiesNullable", "namespace Demo { public class Badge : View, ITextAlignment { public TextAlignment? HorizontalTextAlignment { get; set; } public TextAlignment? VerticalTextAlignment { get; set; } TextAlignment ITextAlignment.HorizontalTextAlignment => HorizontalTextAlignment ?? TextAlignment.Justify; TextAlignment ITextAlignment.VerticalTextAlignment => VerticalTextAlignment ?? TextAlignment.Justify; } }", new CalledControl("Demo.Badge")),
		CreateCase("ObsoleteWithoutAnError", "namespace Demo { [Obsolete(\"Use OtherPage\")] public class Page { [Obsolete(\"Use OtherControl\")] public class Badge : View, ITextAlignment { [Obsolete(\"Use OtherAlignment\")] public TextAlignment HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } } } }", new CalledControl("Demo.Page.Badge")),
		CreateCase("UnsealedGeneric", $"namespace Demo {{ public class Box<T> : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Box<int>")),
		CreateCase("SubclassOfAnUnsealedGeneric", $"namespace Demo {{ public class Box<T> : View, ITextAlignment {settableProperties} public class IntBox : Box<int> {{ }} }}", new CalledControl("Demo.IntBox")),
		CreateCase("UnsealedGenericWithTwoTypeParameters", $"namespace Demo {{ public class Pair<TKey, TValue> : View, ITextAlignment {settableProperties} }}", new CalledControl("Demo.Pair<string, int>")),
		CreateCase("UnsealedGenericWithConstraints", $"namespace Demo {{ public class Choice<T, TBase> : View, ITextAlignment where T : class, TBase, IComparable<T> where TBase : class {settableProperties} }}", new CalledControl("Demo.Choice<string, object>")),
		CreateCase("OnePropertyNullable", "namespace Demo { public class Badge : View, ITextAlignment { public TextAlignment? HorizontalTextAlignment { get; set; } public TextAlignment VerticalTextAlignment { get; set; } TextAlignment ITextAlignment.HorizontalTextAlignment => HorizontalTextAlignment ?? TextAlignment.Justify; } }", new CalledControl("Demo.Badge"))
	];

	[TestCase("PublicAppControl", "public class PublicAppControl", "")]
	[TestCase("InternalAppControl", "class InternalAppControl", "")]
	[TestCase("GenericAppControl", "public class GenericAppControl<TItem, TValue>", " where TItem : class where TValue : struct")]
	public void AppControl_KeepsTheAlignmentMethodsOf9_0_0(string className, string declaration, string constraints)
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			{{declaration}} : View, ITextAlignment{{constraints}}
			{
				public TextAlignment HorizontalTextAlignment { get; set; }

				public TextAlignment VerticalTextAlignment { get; set; }
			}
			""");

		// Act
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		AppModeHost.AssertNoErrors(output);
		var generated = result.Results.SelectMany(static generatorResult => generatorResult.GeneratedSources)
			.Single(file => file.HintName == $"{className}TextAlignmentExtensions.g.cs");

		Snapshot.AssertMatches($"TextAlignment/{className}.txt", generated.SourceText.ToString());
	}

	[TestCaseSource(nameof(ControlsThatGeneratedCodeCanName))]
	public void ControlThatGeneratedCodeCanName_GetsMethodsThatAlignItsText(string source, CalledControl[] controls)
	{
		// Act
		var assembly = BuildAndLoad(source, controls);
		var alignedControls = controls.Select((_, index) => (
			Centered: CreateControl(assembly, $"Calls{index}.Centered"),
			LeftInLeftToRight: CreateControl(assembly, $"Calls{index}.LeftToRight.LeftAligned"),
			LeftInRightToLeft: CreateControl(assembly, $"Calls{index}.RightToLeft.LeftAligned"))).ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(alignedControls.Select(static control => (control.Centered?.HorizontalTextAlignment, control.Centered?.VerticalTextAlignment)), Is.All.EqualTo((TextAlignment.Center, TextAlignment.Center)));
			Assert.That(alignedControls.Select(static control => control.LeftInLeftToRight?.HorizontalTextAlignment), Is.All.EqualTo(TextAlignment.Start));
			Assert.That(alignedControls.Select(static control => control.LeftInRightToLeft?.HorizontalTextAlignment), Is.All.EqualTo(TextAlignment.End));
		}
	}

	[TestCase("new Demo.Box<int>().TextCenter()", "Demo.Box<int>", TestName = "{m}(GenericControl)")]
	[TestCase("new Demo.IntBox().TextCenter()", "Demo.Box<int>", TestName = "{m}(Subclass)")]
	[TestCase("new Demo.IntBox().TextCenter<Demo.IntBox, int>()", "Demo.IntBox", TestName = "{m}(SubclassWithTypeArguments)")]
	public void CallOnAnUnsealedGenericControl_ReturnsTheTypeOfTheMethodItBindsTo(string call, string expectedTypeName)
	{
		// Arrange
		var source = AppModeHost.App($"public class Box<T> : View, ITextAlignment {settableProperties} public class IntBox : Box<int> {{ }} static class Calls {{ static object Align() => {call}; }}");

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));
		var callingTree = output.SyntaxTrees.Single(static tree => tree.ToString().Contains("static class Calls", StringComparison.Ordinal));
		var invocation = callingTree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Single();
		var returnType = output.GetSemanticModel(callingTree).GetTypeInfo(invocation).Type;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(returnType?.ToDisplayString(), Is.EqualTo(expectedTypeName));
		}
	}

	[Test]
	public void ControlWhoseAlignmentPropertiesComeFromAnotherGenerator_GetsMethodsThatAlignItsText()
	{
		// Act
		var assembly = BuildAndLoad("namespace Demo { public partial class Badge : View, ITextAlignment { } }", [new CalledControl("Demo.Badge")], new AlignmentPropertiesGenerator().AsSourceGenerator());
		var centered = CreateControl(assembly, "Calls0.Centered");
		var leftInLeftToRight = CreateControl(assembly, "Calls0.LeftToRight.LeftAligned");
		var leftInRightToLeft = CreateControl(assembly, "Calls0.RightToLeft.LeftAligned");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((centered?.HorizontalTextAlignment, centered?.VerticalTextAlignment), Is.EqualTo((TextAlignment.Center, TextAlignment.Center)));
			Assert.That(leftInLeftToRight?.HorizontalTextAlignment, Is.EqualTo(TextAlignment.Start));
			Assert.That(leftInRightToLeft?.HorizontalTextAlignment, Is.EqualTo(TextAlignment.End));
		}
	}

	[TestCase($"public class Page {{ class Badge : View, ITextAlignment {settableProperties} }}", TestName = "{m}(PrivateNested)")]
	[TestCase($"public class Field : View {settableProperties} public class Page {{ class Badge : Field, ITextAlignment {{ }} }}", TestName = "{m}(PrivateNestedWithInheritedProperties)")]
	[TestCase($"public class Page {{ protected class Badge : View, ITextAlignment {settableProperties} }}", TestName = "{m}(ProtectedNested)")]
	[TestCase($"public class Page {{ class Row {{ public class Badge : View, ITextAlignment {settableProperties} }} }}", TestName = "{m}(NestedInAPrivateClass)")]
	[TestCase($"public class Page<T> {{ public class Badge : View, ITextAlignment {settableProperties} }}", TestName = "{m}(NestedInAGenericClass)")]
	[TestCase($"file class Badge : View, ITextAlignment {settableProperties}", TestName = "{m}(FileLocal)")]
	[TestCase($"[Obsolete(\"Use OtherControl\", true)] public class Badge : View, ITextAlignment {settableProperties}", TestName = "{m}(ObsoleteWithAnError)")]
	[TestCase($"[Obsolete(\"Use OtherPage\", true)] public class Page {{ public class Row {{ public class Badge : View, ITextAlignment {settableProperties} }} }}", TestName = "{m}(NestedInAnObsoleteClassWithAnError)")]
	[TestCase("public class Badge : View, ITextAlignment { public TextAlignment HorizontalTextAlignment => TextAlignment.Center; public TextAlignment VerticalTextAlignment => TextAlignment.Center; }", TestName = "{m}(NothingToSet)")]
	public void ControlThatGeneratedCodeCannotUse_IsLeftOutAndOthersKeepTheirMethods(string declaration)
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App($"{declaration}\n{otherControl}\nstatic class Calls {{ static OtherControl Align(OtherControl control) => control.TextCenter(); }}"));

		// Act
		var (output, result) = GeneratorTestHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(result.Diagnostics, Is.Empty);
			Assert.That(GetAlignmentClasses(output).Select(static type => type.Name).Distinct(), Is.EqualTo(new[] { "TextAlignmentExtensions_OtherControl" }));
		}
	}

	[TestCase("public TextAlignment {0} => TextAlignment.Center;", TestName = "{m}(NoSetter)")]
	[TestCase("public TextAlignment {0} {{ get; private set; }}", TestName = "{m}(PrivateSetter)")]
	[TestCase("public TextAlignment {0} {{ get; init; }}", TestName = "{m}(InitSetter)")]
	[TestCase("TextAlignment ITextAlignment.{0} => TextAlignment.Center;", TestName = "{m}(ExplicitImplementation)")]
	[TestCase("public string {0} {{ get; set; }} = \"\"; TextAlignment ITextAlignment.{0} => TextAlignment.Center;", TestName = "{m}(PropertyOfAnotherType)")]
	[TestCase("[Obsolete(\"Use OtherAlignment\", true)] public TextAlignment {0} {{ get; set; }}", TestName = "{m}(ObsoletePropertyWithAnError)")]
	[TestCase("public TextAlignment {0} {{ get; [Obsolete(\"Use OtherAlignment\", true)] set; }}", TestName = "{m}(ObsoleteSetterWithAnError)")]
	public void AlignmentThatCannotBeSet_LeavesOutTheMethodsThatSetIt(string propertyFormat)
	{
		// Arrange
		var fixedHorizontal = string.Format(System.Globalization.CultureInfo.InvariantCulture, propertyFormat, "HorizontalTextAlignment");
		var fixedVertical = string.Format(System.Globalization.CultureInfo.InvariantCulture, propertyFormat, "VerticalTextAlignment");
		var source = AppModeHost.App(
			$$"""
			public class VerticalBadge : View, ITextAlignment { {{fixedHorizontal}} public TextAlignment VerticalTextAlignment { get; set; } }
			public class HorizontalBadge : View, ITextAlignment { public TextAlignment HorizontalTextAlignment { get; set; } {{fixedVertical}} }
			""");

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		var methodNames = GetAlignmentClasses(output).ToLookup(static type => type.Name, static type => type.GetMembers().OfType<IMethodSymbol>().Select(static method => method.Name));

		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(methodNames["TextAlignmentExtensions_VerticalBadge"].SelectMany(static names => names), Is.EquivalentTo(verticalMethodNames));
			Assert.That(methodNames["TextAlignmentExtensions_HorizontalBadge"].SelectMany(static names => names), Is.EquivalentTo(horizontalMethodNames));
		}
	}

	[TestCase("public class Page", "public", Accessibility.Public)]
	[TestCase("class Page", "public", Accessibility.Internal)]
	[TestCase("public class Page", "internal", Accessibility.Internal)]
	[TestCase("public class Page", "protected internal", Accessibility.Internal)]
	public void NestedControl_HasClassesThatAreAsVisibleAsTheControl(string container, string accessibility, Accessibility expected)
	{
		// Arrange
		var source = AppModeHost.App($"{container} {{ {accessibility} class Badge : View, ITextAlignment {settableProperties} }}");

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(GetAlignmentClasses(output).Select(static type => type.DeclaredAccessibility), Has.Exactly(3).Items.And.All.EqualTo(expected));
		}
	}

	[Test]
	public void ControlInTheMauiControlsNamespace_HasInternalClasses()
	{
		// Arrange
		var source = AppModeHost.Usings + $"namespace Microsoft.Maui.Controls {{ public class AppBadge : View, ITextAlignment {settableProperties} }}";

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(GetAlignmentClasses(output).Select(static type => type.DeclaredAccessibility), Has.Exactly(3).Items.And.All.EqualTo(Accessibility.Internal));
		}
	}

	[Test]
	public void NullableClassConstraint_StaysNullableOnTheMethods()
	{
		// Arrange
		var source = AppModeHost.App($"public class Choice<T> : View, ITextAlignment where T : class? {settableProperties}");

		// Act
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));
		var generated = result.Results.SelectMany(static generatorResult => generatorResult.GeneratedSources)
			.Single(static file => file.HintName is "ChoiceTextAlignmentExtensions.g.cs");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			AppModeHost.AssertNoErrors(output);
			Assert.That(generated.SourceText.ToString(), Does.Contain("where T : class?"));
		}
	}

	[Test]
	public void ControlsWithTheSameName_GetClassesNamedAfterTheirFullNames()
	{
		// Arrange
		var source = AppModeHost.Usings +
			$$"""
			namespace Demo.Lists { public class Badge : View, ITextAlignment {{settableProperties}} }
			namespace Demo.Cards { class Badge : View, ITextAlignment {{settableProperties}} }
			namespace Demo { {{otherControl}} }
			""";

		// Act
		var (output, _) = GeneratorTestHost.Run(AppModeHost.Compile(source));

		// Assert
		var classes = GetAlignmentClasses(output).Where(static type => type.ContainingNamespace.ToDisplayString() is markupNamespaceName).Select(static type => (type.Name, type.DeclaredAccessibility));

		Assert.That(classes, Is.EquivalentTo(new[]
		{
			("TextAlignmentExtensions_Demo_Lists_Badge", Accessibility.Public),
			("TextAlignmentExtensions_Demo_Cards_Badge", Accessibility.Internal),
			("TextAlignmentExtensions_OtherControl", Accessibility.Public)
		}));
	}

	static TestCaseData CreateCase(string name, string source, params CalledControl[] controls) => new TestCaseData(source, controls).SetArgDisplayNames(name);

	static Assembly BuildAndLoad(string source, CalledControl[] controls, params ISourceGenerator[] otherGenerators)
	{
		var calls = string.Concat(controls.Select(static (control, index) =>
			$$"""
			namespace Calls{{index}}
			{
				using CommunityToolkit.Maui.Markup;

				public static class Centered
				{
					public static object Create() => new {{control.TypeName}}().TextCenter{{control.TypeArguments}}();
				}

				namespace LeftToRight
				{
					using CommunityToolkit.Maui.Markup.LeftToRight;

					public static class LeftAligned
					{
						public static object Create() => new {{control.TypeName}}().TextEnd{{control.TypeArguments}}().TextLeft{{control.TypeArguments}}();
					}
				}

				namespace RightToLeft
				{
					using CommunityToolkit.Maui.Markup.RightToLeft;

					public static class LeftAligned
					{
						public static object Create() => new {{control.TypeName}}().TextStart{{control.TypeArguments}}().TextLeft{{control.TypeArguments}}();
					}
				}
			}

			"""));

		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(AppModeHost.Usings + source).AddSyntaxTrees(GeneratorTestHost.Parse(calls, "Calls.cs")), otherGenerators: otherGenerators);
		Assert.That(result.Diagnostics, Is.Empty);
		AppModeHost.AssertNoErrors(output);

		using var assembly = new MemoryStream();
		output.Emit(assembly);

		return Assembly.Load(assembly.ToArray());
	}

	static ITextAlignment? CreateControl(Assembly assembly, string callingClassName) => assembly.GetTypes().Single(type => type.FullName == callingClassName)
		.GetMethods(BindingFlags.Static | BindingFlags.Public).Single()
		.Invoke(null, null) as ITextAlignment;

	static IEnumerable<INamedTypeSymbol> GetAlignmentClasses(Compilation output) =>
		output.GetSymbolsWithName(static name => name.StartsWith("TextAlignmentExtensions_", StringComparison.Ordinal), SymbolFilter.Type).OfType<INamedTypeSymbol>();

	// Type arguments make a call on an unsealed generic control use the TAssignable method
	public sealed record CalledControl(string TypeName, string TypeArguments = "");

	// Stands for a generator that writes the properties, such as one that turns [AutoBindable] fields into properties
	sealed class AlignmentPropertiesGenerator : IIncrementalGenerator
	{
		public void Initialize(IncrementalGeneratorInitializationContext context) => context.RegisterSourceOutput(context.CompilationProvider, static (output, _) =>
			output.AddSource("Badge.Alignment.g.cs", SourceText.From($"using Microsoft.Maui; namespace Demo; public partial class Badge {settableProperties}", System.Text.Encoding.UTF8)));
	}
}