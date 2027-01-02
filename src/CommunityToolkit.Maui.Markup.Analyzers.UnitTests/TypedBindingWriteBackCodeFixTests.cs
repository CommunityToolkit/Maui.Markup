using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.WriteBackTestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingWriteBackCodeFixTests
{
	const string passSetter = TypedBindingWriteBackCodeFixProvider.PassSetterEquivalenceKey;
	const string useOneWay = TypedBindingWriteBackCodeFixProvider.UseOneWayEquivalenceKey;
	const string useBindTwoWay = TypedBindingWriteBackCodeFixProvider.UseBindTwoWayEquivalenceKey;
	const string useBindToOnlyRead = TypedBindingWriteBackCodeFixProvider.UseBindToOnlyReadEquivalenceKey;
	const string useBind = TypedBindingWriteBackCodeFixProvider.UseBindEquivalenceKey;
	const string useBindWithSetter = TypedBindingWriteBackCodeFixProvider.UseBindWithSetterEquivalenceKey;
	const string removeCast = TypedBindingWriteBackCodeFixProvider.RemoveCastEquivalenceKey;
	const string useSelectedItem = TypedBindingWriteBackCodeFixProvider.UseSelectedItemEquivalenceKey;

	[TestCase(
		"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { });""",
		"""new Label().Bind(Label.TextProperty, static (string text) => text);""")]
	[TestCase(
		"""new Label().Bind({|#0:static (string text) => text|}, setter: static (string text, string? value) => { });""",
		"""new Label().Bind(static (string text) => text);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { });""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { }, BindingMode.TwoWay);""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, null, BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, convertBack: static (string? text) => text!, setter: static (text, value) => { }, convert: static text => text!);""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, convert: static text => text!, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Label().Bind(Label.TextProperty, {|#0:static text => text|}, static (string text, string? value) => { });""",
		"""new Label().Bind(Label.TextProperty, static (string text) => text);""")]
	public async Task CodeFix_ItemItselfWithSetter_RemovesIt(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), ItemItself(), Create(fixedCall));
	}

	[TestCase("BindingMode.TwoWay")]
	[TestCase("BindingMode.OneWayToSource")]
	public async Task CodeFix_ItemItselfWithAModeThatWritesBackAndNoSetter_ChangesItToOneWay(string mode)
	{
		// Arrange
		var code = Create($$"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, mode: {{mode}});""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Create("new Label().Bind(Label.TextProperty, static (string text) => text, mode: BindingMode.OneWay);"));
	}

	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|});""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});""",
		"""new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, null, BindingMode.TwoWay);""",
		"""new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, null, BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(mode: BindingMode.OneWayToSource, getter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty);""",
		"""new Entry().Bind(mode: BindingMode.OneWay, getter: static (ReadOnlyViewModel vm) => vm.Name, targetProperty: Entry.TextProperty);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $"{count}");""",
		"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, convert: static (int count) => $"{count}", mode: BindingMode.OneWay);""")]
	[TestCase(
		"""TypedBindingExtensions.Bind(new Entry(), Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});""",
		"""TypedBindingExtensions.Bind(new Entry(), Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_CantWriteBack_UsesOneWay(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall));
	}

	[Test]
	public async Task CodeFix_ArgumentsOnTheirOwnLinesWithComments_KeepsThem()
	{
		// Arrange
		var code = Create(
			"""
			new Entry()
						.Bind(
							Entry.TextProperty, // the box
							{|#0:static (ReadOnlyViewModel vm) => vm.Name|} // read only
						)
						.Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name /* hint */);
			""");
		var fixedCode = Create(
			"""
			new Entry()
						.Bind(
							Entry.TextProperty, // the box
							static (ReadOnlyViewModel vm) => vm.Name, // read only
							mode: BindingMode.OneWay
						)
						.Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name /* hint */);
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_SetterOnItsOwnLine_RemovesTheLine()
	{
		// Arrange
		var code = Create(
			"""
			new Label().Bind(
							Label.TextProperty,
							{|#0:static (string text) => text|},
							static (text, value) => { });
			""");
		var fixedCode = Create(
			"""
			new Label().Bind(
							Label.TextProperty,
							static (string text) => text);
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), fixedCode);
	}

	[TestCase("string Name", "vm.Name", "static (vm, value) => { if (value is not null) vm.Name = value; }")]
	[TestCase("string? Name", "vm.Name", "static (vm, value) => vm.Name = value")]
	[TestCase("bool Name", "vm.Name", "static (vm, value) => vm.Name = value")]
	[TestCase("ViewModel? Child", "vm.Child!.Text", "static (vm, value) => { if (value is not null) vm.Child?.Text = value; }")]
	public async Task CodeFix_PrivateSetterBoundInItsOwnClass_PassesASetterFirst(string member, string getter, string setter)
	{
		// Arrange
		var property = member.StartsWith("bool", StringComparison.Ordinal) ? "CheckBox.IsCheckedProperty" : "Entry.TextProperty";

		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public {{member}} { get; private set; } = default!;
				public string Text { get; private set; } = string.Empty;

				void Create() => new {{property.Split('.')[0]}}().Bind({{property}}, {{arguments}});
			}
			""");

		var code = Source($$"""{|#0:static (ViewModel vm) => {{getter}}|}""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Source($"static (ViewModel vm) => {getter}, setter: {setter}"));
	}

	[TestCase("vm")]
	[TestCase("value")]
	public async Task CodeFix_PrivateSetterBoundInItsOwnClass_CanAlsoUseOneWay(string parameter)
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var getter = $"static (ViewModel {parameter}) => {parameter}.Name";

		// Act & Assert
		await VerifyCodeFixAsync(Source($$"""{|#0:{{getter}}|}"""), WriteBack(), Source($"{getter}, mode: BindingMode.OneWay"), useOneWay);
	}

	[Test]
	public async Task CodeFix_HandlersOverloadWithoutASetter_PassesOne()
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, {{handlers}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, {{handlers}}, setter: static (vm, value) => { if (value is not null) vm.Name = value; });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_PassSetterWithReorderedNamedArguments_AddsItAfterTheGetter()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind({{arguments}});
			}
			""");

		var code = Source("mode: BindingMode.TwoWay, getter: {|#0:static (ViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty");
		var fixedCode = Source("mode: BindingMode.TwoWay, getter: static (ViewModel vm) => vm.Name, setter: static (vm, value) => vm.Name = value, targetProperty: Entry.TextProperty");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_PrivateSetterBoundOutsideItsClass_OffersNoSetter()
	{
		// Arrange
		var code = Create("""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.PrivateName|});""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	// The testing library also runs Fix All in the document, the project and the solution.
	[TestCase(useOneWay, "mode: BindingMode.OneWay")]
	[TestCase(useBindTwoWay, "")]
	public async Task CodeFix_ChainedBindingsAndAnotherBinding_FixesAll(string fix, string mode)
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Name|}).Bind(Entry.TextProperty, {|#1:static (WritableViewModel vm) => vm.InternalName|});
					new Entry().Bind({|#2:static (WritableViewModel vm) => vm.Name|});
			""");
		var fixedCode = fix == useBindTwoWay
			? Create(
				"""
				new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Name).BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.InternalName);
						new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Name);
				""")
			: Create(
				$$"""
				new Entry().Bind(static (WritableViewModel vm) => vm.Name, {{mode}}).Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.InternalName, {{mode}});
						new Entry().Bind(static (WritableViewModel vm) => vm.Name, {{mode}});
				""");
		DiagnosticResult[] expected =
		[
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(0),
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(1),
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(2)
		];

		// Act & Assert
		await VerifyCodeFixAsync(code, expected, fixedCode, fix);
	}

	[TestCase(
		"""new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Name);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Child.Name|}, null, BindingMode.TwoWay);""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Child.Name);""")]
	[TestCase(
		"""new Entry().Bind(mode: BindingMode.TwoWay, getter: {|#0:static (WritableViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty, source: Other);""",
		"""new Entry().BindTwoWay(sourceProperty: static (WritableViewModel vm) => vm.Name, targetProperty: Entry.TextProperty, source: Other);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, setter: null, mode: BindingMode.TwoWay, source: Other);""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, source: Other);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, null, BindingMode.Default, null, Other);""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, Other);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $"{count}", convertBack: static text => int.Parse(text!));""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, convert: static (int count) => $"{count}", convertBack: static text => int.Parse(text!));""")]
	[TestCase(
		"""new Entry().Bind<Entry, WritableViewModel, string>(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new Entry().BindTwoWay<Entry, WritableViewModel, string>(Entry.TextProperty, static (WritableViewModel vm) => vm.Name);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:vm => vm.Name|}, source: Other);""",
		"""new Entry().BindTwoWay(Entry.TextProperty, (WritableViewModel vm) => vm.Name, source: Other);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (vm) => vm.Name|}, source: Other);""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, source: Other);""")]
	public async Task CodeFix_BindWithoutASetter_UsesBindTwoWay(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall), useBindTwoWay);
	}

	[Test]
	public async Task CodeFix_UseBindTwoWayWithComments_KeepsThem()
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty, // the box
							{|#0:static (WritableViewModel vm) => vm.Name|}, // the name
							null, // no setter
							BindingMode.TwoWay); // both ways
			""");
		var fixedCode = Create(
			"""
			new Entry().BindTwoWay(
							Entry.TextProperty, // the box
							static (WritableViewModel vm) => vm.Name // the name
			 // no setter
			); // both ways
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, useBindTwoWay);
	}

	[Test]
	public async Task CodeFix_UseBindTwoWayWithACommentBeforeAnotherArgument_KeepsIt()
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty,
							{|#0:static (WritableViewModel vm) => vm.Name|},
							setter: null, // no setter
							mode: BindingMode.TwoWay,
							source: Other);
			""");
		var fixedCode = Create(
			"""
			new Entry().BindTwoWay(
							Entry.TextProperty,
							static (WritableViewModel vm) => vm.Name, // no setter
							source: Other);
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, useBindTwoWay);
	}

	[TestCase(
		"""new SearchHandler().BindTwoWay(SearchHandler.ItemsSourceProperty, {|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new SearchHandler().Bind(SearchHandler.ItemsSourceProperty, static (WritableViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new CarouselView().BindTwoWay(CarouselView.LoopProperty, {|#0:static (ReadOnlyViewModel vm) => vm.IsOn|});""",
		"""new CarouselView().Bind(CarouselView.LoopProperty, static (ReadOnlyViewModel vm) => vm.IsOn, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_PropertyThatIsOneTimeByDefault_UsesBindThatKeepsFollowingTheSource(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), ControlCannotBindTwoWay(), Create(fixedCall), useBind);
	}

	[TestCase("BindingMode.TwoWay")]
	[TestCase("BindingMode.OneWayToSource")]
	public async Task CodeFix_UnwritableSourceOnAnAppProperty_UsesBindThatNamesOneWay(string defaultMode)
	{
		// Arrange
		string Source(string call) => CreateClass(
			$$"""
			public class Rating : View
			{
				public static readonly BindableProperty ScoreProperty = BindableProperty.Create("Score", typeof(string), typeof(Rating), null, {{defaultMode}});
			}

			public class Views
			{
				void Create() => new Rating().{{call}};
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(
			Source("BindTwoWay(Rating.ScoreProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|})"),
			UnwritableSource(),
			Source("Bind(Rating.ScoreProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay)"),
			useBindToOnlyRead);
	}

	[TestCase(
		"""
		new Entry().Bind(
						Entry.TextProperty,
						{|#0:static (WritableViewModel vm) => vm.Name|},
						source: Other,
						// only the name may be edited
						mode: BindingMode.TwoWay);
		""",
		"""
		new Entry().BindTwoWay(
						Entry.TextProperty,
						static (WritableViewModel vm) => vm.Name,
						source: Other
						// only the name may be edited
						);
		""")]
	[TestCase(
		"""
		new Entry().Bind(
						// both ways
						mode: BindingMode.TwoWay,
						targetProperty: Entry.TextProperty,
						getter: {|#0:static (WritableViewModel vm) => vm.Name|});
		""",
		"""
		new Entry().BindTwoWay(
						// both ways
						targetProperty: Entry.TextProperty,
						sourceProperty: static (WritableViewModel vm) => vm.Name);
		""")]
	[TestCase(
		"""
		new Entry().Bind(
						Entry.TextProperty,
						{|#0:static (WritableViewModel vm) => vm.Name|},
						// the box writes
						mode: BindingMode.TwoWay,
						// the view model
						source: Other);
		""",
		"""
		new Entry().BindTwoWay(
						Entry.TextProperty,
						static (WritableViewModel vm) => vm.Name,
						// the box writes
						// the view model
						source: Other);
		""")]
	public async Task CodeFix_UseBindTwoWayWithACommentAboveTheRemovedMode_KeepsItOnItsOwnLine(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall), useBindTwoWay);
	}

	[TestCase(
		"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (WritableViewModel vm) => (object)vm.Count|});""",
		"""new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Count);""")]
	[TestCase(
		"""new Slider().BindTwoWay({|#0:static (WritableViewModel vm) => (double)vm.Count|});""",
		"""new Slider().BindTwoWay(static (WritableViewModel vm) => vm.Count);""")]
	public async Task CodeFix_CastInTheLambda_RemovesIt(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), NothingToWriteBack(), Create(fixedCall), removeCast);
	}

	[TestCase(
		"""new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new Picker().BindTwoWay(Picker.SelectedItemProperty, static (WritableViewModel vm) => vm.Name);""")]
	[TestCase(
		"""new Picker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Selection|});""",
		"""new Picker().BindTwoWay(Picker.SelectedItemProperty, static (WritableViewModel vm) => vm.Selection);""")]
	public async Task CodeFix_SourceThatAPickersIndexCannotBecome_BindsTheSelectedItem(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), UnwritableSource(), Create(fixedCall), useSelectedItem);
	}

	[TestCase("new Picker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Day|});")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Day|});")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Holiday|});")]
	public async Task CodeFix_EnumOnAPickersIndex_DoesNotOfferTheSelectedItem(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyNoCodeFixAsync(code, useSelectedItem, UnwritableSource());
	}

	[TestCase("Picker", "Picker.SelectedIndexProperty")]
	[TestCase("Slider", "Slider.ValueProperty")]
	public async Task CodeFix_EnumOnANumber_UsesBindToOnlyRead(string control, string property)
	{
		// Arrange
		var code = Create($"new {control}().BindTwoWay({property}, {{|#0:static (WritableViewModel vm) => vm.Day|}});");
		var fixedCode = Create($"new {control}().Bind({property}, static (WritableViewModel vm) => vm.Day, mode: BindingMode.OneWay);");

		// Act & Assert
		await VerifyCodeFixAsync(code, UnwritableSource(), fixedCode, useBindToOnlyRead);
	}

	[TestCase("Cities")]
	[TestCase("Towns")]
	public async Task CodeFix_CollectionViewDefaultPropertyWithAList_UsesBind(string member)
	{
		// Arrange
		var code = Create(
			$$"""
			new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.{{member}}|});
			new CollectionView().BindTwoWay({|#1:static (WritableViewModel vm) => vm.{{member}}|});
			""");
		var fixedCode = Create(
			$$"""
			new CollectionView().Bind(static (WritableViewModel vm) => vm.{{member}});
			new CollectionView().Bind(static (WritableViewModel vm) => vm.{{member}});
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, [ControlCannotBindTwoWay(), new DiagnosticResult(TypedBindingWriteBackAnalyzer.ControlCannotBindTwoWayDiagnosticId, DiagnosticSeverity.Warning).WithLocation(1)], fixedCode, useBind);
	}

	[TestCase("Cities")]
	[TestCase("Towns")]
	public async Task CodeFix_CollectionViewDefaultPropertyWithAList_DoesNotOfferTheSelectedItem(string member)
	{
		// Arrange
		var code = Create($"new CollectionView().BindTwoWay({{|#0:static (WritableViewModel vm) => vm.{member}|}});");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, useSelectedItem, ControlCannotBindTwoWay());
	}

	[TestCase("static (WritableViewModel vm) => (string)vm.Cost")]
	[TestCase("static (WritableViewModel vm) => (string)vm.Sku")]
	public async Task CodeFix_ConversionThatTheAppDefines_DoesNotOfferToRemoveTheCast(string lambda)
	{
		// Arrange
		var code = Create($$"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:{{lambda}}|});""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, removeCast, NothingToWriteBack());
	}

	[TestCase(
		"""
		new Entry().Bind(
						// both ways
						mode: BindingMode.TwoWay, // yes
						// the text
						targetProperty: Entry.TextProperty,
						getter: {|#0:static (WritableViewModel vm) => vm.Name|});
		""",
		"""
		new Entry().BindTwoWay(
						// both ways
						// yes
						// the text
						targetProperty: Entry.TextProperty,
						sourceProperty: static (WritableViewModel vm) => vm.Name);
		""")]
	[TestCase(
		"""
		new Entry().Bind(mode: BindingMode.TwoWay, // yes
						targetProperty: Entry.TextProperty,
						getter: {|#0:static (WritableViewModel vm) => vm.Name|});
		""",
		"""
		new Entry().BindTwoWay(// yes
						targetProperty: Entry.TextProperty,
						sourceProperty: static (WritableViewModel vm) => vm.Name);
		""")]
	[TestCase(
		"""new Entry().Bind(mode: BindingMode.TwoWay, /* yes */ targetProperty: Entry.TextProperty, getter: {|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new Entry().BindTwoWay(/* yes */ targetProperty: Entry.TextProperty, sourceProperty: static (WritableViewModel vm) => vm.Name);""")]
	[TestCase(
		"""new Entry().Bind(mode: BindingMode.TwoWay /* yes */, targetProperty: Entry.TextProperty, getter: {|#0:static (WritableViewModel vm) => vm.Name|});""",
		"""new Entry().BindTwoWay(/* yes */ targetProperty: Entry.TextProperty, sourceProperty: static (WritableViewModel vm) => vm.Name);""")]
	public async Task CodeFix_UseBindTwoWayWithACommentBehindTheRemovedFirstArgument_KeepsIt(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall), useBindTwoWay);
	}

	[TestCase(0, "Use BindTwoWay", """new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name);""")]
	[TestCase(1, "Pass a setter that writes back", """new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, setter: static (vm, value) => { if (value is not null) vm.Name = value; });""")]
	[TestCase(2, "Only read with mode: BindingMode.OneWay", """new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_BindWithoutASetter_OffersTheFixesThatKeepWritingBackFirst(int index, string title, string fixedCall)
	{
		// Arrange
		var code = Create("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});""");

		// Act & Assert
		await VerifyCodeFixAtIndexAsync(code, WriteBack(), Create(fixedCall), index, title);
	}

	[TestCase(0, "Remove the cast", """new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Count);""")]
	[TestCase(1, "Use Bind to only read", """new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => (object)vm.Count, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_CastInTheLambda_OffersToRemoveItFirst(int index, string title, string fixedCall)
	{
		// Arrange
		var code = Create("""new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (WritableViewModel vm) => (object)vm.Count|});""");

		// Act & Assert
		await VerifyCodeFixAtIndexAsync(code, NothingToWriteBack(), Create(fixedCall), index, title);
	}

	[TestCase(0, "Use Bind to only read", "Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name, mode: BindingMode.OneWay)")]
	[TestCase(1, "Use Bind with a setter", "Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name, setter: static (vm, value) => vm.Name = value)")]
	public async Task CodeFix_PrivateSetterInItsOwnClass_OffersToOnlyReadFirst(int index, string title, string fixedCall)
	{
		// Arrange
		string Source(string call) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().{{call}};
			}
			""");

		// Act & Assert
		await VerifyCodeFixAtIndexAsync(
			Source("BindTwoWay(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|})"),
			UnwritableSource(),
			Source(fixedCall),
			index,
			title);
	}

	[Test]
	public async Task CodeFix_UseBind_HasItsTitle()
	{
		// Arrange
		var code = Create("new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});");
		var fixedCode = Create("new Label().Bind(Label.TextProperty, static (WritableViewModel vm) => vm.Name);");

		// Act & Assert
		await VerifyCodeFixTitleAsync(code, ControlCannotBindTwoWay(), fixedCode, useBind, "Use Bind");
	}

	[TestCase("Label", "Remove the setter", "static (string text) => text")]
	[TestCase("Entry", "Remove the setter and use mode: BindingMode.OneWay", "static (string text) => text, mode: BindingMode.OneWay")]
	public async Task CodeFix_RemoveSetter_TitleSaysWhatChanges(string control, string title, string fixedArguments)
	{
		// Arrange
		var code = Create($"new {control}().Bind({control}.TextProperty, {{|#0:static (string text) => text|}}, static (text, value) => {{ }});");
		var fixedCode = Create($"new {control}().Bind({control}.TextProperty, {fixedArguments});");

		// Act & Assert
		await VerifyCodeFixTitleAsync(code, ItemItself(), fixedCode, TypedBindingWriteBackCodeFixProvider.RemoveSetterEquivalenceKey, title);
	}

	[TestCase("CollectionView", "Child")]
	[TestCase("Picker", "Selection")]
	public async Task CodeFix_UseSelectedItem_TitleNamesTheControl(string control, string member)
	{
		// Arrange
		var code = Create($"new {control}().BindTwoWay({{|#0:static (WritableViewModel vm) => vm.{member}|}});");
		var fixedCode = Create($"new {control}().BindTwoWay({control}.SelectedItemProperty, static (WritableViewModel vm) => vm.{member});");
		var diagnostic = control is "Picker" ? UnwritableSource() : ControlCannotBindTwoWay();

		// Act & Assert
		await VerifyCodeFixTitleAsync(code, diagnostic, fixedCode, useSelectedItem, $"Bind {control}.SelectedItemProperty");
	}

	[Test]
	public async Task CodeFix_CollectionViewDefaultProperty_BindsTheSelectedItem()
	{
		// Arrange
		var code = Create("new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Child|});");
		var fixedCode = Create("new CollectionView().BindTwoWay(CollectionView.SelectedItemProperty, static (WritableViewModel vm) => vm.Child);");

		// Act & Assert
		await VerifyCodeFixAsync(code, ControlCannotBindTwoWay(), fixedCode, useSelectedItem);
	}

	[Test]
	public async Task CodeFix_CollectionViewDefaultPropertyWithOneItem_DoesNotOfferBind()
	{
		// Arrange
		var code = Create("new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Child|});");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, useBind, ControlCannotBindTwoWay());
	}

	[Test]
	public async Task CodeFix_EnumOnANumberWithoutASetter_DoesNotOfferASetter()
	{
		// Arrange
		var code = Create("new Picker().Bind({|#0:static (WritableViewModel vm) => vm.Day|});");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, stringFormat: "{0}");""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name) => name!, convertBack: static text => text!, targetNullValue: "none");""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name) => name!, convertBack: static text => text!, fallbackValue: "none");""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name, int parameter) => name!, convertBack: static (string? text, int parameter) => text!, converterParameter: 1);""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]);""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $"{count}");""")]
	[TestCase("""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});""")]
	[TestCase("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.OneWayToSource);""")]
	public async Task CodeFix_CallThatBindTwoWayCantReplace_DoesNotOfferIt(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyNoCodeFixAsync(code, useBindTwoWay, WriteBack());
	}

	[TestCase(
		"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (string text) => text|});""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Label().BindTwoWay({|#0:static (string text) => text|});""",
		"""new Label().Bind(static (string text) => text);""")]
	[TestCase(
		"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:(WritableViewModel _) => Other.Name|}, source: Other);""",
		"""new Entry().Bind(Entry.TextProperty, (WritableViewModel _) => Other.Name, source: Other, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Slider().BindTwoWay(Slider.ValueProperty, {|#0:static (WritableViewModel vm) => (double)vm.Count|});""",
		"""new Slider().Bind(Slider.ValueProperty, static (WritableViewModel vm) => (double)vm.Count, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Slider().BindTwoWay(Slider.ValueProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, static (double count) => count, static value => value, Other);""",
		"""new Slider().Bind(Slider.ValueProperty, static (WritableViewModel vm) => vm.Count, convert: static (double count) => count, source: Other, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_BindTwoWayThatNamesNoProperty_UsesBindToOnlyRead(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), ItemItself(), Create(fixedCall), useBindToOnlyRead);
	}

	[TestCase("static (WritableViewModel vm) => vm.Name + vm.Name")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Names[0]")]
	public async Task CodeFix_BindTwoWayThatBindCantReadEither_HasNoFix(string lambda)
	{
		// Arrange
		var code = Create($$"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:{{lambda}}|});""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, useBindToOnlyRead, ItemItself());
	}

	[TestCase(
		"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});""",
		"""new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().BindTwoWay(sourceProperty: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty);""",
		"""new Entry().Bind(getter: static (ReadOnlyViewModel vm) => vm.Name, targetProperty: Entry.TextProperty, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_SourceThatCantBeWritten_UsesBindToOnlyRead(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), UnwritableSource(), Create(fixedCall), useBindToOnlyRead);
	}

	[TestCase("""new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});""", """new Label().Bind(Label.TextProperty, static (WritableViewModel vm) => vm.Name);""")]
	[TestCase("""new Label().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|}, Other);""", """new Label().Bind(static (WritableViewModel vm) => vm.Name, source: Other);""")]
	[TestCase(
		"""new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, static count => $"{count}", static text => 0);""",
		"""new Label().Bind(Label.TextProperty, static (WritableViewModel vm) => vm.Count, convert: static count => $"{count}");""")]
	public async Task CodeFix_PropertyThatTheUserCantChange_UsesBind(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), ControlCannotBindTwoWay(), Create(fixedCall), useBind);
	}

	[Test]
	public async Task CodeFix_ReadOnlyControlPropertyOfTheSameType_UsesBindWithASetter()
	{
		// Arrange
		string Source(string call) => CreateClass(
			$$"""
			public class ViewModel
			{
				public bool IsFocused { get; set; }

				void Create() => new Grid().{{call}};
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(
			Source("""BindTwoWay(VisualElement.IsFocusedProperty, {|#0:static (ViewModel vm) => vm.IsFocused|})"""),
			ControlCannotBindTwoWay(),
			Source("""Bind(VisualElement.IsFocusedProperty, static (ViewModel vm) => vm.IsFocused, setter: static (vm, value) => vm.IsFocused = value)"""),
			useBindWithSetter);
	}

	[TestCase("Entry.TextProperty", "Entry", "")]
	[TestCase("Entry.PlaceholderProperty", "AppEntry", ", mode: BindingMode.TwoWay")]
	public async Task CodeFix_PrivateSetterInItsOwnClass_UsesBindWithASetterThatStaysTwoWay(string property, string control, string mode)
	{
		// Arrange
		string Source(string call) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new {{control}}().{{call}};
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(
			Source($$"""BindTwoWay({{property}}, {|#0:static (ViewModel vm) => vm.Name|})"""),
			UnwritableSource(),
			Source($"Bind({property}, static (ViewModel vm) => vm.Name, setter: static (vm, value) => vm.Name = value{mode})"),
			useBindWithSetter);
	}

	[TestCase("private set")]
	[TestCase("protected set")]
	public async Task CodeFix_SetterInTheSameSolution_CanBeMadeAccessible(string setter)
	{
		// Arrange
		string Source(string accessor, string lambda) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; {{accessor}}; }
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {{lambda}});
			}
			""");

		// Act & Assert
		await CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.VerifyCodeFixAsync(
			Source(setter, "{|#0:static (ViewModel vm) => vm.Name|}"),
			new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0),
			Source("set", "static (ViewModel vm) => vm.Name"));
	}

	[Test]
	public async Task CodeFix_SetterOfTheCallingClass_CanBeMadeAccessibleWhenItComesBeforeTheCall()
	{
		// Arrange
		string Source(string accessor, string lambda) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; {{accessor}}; }

				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {{lambda}});
			}
			""");

		// Act & Assert
		await CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.VerifyCodeFixAsync(
			Source("private set", "{|#0:static (ViewModel vm) => vm.Name|}"),
			new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0),
			Source("set", "static (ViewModel vm) => vm.Name"));
	}

	[TestCase("virtual", "protected")]
	[TestCase("abstract", "protected")]
	public async Task CodeFix_SetterThatAnOverrideRepeats_IsNotOfferedToBeMadeAccessible(string modifier, string accessibility)
	{
		// Arrange
		var code = CreateClass(
			$$"""
			public abstract class ViewModel
			{
				public {{modifier}} string? Name { get; {{accessibility}} set; }
			}

			public class DerivedViewModel : ViewModel
			{
				public override string? Name { get; {{accessibility}} set; }
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.VerifyCodeFixAsync(
			code,
			new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0),
			code);
	}

	[Test]
	public async Task CodeFix_SetterOfAHandWrittenPartialProperty_IsNotOfferedToBeMadeAccessible()
	{
		// Arrange
		var code = CreateClass(
			"""
			public partial class ViewModel
			{
				public partial string? Name { get; private set; }
			}

			public partial class ViewModel
			{
				string? name;
				public partial string? Name { get => name; private set => name = value; }
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.VerifyCodeFixAsync(
			code,
			new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0),
			code);
	}

	[Test]
	public async Task CodeFix_SetterOfAPartialPropertyThatAGeneratorImplements_CanBeMadeAccessible()
	{
		// Arrange
		string Source(string accessor, string lambda) => CreateClass(
			$$"""
			public partial class ViewModel
			{
				public partial string? Name { get; {{accessor}}; }
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {{lambda}});
			}
			""");
		var test = new CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.Test
		{
			TestCode = Source("private set", "{|#0:static (ViewModel vm) => vm.Name|}"),
			FixedCode = Source("set", "static (ViewModel vm) => vm.Name"),
			SourceGenerators = [typeof(PartialNameGenerator)]
		};
		test.TestState.GeneratedSources.Add((typeof(PartialNameGenerator), PartialNameGenerator.FileName, PartialNameGenerator.CreateText("private ")));
		test.FixedState.GeneratedSources.Add((typeof(PartialNameGenerator), PartialNameGenerator.FileName, PartialNameGenerator.CreateText(string.Empty)));
		test.ExpectedDiagnostics.Add(new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	// The test verifier hands the generated file over as a regular document, but an editor's workspace runs the generator itself.
	[Test]
	public async Task CodeFix_SetterOfAGeneratorsPartialPropertyInAWorkspace_IsOffered()
	{
		// Arrange
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		using var workspace = new AdhocWorkspace();
		var project = workspace.AddProject("GeneratedPartialCase", LanguageNames.CSharp)
			.WithParseOptions(new CSharpParseOptions(LanguageVersion.Preview))
			.WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable))
			.WithMetadataReferences(((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
				.Split(Path.PathSeparator)
				.Where(static path => !Path.GetFileName(path).StartsWith("CommunityToolkit.Maui.Markup.", StringComparison.Ordinal) || Path.GetFileName(path) is "CommunityToolkit.Maui.Markup.dll")
				.Select(static path => MetadataReference.CreateFromFile(path)))
			.AddAnalyzerReference(new AnalyzerFileReference(typeof(PartialNameGenerator).Assembly.Location, new LoadedAssemblyLoader()));
		var document = project.AddDocument("Views.cs", CreateClass(
			"""
			public partial class ViewModel
			{
				public partial string? Name { get; private set; }
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Name);
			}
			"""));
		var compilation = (await document.Project.GetCompilationAsync(cancellationToken))!;
		var diagnostics = await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);
		var actions = new List<CodeAction>();

		// Act
		foreach (var diagnostic in diagnostics)
		{
			await new MakeSetterAccessibleCodeFixProvider().RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), cancellationToken));
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(diagnostics.Select(static diagnostic => diagnostic.Id), Is.EqualTo(new[] { "MCTM012" }));
			Assert.That(actions.Select(static action => action.EquivalenceKey), Is.EqualTo(new[] { "MakeSetterAccessible" }));
		});
	}

	sealed class LoadedAssemblyLoader : IAnalyzerAssemblyLoader
	{
		public void AddDependencyLocation(string fullPath)
		{
		}

		public Assembly LoadFromPath(string fullPath) => typeof(PartialNameGenerator).Assembly;
	}

	// Stands for the MVVM Toolkit, whose [ObservableProperty] implements a partial property with the accessibility that its declaration has.
	// Only the test runs this generator, so the rules for one that ships to a compiler don't apply.
#pragma warning disable RS1036, RS1038, RS1041
	[Generator]
	public sealed class PartialNameGenerator : IIncrementalGenerator
	{
		public const string FileName = "ViewModel.g.cs";

		public static SourceText CreateText(string accessibility) => SourceText.From(CreateSource(accessibility), Encoding.UTF8, SourceHashAlgorithm.Sha256);

		public void Initialize(IncrementalGeneratorInitializationContext context)
		{
			var accessibility = context.CompilationProvider.Select(static (compilation, _) =>
				compilation.GetTypeByMetadataName("Sample.ViewModel")?.GetMembers("Name").OfType<IPropertySymbol>().FirstOrDefault()?.SetMethod?.DeclaredAccessibility is Accessibility.Private ? "private " : string.Empty);

			context.RegisterSourceOutput(accessibility, static (output, value) => output.AddSource(FileName, CreateText(value)));
		}

		static string CreateSource(string accessibility)
			=> $"namespace Sample;\n#nullable enable\npublic partial class ViewModel {{ string? name; public partial string? Name {{ get => name; {accessibility}set => name = value; }} }}\n";
	}
#pragma warning restore RS1036, RS1038, RS1041

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task CodeFix_InTurkicCultures_EmitsTheSameCode(string culture)
	{
		// Arrange
		var previousCulture = Thread.CurrentThread.CurrentCulture;
		var previousUICulture = Thread.CurrentThread.CurrentUICulture;
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(culture);

		try
		{
			string Source(string arguments) => CreateClass(
				$$"""
				public class ViewModel
				{
					public string? Title { get; private set; }

					void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
				}
				""");

			const string getter = "static (ViewModel i) => i.Title";

			// Act & Assert
			await VerifyCodeFixAsync(Source($$"""{|#0:{{getter}}|}"""), WriteBack(), Source($"{getter}, setter: static (i, value) => i.Title = value"));
		}
		finally
		{
			Thread.CurrentThread.CurrentCulture = previousCulture;
			Thread.CurrentThread.CurrentUICulture = previousUICulture;
		}
	}

	// Where the separators and comments go, for a setter added before another argument.
	[TestCase(
		"""
		static (ViewModel p) => p.Name, // private
					stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name, // private
					setter: static (p, value) => p.Name = value,
					stringFormat: "{0}");
		""")]
	[TestCase(
		"""
		static (ViewModel p) => p.Name, stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name, setter: static (p, value) => p.Name = value, stringFormat: "{0}");
		""")]
	[TestCase(
		"""
		static (ViewModel p) => p.Name,
					// the format
					// of the name
					stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name,
					setter: static (p, value) => p.Name = value,
					// the format
					// of the name
					stringFormat: "{0}");
		""")]
	public async Task CodeFix_PassSetterBeforeAnotherArgument_KeepsCommentsAndLines(string arguments, string fixedArguments)
	{
		// Arrange
		string Source(string getterAndRest) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(
						Entry.TextProperty,
						{{getterAndRest}}
			}
			""");

		var code = Source(arguments.Replace("static (ViewModel p) => p.Name", "{|#0:static (ViewModel p) => p.Name|}", StringComparison.Ordinal));

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Source(fixedArguments), passSetter);
	}

	[TestCase("\n")]
	[TestCase("\r\n")]
	public async Task CodeFix_PassSetterAfterAGetterOnTheLineOfTheCall_IndentsItLikeTheNextArgument(string lineEnd)
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}}
						source: this);
			}
			""").ReplaceLineEndings(lineEnd);

		var code = Source("{|#0:static (ViewModel p) => p.Name|}, // the query");
		var fixedCode = Source("static (ViewModel p) => p.Name, // the query\n\t\t\tsetter: static (p, value) => p.Name = value,");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, passSetter);
	}

	[TestCase("\n")]
	[TestCase("\r\n")]
	public async Task CodeFix_UseOneWayInAFileWithItsOwnLineEnds_KeepsThem(string lineEnd)
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty,
							{|#0:static (ReadOnlyViewModel vm) => vm.Name|});
			""").ReplaceLineEndings(lineEnd);
		var fixedCode = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty,
							static (ReadOnlyViewModel vm) => vm.Name,
							mode: BindingMode.OneWay);
			""").ReplaceLineEndings(lineEnd);

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_RemovedSetterWithACommentAfterItsComma_PassesNull()
	{
		// Arrange
		string Source(string setter) => Create(
			$$"""
			new Label().Bind(
							Label.TextProperty,
							{{setter}}, // TODO: write back
							stringFormat: "{0}");
			""");

		var code = Source("{|#0:static (string text) => text|},\n\t\t\t\tsetter: static (text, value) => { }").ReplaceLineEndings();
		var fixedCode = Source("static (string text) => text,\n\t\t\t\tsetter: null").ReplaceLineEndings();

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), fixedCode);
	}

	[Test]
	public async Task CodeFix_BlockCommentBeforeTheClosingParenthesis_KeepsASpaceAfterIt()
	{
		// Arrange
		var code = Create("""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|} /* why */);""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Create("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, /* why */ mode: BindingMode.OneWay);"));
	}

	[Test]
	public async Task CodeFix_ObjectGetterOverAPrivateSetter_PassesASetterThatChecksTheType()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string Name { get; private set; } = string.Empty;

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var code = Source("{|#0:static (ViewModel vm) => (object?)vm.Name|}");
		var fixedCode = Source("static (ViewModel vm) => (object?)vm.Name, setter: static (vm, value) => { if (value is string typedValue) vm.Name = typedValue; }");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, passSetter);
	}

	[Test]
	public async Task CodeFix_EnumReadAsANumber_PassesASetterThatCastsItBack()
	{
		// Arrange
		var code = Create("new Picker().Bind({|#0:static (WritableViewModel vm) => (int)vm.Day|});");
		var fixedCode = Create("new Picker().Bind(static (WritableViewModel vm) => (int)vm.Day, setter: static (vm, value) => vm.Day = (DayOfWeek)value);");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[TestCase("vm.Child?.Name", "vm.Child?.Name")]
	[TestCase("vm.Child?.Child.Name", "vm.Child?.Child.Name")]
	[TestCase("vm.Child?.Child?.Name", "vm.Child?.Child?.Name")]
	public async Task CodeFix_HandlersGetterThatSkipsANullOwner_PassesASetterThatSkipsItToo(string getter, string target)
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Child))]";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => {{getter}}|}, {{handlers}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => {{getter}}, {{handlers}}, setter: static (vm, value) => { if (value is not null) {{target}} = value; });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_HandlersGetterThatSkipsANullOwnerWithARelativeSource_PassesASetterAndKeepsTheSource()
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Child))]";
		const string source = "source: Relative.AncestorBindingContext<WritableViewModel>()";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Child?.Name|}, {{handlers}}, {{source}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Child?.Name, {{handlers}}, setter: static (vm, value) => { if (value is not null) vm.Child?.Name = value; }, {{source}});""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_PrivateSetterOfAGetOnlyObject_PassesASetter()
	{
		// Arrange
		static string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public ViewModel Child => this;
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(Source("{|#0:static (ViewModel vm) => vm.Child.Name|}"), WriteBack(), Source("static (ViewModel vm) => vm.Child.Name, setter: static (vm, value) => vm.Child.Name = value"));
	}

	[Test]
	public async Task CodeFix_ProtectedSetterReadThroughTheBaseType_OffersNoSetter()
	{
		// Arrange
		var code = CreateClass(
			"""
			public class BaseViewModel
			{
				public string? Name { get; protected set; }
			}

			public class ViewModel : BaseViewModel
			{
				void Create() => new Entry().Bind(Entry.TextProperty, {|#0:static (BaseViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[Test]
	public async Task CodeFix_PropertyNamedLikeAKeyword_EscapesItInTheSetter()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? @class { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var code = Source("{|#0:static (ViewModel vm) => vm.@class|}");
		var fixedCode = Source("static (ViewModel vm) => vm.@class, setter: static (vm, value) => vm.@class = value");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, passSetter);
	}

	[Test]
	public async Task CodeFix_SetterThatWouldAddAWarning_IsNotOffered()
	{
		// Arrange
		var code = CreateClass(
			"""
			public class ViewModel
			{
				public string? Name { get; [Obsolete("Use Rename")] private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new Slider().Bind(Slider.ValueProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new Slider().Bind({0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new Stepper().Bind({0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new CollectionView().Bind(CollectionView.SelectedItemProperty, {0}, mode: BindingMode.Default);", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new DatePicker().Bind(DatePicker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new TimePicker().Bind(TimePicker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new Picker().Bind(Picker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new SearchHandler().Bind(SearchHandler.QueryProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new CarouselView().Bind(CarouselView.PositionProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new CarouselView().Bind(CarouselView.CurrentItemProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	public async Task CodeFix_UseOneWay_TitleNamesTheMode(string callFormat, string title)
	{
		// Arrange
		const string getter = "static (ReadOnlyViewModel vm) => vm.Name";
		var call = callFormat.Replace("{0}", "{|#0:" + getter + "|}", StringComparison.Ordinal);
		var fixedCall = callFormat.Replace("{0}", getter, StringComparison.Ordinal);
		fixedCall = fixedCall.Contains("mode: BindingMode.Default", StringComparison.Ordinal)
			? fixedCall.Replace("BindingMode.Default", "BindingMode.OneWay", StringComparison.Ordinal)
			: fixedCall.Replace(");", ", mode: BindingMode.OneWay);", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCodeFixTitleAsync(Create(call), WriteBack(), Create(fixedCall), useOneWay, title);
	}

	[Test]
	public async Task CodeFix_RemovedSetterWithACommentInItsBody_PassesNull()
	{
		// Arrange
		var code = Create("""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, setter: static (text, value) => { /* TODO: write back */ });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), Create("new Label().Bind(Label.TextProperty, static (string text) => text, setter: null);"));
	}

	[TestCase("DatePicker", "DatePicker.DateProperty", "Birthday", "DatePicker.Date is a date")]
	[TestCase("DatePicker", "DatePicker.DateProperty", "MaybeBirthday", "DatePicker.Date is a date")]
	[TestCase("TimePicker", "TimePicker.TimeProperty", "Alarm", "TimePicker.Time is a time")]
	public async Task CodeFix_DateOnlyOrTimeOnly_CanOnlyBeRead(string control, string property, string member, string reason)
	{
		// Arrange
		var code = Create($$"""new {{control}}().BindTwoWay({{property}}, {|#0:static (WritableViewModel vm) => vm.{{member}}|});""");
		var fixedCode = Create($$"""new {{control}}().Bind({{property}}, static (WritableViewModel vm) => vm.{{member}}, mode: BindingMode.OneWay);""");

		// Act & Assert
		await VerifyCodeFixAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to '{member}': {reason}. Pass convert and convertBack."), fixedCode, useBindToOnlyRead);
	}

	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Stamp|});")]
	[TestCase("new TimePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Due|});")]
	public async Task CodeFix_ValueThatTheControlCannotShow_OffersNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyNoCodeFixAsync(code, UnwritableSource());
	}

	[TestCase(useBindTwoWay)]
	[TestCase(passSetter)]
	public async Task CodeFix_BindOfADateOnly_DoesNotOfferToWriteBack(string equivalenceKey)
	{
		// Arrange
		var code = Create("new DatePicker().Bind(DatePicker.DateProperty, {|#0:static (WritableViewModel vm) => vm.Birthday|});");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, equivalenceKey, WriteBack());
	}

	[TestCase("new Button().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", DiagnosticSeverity.Warning)]
	[TestCase("new Grid().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", DiagnosticSeverity.Warning)]
	[TestCase("new Button().Bind({|#0:static (string text) => text|}, setter: static (string text, string? value) => { });", DiagnosticSeverity.Warning)]
	[TestCase("new SearchBar().BindTwoWay({|#0:static (string text) => text|});", DiagnosticSeverity.Error)]
	public async Task CodeFix_DefaultPropertyThatStillThrows_OffersNothing(string call, DiagnosticSeverity severity)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyNoCodeFixAsync(code, new DiagnosticResult(TypedBindingWriteBackAnalyzer.NothingToWriteBackDiagnosticId, severity).WithLocation(0));
	}

	const string pageWithABinding =
		"""
		#nullable enable
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Sample;

		public class Views
		{
			void Create() => new Entry().BindTwoWay(Entry.TextProperty, LAMBDA);
		}
		""";

	const string viewModelWithASetter =
		"""
		#nullable enable
		namespace Sample;

		public class ViewModel
		{
			public string? Name { get; SETTER; }
		}
		""";

	[TestCase("private set")]
	[TestCase("protected set")]
	public async Task CodeFix_SetterInAnotherFile_CanBeMadeAccessible(string setter)
	{
		// Arrange
		var test = new CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.Test();
		test.TestState.Sources.Add(pageWithABinding.Replace("LAMBDA", "{|#0:static (ViewModel vm) => vm.Name|}", StringComparison.Ordinal));
		test.TestState.Sources.Add(viewModelWithASetter.Replace("SETTER", setter, StringComparison.Ordinal));
		test.FixedState.Sources.Add(pageWithABinding.Replace("LAMBDA", "static (ViewModel vm) => vm.Name", StringComparison.Ordinal));
		test.FixedState.Sources.Add(viewModelWithASetter.Replace("SETTER", "set", StringComparison.Ordinal));
		test.ExpectedDiagnostics.Add(new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[TestCase("private set")]
	[TestCase("protected set")]
	public async Task CodeFix_SetterInAnotherProject_CanBeMadeAccessible(string setter)
	{
		// Arrange
		var test = new CSharpCodeFixVerifier<TypedBindingWriteBackAnalyzer, MakeSetterAccessibleCodeFixProvider>.Test();
		test.TestState.Sources.Add(pageWithABinding.Replace("LAMBDA", "{|#0:static (ViewModel vm) => vm.Name|}", StringComparison.Ordinal));
		var core = test.TestState.AdditionalProjects["Core"];
		core.Sources.Add(viewModelWithASetter.Replace("SETTER", setter, StringComparison.Ordinal));
		core.AdditionalReferences.AddRange(test.TestState.AdditionalReferences);
		test.TestState.AdditionalProjectReferences.Add("Core");
		test.FixedState.Sources.Add(pageWithABinding.Replace("LAMBDA", "static (ViewModel vm) => vm.Name", StringComparison.Ordinal));
		var fixedCore = test.FixedState.AdditionalProjects["Core"];
		fixedCore.Sources.Add(viewModelWithASetter.Replace("SETTER", "set", StringComparison.Ordinal));
		fixedCore.AdditionalReferences.AddRange(test.TestState.AdditionalReferences);
		test.FixedState.AdditionalProjectReferences.Add("Core");
		test.ExpectedDiagnostics.Add(new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(0));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	static DiagnosticResult ItemItself() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.NothingToWriteBackDiagnosticId, DiagnosticSeverity.Error).WithLocation(0);

	static DiagnosticResult NothingToWriteBack() => ItemItself();

	static DiagnosticResult UnwritableSource() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.UnwritableSourceDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);

	static DiagnosticResult ControlCannotBindTwoWay() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.ControlCannotBindTwoWayDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);

	static DiagnosticResult WriteBack() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.NeverWritesBackDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);
}