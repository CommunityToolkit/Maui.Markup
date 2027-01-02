using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.WriteBackTestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingWriteBackAnalyzerTests
{
	const string twoWayAdvice = "Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay.";
	const string setterAdvice = "Pass a setter, or only read with mode: BindingMode.OneWay.";

	const string library =
		"""
		namespace Library
		{
			public class LibraryViewModel
			{
				public string PublicSet { get; set; } = string.Empty;
				public string ProtectedInternalSet { get; protected internal set; } = string.Empty;
				public string GetOnly { get; } = string.Empty;
				public string PrivateSet { get; private set; } = string.Empty;
				public string InternalSet { get; internal set; } = string.Empty;
				public string Init { get; init; } = string.Empty;
			}
		}
		""";

	const string libraryThatRegistersSearchBar =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Shared;

		public static class SharedSetup
		{
			public static void Use() => DefaultBindableProperties.Register<SearchBar>(SearchBar.TextProperty);
		}
		""";

	const string libraryWithItsOwnControl =
		"""
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Shared;

		public class ChipView : View
		{
			public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(ChipView), null, BindingMode.TwoWay);
		}

		public static class SharedSetup
		{
			public static void Use() => DefaultBindableProperties.Register<ChipView>(ChipView.TextProperty);
		}
		""";

	const string libraryWithoutMarkup =
		"""
		using Microsoft.Maui.Controls;

		namespace Library;

		public class RatingView : View;
		""";

	[Test]
	public void SupportedDiagnostics_WriteBackAnalyzer_AreAnErrorForABindingThatThrowsAndAWarningOtherwise()
	{
		// Arrange
		var analyzer = new TypedBindingWriteBackAnalyzer();

		// Act
		var severities = analyzer.SupportedDiagnostics.Select(static descriptor => (descriptor.Id, descriptor.DefaultSeverity)).Distinct().ToList();

		// Assert
		Assert.That(severities, Is.EquivalentTo([("MCTM008", DiagnosticSeverity.Error), ("MCTM010", DiagnosticSeverity.Warning), ("MCTM012", DiagnosticSeverity.Warning), ("MCTM013", DiagnosticSeverity.Warning)]));
	}

	[TestCase("new Label().Bind(Label.TextProperty, static (string text) => text);")]
	[TestCase("new Label().Bind(static (string text) => text);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);")]
	[TestCase("new Label().Bind(Label.TextProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Label().Bind(static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneTime);")]
	[TestCase("new Entry().Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: GetMode());")]
	[TestCase("new AppControl().Bind(AppControl.TextProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm);")]
	[TestCase("new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm);")]
	public async Task Bind_OnlyReadsTheValue_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, mode: BindingMode.TwoWay);")]
	[TestCase("new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, commandBindingMode: BindingMode.OneWayToSource, parameterGetter: static (ReadOnlyViewModel vm) => vm.Name, parameterBindingMode: BindingMode.TwoWay);")]
	[TestCase("new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, mode: BindingMode.TwoWay);")]
	[TestCase("new Label().BindSwipeGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm.Name, parameterBindingMode: BindingMode.TwoWay);")]
	public async Task BindCommandAndGestures_ModeThatWritesBackWithoutASetter_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	// These end in an element or contain logic, so Markup throws for them at run time, whatever the mode.
	[TestCase("static (ReadOnlyViewModel vm) => vm.Names[0]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Array[0]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Lookup[\"key\"]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Name + \"!\"")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Name.Trim()")]
	[TestCase("static (ReadOnlyViewModel vm) => \"text\"")]
	[TestCase("static (ReadOnlyViewModel vm) => ReadOnlyViewModel.Constant")]
	public async Task Bind_GetterThatThrowsAtRunTime_ReportsNothing(string getter)
	{
		// Arrange
		var code = Create($"new Entry().Bind(Entry.TextProperty, {getter});");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "Entry.Text", "'Name'")]
	[TestCase("new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Entry.Text", "'Name'")]
	[TestCase("new AppEntry().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Entry.Text", "'Name'")]
	[TestCase("(Captured.IsOn ? new Entry() : null)?.Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Entry.Text", "'Name'")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Child.Name|}, mode: BindingMode.Default);", "Entry.Text", "'Name'")]
	[TestCase("new Slider().Bind(Slider.ValueProperty, {|#0:static (WritableViewModel vm) => vm.Count|});", "Slider.Value", "'Count'")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $\"{count}\", convertBack: static text => 0);", "Entry.Text", "'Count'")]
	[TestCase("new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "RadioButtonGroup.SelectedValue", "'Name'")]
	[TestCase("new TabbedPage().Bind(TabbedPage.SelectedItemProperty, {|#0:static (WritableViewModel vm) => vm.Child|});", "TabbedPage.SelectedItem", "'Child'")]
	public async Task Bind_TwoWayByDefaultWithoutASetter_ReportsMCTM010AndNamesBindTwoWay(string call, string property, string reached)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage($"{property} is two-way by default, but this Bind has no setter, so a change in the control never reaches {reached}. {twoWayAdvice}"));
	}

	// BindTwoWay couldn't write these either, so the message doesn't name it.
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});", "Entry.Text", "'Name'")]
	[TestCase("new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.PrivateName|});", "Entry.Text", "'PrivateName'")]
	[TestCase("new DatePicker().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Date!.Value|});", "DatePicker.Date", "'Date.Value'")]
	[TestCase("new Picker().Bind({|#0:static (WritableViewModel vm) => (int)vm.Day|});", "Picker.SelectedIndex", "'Day'")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name + vm.Name|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]);", "Entry.Text", "what the getter reads")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:getName|}, handlers);", "Entry.Text", "what the getter reads")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]);", "Entry.Text", "'Name'")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:(WritableViewModel _) => Other.Name|});", "Entry.Text", "'Name'")]
	public async Task Bind_TwoWayByDefaultWithoutASetterAndBindTwoWayCantWrite_LeavesBindTwoWayOut(string call, string property, string reached)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage($"{property} is two-way by default, but this Bind has no setter, so a change in the control never reaches {reached}. {setterAdvice}"));
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|});")]
	[TestCase("new Entry().Bind({|#0:static (string text) => text|});")]
	public async Task Bind_TwoWayByDefaultOverTheItem_AsksForASourceObject(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches the item. Pass a source object with a property, or only read with mode: BindingMode.OneWay."));
	}

	// BindTwoWay would report that the user can't change Entry.Placeholder.
	[TestCase("new Entry().Bind(Entry.PlaceholderProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.TwoWay);", "'Name'. " + setterAdvice)]
	[TestCase("new AppEntry().Bind(Entry.PlaceholderProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.TwoWay);", "'Name'. " + twoWayAdvice)]
	[TestCase("new AppControl().Bind(AppControl.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.TwoWay);", "'Name'. " + twoWayAdvice)]
	[TestCase("new Label().Bind(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.TwoWay);", "'Name'. " + setterAdvice)]
	[TestCase("new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, mode: BindingMode.TwoWay);", "the item. Pass a source object with a property, or only read with mode: BindingMode.OneWay.")]
	[TestCase("new Grid().Bind(VisualElement.IsFocusedProperty, {|#0:static (ReadOnlyViewModel vm) => vm.IsOn|}, mode: BindingMode.TwoWay);", "'IsOn'. Pass a setter.")]
	public async Task Bind_AsksForTwoWayWithoutASetter_ReportsMCTM010(string call, string end)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("This Bind asks for BindingMode.TwoWay, but has no setter, so a change in the control never reaches " + end));
	}

	[TestCase("new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Name|}, mode: BindingMode.OneWayToSource);", "Pass a setter.")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, mode: BindingMode.OneWayToSource);", "Pass a source object with a property, and a setter.")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $\"{count}\", mode: BindingMode.OneWayToSource);", "Pass a setter and a convertBack.")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Day|}, mode: BindingMode.OneWayToSource);", "Pass a setter, convert and convertBack.")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Birthday|}, mode: BindingMode.OneWayToSource);", "Pass a setter, convert and convertBack.")]
	[TestCase("new DatePicker().Bind(DatePicker.DateProperty, {|#0:static (WritableViewModel vm) => vm.Birthday|}, mode: BindingMode.OneWayToSource);", "Pass a setter, convert and convertBack.")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => (decimal)count, convertBack: static (decimal value) => (int)value, mode: BindingMode.OneWayToSource);", "Pass a setter, and give convert and convertBack the type string.")]
	public async Task Bind_OneWayToSourceWithoutASetter_ReportsThatItDoesNothing(string call, string advice)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("This Bind asks for BindingMode.OneWayToSource, but has no setter, so it does nothing. " + advice));
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, static (vm, count) => vm.Count = count, convert: static count => $\"{count}\");")]
	[TestCase("new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Count|}, static (vm, count) => vm.Count = count, convert: static count => $\"{count}\");")]
	[TestCase("new Label().Bind(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, static (vm, count) => vm.Count = count, BindingMode.TwoWay, convert: static count => $\"{count}\");")]
	public async Task Bind_SetterAndConvertWithoutConvertBack_ReportsThatTheSetterNeverRuns(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("This Bind has a convert but no convertBack, so its setter never runs. Pass a convertBack, or only read with mode: BindingMode.OneWay."));
	}

	[TestCase("new Label().Bind(Label.TextProperty, static (WritableViewModel vm) => vm.Count, static (vm, count) => vm.Count = count, convert: static count => $\"{count}\");")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, static (vm, count) => vm.Count = count, convert: maybeConvert);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, static (vm, text) => { });")]
	[TestCase("new Entry().Bind(Entry.TextProperty, (ReadOnlyViewModel _) => Captured.Name, static (vm, text) => { });")]
	public async Task Bind_SetterThatCanRun_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("DefaultBindableProperties.Register<AppEntry>(AppEntry.PlaceholderProperty);")]
	[TestCase("DefaultBindableProperties.Register(AppEntry.PlaceholderProperty);")]
	[TestCase("static BindableProperty GetProperty() => AppEntry.PlaceholderProperty; DefaultBindableProperties.Register(GetProperty());")]
	public async Task Bind_AppRegistersAnotherDefaultProperty_ReportsNothing(string registration)
	{
		// Arrange
		var code = Create($$"""
			{{registration}}
			new AppEntry().Bind(static (ReadOnlyViewModel vm) => vm.Name);
			new AppEntry().BindTwoWay(static (WritableViewModel vm) => vm.Name);
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("static (string text) => text", "returns the item itself", "Use Bind to only read it.")]
	[TestCase("(WritableViewModel _) => Other.Name", "reads an object from outside the lambda", "Pass that object as source, or use Bind to only read it.")]
	[TestCase("(WritableViewModel _) => Other", "reads an object from outside the lambda", "Pass that object as source, or use Bind to only read it.")]
	[TestCase("static (WritableViewModel _) => ReadOnlyViewModel.Shared", "reads an object from outside the lambda", "Pass that object as source, or use Bind to only read it.")]
	[TestCase("static (WritableViewModel vm) => (long)vm.Count", "converts 'Count' to long", "Name the property without the conversion, such as vm => vm.Count.")]
	[TestCase("static (WritableViewModel vm) => (string)vm.Name", "converts 'Name' to string", "Name the property without the conversion, such as vm => vm.Name.")]
	[TestCase("static (WritableViewModel vm) => (object)vm.Count", "converts 'Count' to object", "Name the property without the conversion, such as vm => vm.Count.")]
	[TestCase("static (WritableViewModel vm) => (int)vm.Day", "converts 'Day' to int", "Name the property without the conversion, and give convert and convertBack its own type, DayOfWeek.")]
	[TestCase("static (WritableViewModel vm) => vm.Name + \"!\"", "calculates a value", "Name the property, and calculate in convert and convertBack.")]
	[TestCase("static (WritableViewModel vm) => vm.Name.Trim()", "calculates a value", "Name the property, and calculate in convert and convertBack.")]
	[TestCase("static (WritableViewModel vm) => \"text\"", "calculates a value", "Name the property, and calculate in convert and convertBack.")]
	[TestCase("static (WritableViewModel vm) => ReadOnlyViewModel.Constant", "calculates a value", "Name the property, and calculate in convert and convertBack.")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Array.Length", "calculates a value", "Name the property, and calculate in convert and convertBack.")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Names[0]", "reads through an indexer", "Give the view model a property for it, or pass that object as source.")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Array[0].Length", "reads through an indexer", "Give the view model a property for it, or pass that object as source.")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Lookup[\"key\"]", "reads through an indexer", "Give the view model a property for it, or pass that object as source.")]
	public async Task BindTwoWay_LambdaNamesNoProperty_ReportsMCTM008(string lambda, string reason, string advice)
	{
		// Arrange
		var code = Create($$"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:{{lambda}}|});""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBack().WithMessage($"BindTwoWay needs a lambda that names one property or field, such as vm => vm.Name, but this one {reason}, so the call throws at run time. {advice}"));
	}

	// C# adds this conversion itself, because convert takes a double.
	[Test]
	public async Task BindTwoWay_ConverterOfAnotherType_ReportsTheConversion()
	{
		// Arrange
		var code = Create("""new Slider().BindTwoWay(Slider.ValueProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (double count) => count, convertBack: static value => value);""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBack().WithMessage("BindTwoWay needs a lambda that names one property or field, such as vm => vm.Name, but this one converts 'Count' to double, so the call throws at run time. Name the property without the conversion, and give convert and convertBack its own type, int."));
	}

	[TestCase("new SearchBar().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "SearchBar's default property is SearchCommand, which BindTwoWay can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property, such as SearchBar.TextProperty.")]
	[TestCase("new SearchHandler().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "SearchHandler's default property is Command, which BindTwoWay can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property, such as SearchHandler.QueryProperty.")]
	[TestCase("new RefreshView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "RefreshView's default property is Command, which BindTwoWay can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property, such as RefreshView.IsRefreshingProperty.")]
	[TestCase("new Button().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "Button's default property is Command, which BindTwoWay can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property to bind.")]
	[TestCase("new Grid().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "Grid has no default property, so this BindTwoWay call throws at run time unless the app registers one. Name the property to bind.")]
	public async Task BindTwoWay_DefaultPropertyThatCantBeBound_InALibrary_WarnsWithMCTM008(string call, string message)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBackInALibrary().WithMessage(message));
	}

	[TestCase("new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.InternalName);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.ProtectedInternalName);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Field);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Child.Name);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Child!.Name);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => ((WritableViewModel)vm.Child).Name);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => (vm.Name));")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Fixed.Name);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Point.Label);")]
	[TestCase("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Pair.Name);")]
	[TestCase("new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, source: Other);")]
	[TestCase("new Slider().BindTwoWay(Slider.ValueProperty, static (WritableViewModel vm) => vm.Count, convert: static count => (double)count, convertBack: static value => (int)value);")]
	[TestCase("new Picker().BindTwoWay(static (WritableViewModel vm) => vm.Count);")]
	[TestCase("new ListView().BindTwoWay(ListView.SelectedItemProperty, static (WritableViewModel vm) => vm.Child);")]
	[TestCase("new TabbedPage().BindTwoWay(TabbedPage.SelectedItemProperty, static (WritableViewModel vm) => vm.Child);")]
	[TestCase("new Entry().BindTwoWay(Entry.CursorPositionProperty, static (WritableViewModel vm) => vm.Count);")]
	[TestCase("new Window().BindTwoWay(Window.WidthProperty, static (WritableViewModel vm) => vm.Point.Label);")]
	[TestCase("new AppControl().BindTwoWay(AppControl.TextProperty, static (WritableViewModel vm) => vm.Name);")]
	// Only MAUI's own types are certain not to change a property themselves.
	[TestCase("new AppEntry().BindTwoWay(Entry.PlaceholderProperty, static (WritableViewModel vm) => vm.Name);")]
	public async Task BindTwoWay_CanReadAndWrite_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("vm.Name", "Name", "it has no setter")]
	[TestCase("vm.Initialized", "Initialized", "its setter is init-only")]
	[TestCase("vm.ReadOnlyField", "ReadOnlyField", "the field is readonly")]
	[TestCase("vm.PrivateName", "PrivateName", "its setter is private")]
	[TestCase("vm.Frozen.Label", "Frozen", "it has no setter")]
	[TestCase("vm.Date!.Value", "Date.Value", "it has no setter")]
	public async Task BindTwoWay_SourceThatCantBeWritten_ReportsMCTM012(string member, string name, string reason)
	{
		// Arrange
		var code = Create($$"""new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => {{member}}|});""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to '{name}': {reason}. Give it a setter that this code can use, or use Bind to only read it."));
	}

	[TestCase("protected set", "its setter is protected")]
	[TestCase("private protected set", "its setter is private protected")]
	public async Task BindTwoWay_SetterLessAccessibleThanTheGetter_ReportsMCTM012(string setter, string reason)
	{
		// Arrange
		var code = CreateClass(
			$$"""
			public class ViewModel
			{
				public string Name { get; {{setter}}; } = string.Empty;
			}

			public class Views
			{
				void Create() => new Entry().BindTwoWay({|#0:static (ViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to 'Name': {reason}. Give it a setter that this code can use, or use Bind to only read it."));
	}

	[Test]
	public async Task BindTwoWay_OverrideWithOnlyAGetterOfAPropertyWithASetter_ReportsNothing()
	{
		// Arrange
		var code = CreateClass(
			"""
			public class BaseViewModel
			{
				public virtual string Name { get; set; } = string.Empty;
			}

			public class ViewModel : BaseViewModel
			{
				public override string Name => base.Name;

				void Create() => new Entry().BindTwoWay(static (ViewModel vm) => vm.Name);
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "Label.Text")]
	[TestCase("new Entry().BindTwoWay(Entry.IsEnabledProperty, {|#0:static (ReadOnlyViewModel vm) => vm.IsOn|});", "Entry.IsEnabled")]
	// An object initializer gives only the first value, and another control's setter changes only that control.
	[TestCase("new Label { Text = \"first\" }.BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "Label.Text")]
	[TestCase("var other = new Label().Text(\"a\"); new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "Label.Text")]
	public async Task BindTwoWay_PropertyThatTheUserCantChange_ReportsMCTM013(string call, string property)
	{
		// Arrange
		var member = call.Contains("vm.IsOn", StringComparison.Ordinal) ? "IsOn" : call.Contains("vm.Command", StringComparison.Ordinal) ? "Command" : "Name";
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, ControlCannotBindTwoWay().WithMessage($"The user can't change {property}, so BindTwoWay has nothing to write back to '{member}'. Use Bind. If your own code changes {property}, use Bind with a setter and mode: BindingMode.TwoWay."));
	}

	[TestCase("var label = new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name); label.Text = \"a\";")]
	[TestCase("var label = new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name); label.SetValue(Label.TextProperty, \"a\");")]
	[TestCase("new Label().Text(\"a\").BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name).Text(\"a\");")]
	[TestCase("var label = new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name); label.Text(\"a\");")]
	[TestCase("var view = new Grid().BindTwoWay(VisualElement.HeightRequestProperty, static (WritableViewModel vm) => vm.Price); view.Height(4);")]
	public async Task BindTwoWay_PropertyThatTheClassSets_ReportsNothing(string statements)
	{
		// Arrange
		var code = Create(statements);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[Test]
	public async Task Bind_UnreachableConvertBackOnAReadOnlyControlProperty_DoesNotAdviseOneWay()
	{
		// Arrange
		var code = Create("new BoxView().Bind(VisualElement.WidthProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, setter: static (vm, width) => vm.Count = width, convertBack: static (int width) => width);");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("This Bind has a setter, but convertBack takes int, while VisualElement.Width gives back double, so a change in the control never reaches 'Count'. Give convert and convertBack the type double."));
	}

	[TestCase("void Show<T>() => new Entry().BindTwoWay(Entry.TextProperty, static (GenericViewModel<T> vm) => vm.Value);")]
	[TestCase("void Show<TDest>(Func<string?, TDest> convert, Func<TDest?, string> convertBack) => new Entry().BindTwoWay(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, convert: convert, convertBack: convertBack);")]
	[TestCase("void Show() => new Shell().BindTwoWay(Shell.CurrentItemProperty, static (WritableViewModel vm) => vm.Name, convert: static name => new FlyoutItem { Title = name }, convertBack: static (FlyoutItem? item) => item?.Title ?? string.Empty);")]
	public async Task BindTwoWay_TypesThatMayMatchAtRunTime_ReportsNothing(string method)
	{
		// Arrange
		var code = CreateClass(
			$$"""
			public class GenericViewModel<T>
			{
				public T Value { get; set; } = default!;
			}

			public class Views
			{
				{{method}}
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("void Change() => title.Text = \"a\";")]
	[TestCase("void Change() => title.SetValue(Label.TextProperty, \"a\");")]
	[TestCase("void Change() => title.Text(\"a\");")]
	public async Task BindTwoWay_PropertyThatAnotherPartOfTheClassSets_ReportsNothing(string change)
	{
		// Arrange
		var code = CreateClass(
			$$"""
			public partial class Views
			{
				Label title = new();

				void Create() => title.BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name);
			}

			public partial class Views
			{
				{{change}}
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new Grid().BindTwoWay(VisualElement.IsFocusedProperty, {|#0:static (ReadOnlyViewModel vm) => vm.IsOn|});", "VisualElement.IsFocused", "IsOn")]
	// Read-only comes before the source that can't be written.
	[TestCase("new AppEntry().BindTwoWay(VisualElement.WidthProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});", "VisualElement.Width", "Name")]
	public async Task BindTwoWay_ReadOnlyControlProperty_ReportsMCTM013(string call, string property, string member)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, ControlCannotBindTwoWay().WithMessage($"{property} is read-only, so BindTwoWay never shows '{member}' and overwrites it with the control's value. Use Bind with a setter, which only writes to '{member}'."));
	}

	[Test]
	public async Task BindTwoWay_SeveralProblems_ReportsTheFirstOfMCTM008MCTM013AndMCTM012()
	{
		// Arrange
		var code = Create(
			"""
			new Label().BindTwoWay(Label.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name + "!"|});
					new Label().BindTwoWay(Label.TextProperty, {|#1:static (ReadOnlyViewModel vm) => vm.Name|});
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(
			code,
			new DiagnosticResult("MCTM008", DiagnosticSeverity.Error).WithLocation(0),
			new DiagnosticResult("MCTM013", DiagnosticSeverity.Warning).WithLocation(1));
	}

	[Test]
	public async Task BindTwoWay_LambdaInAVariable_ReportsNothing()
	{
		// Arrange
		var code = Create("System.Linq.Expressions.Expression<Func<ReadOnlyViewModel, string>> name = static vm => vm.Name; new Label().BindTwoWay(Label.TextProperty, name);");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	// Markup may still write the internal setter, which the build can't see.
	[TestCase("GetOnly", "may not write to 'GetOnly': the build sees no setter that this code can use")]
	[TestCase("PrivateSet", "may not write to 'PrivateSet': the build sees no setter that this code can use")]
	[TestCase("InternalSet", "may not write to 'InternalSet': the build sees no setter that this code can use")]
	[TestCase("Init", "can't write to 'Init': its setter is init-only")]
	public async Task BindTwoWay_PropertyOfAReferencedProjectWithoutAUsableSetter_ReportsTheSameInTheBuildAndTheEditor(string property, string problem)
	{
		// Arrange
		var code = Create($"new Entry().BindTwoWay({{|#0:static (Library.LibraryViewModel vm) => vm.{property}|}});");
		var expected = UnwritableSource().WithMessage($"BindTwoWay {problem}. Give it a setter that this code can use, or use Bind to only read it.");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library, expected: expected);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library, expected);
	}

	[TestCase("Relative.AncestorBindingContext<Library.LibraryViewModel>()")]
	[TestCase("new Library.LibraryViewModel()")]
	public async Task BindTwoWay_InternalSetterOfAReferencedProjectThroughASource_ReportsTheSameInTheBuildAndTheEditor(string source)
	{
		// Arrange
		var code = Create($"new Entry().BindTwoWay({{|#0:static (Library.LibraryViewModel vm) => vm.InternalSet|}}, source: {source});");
		var expected = UnwritableSource().WithMessage("BindTwoWay may not write to 'InternalSet': the build sees no setter that this code can use. Give it a setter that this code can use, or use Bind to only read it.");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library, expected: expected);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library, expected);
	}

	[TestCase("PublicSet")]
	[TestCase("ProtectedInternalSet")]
	public async Task BindTwoWay_PropertyOfAReferencedProjectThatMarkupCanWrite_ReportsNothing(string property)
	{
		// Arrange
		var code = Create($"new Entry().BindTwoWay(static (Library.LibraryViewModel vm) => vm.{property});");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library);
	}

	// A newer .NET MAUI may have two-way properties that the list doesn't know.
	[TestCase(11, 1)]
	[TestCase(12, 0)]
	public async Task BindTwoWay_MauiNewerThanTheList_DoesNotSayThatTheUserCantChangeAProperty(int mauiMajorVersion, int expectedReports)
	{
		// Arrange
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Select(path => Path.GetFileName(path) is "Microsoft.Maui.Controls.dll"
				? MetadataReference.CreateFromImage(WithMajorVersion(File.ReadAllBytes(path), mauiMajorVersion))
				: MetadataReference.CreateFromFile(path));
		var compilation = CSharpCompilation.Create(
			"NewerMaui",
			[CSharpSyntaxTree.ParseText("using CommunityToolkit.Maui.Markup; using Microsoft.Maui.Controls; class Model { public string Name { get; set; } = \"\"; } class Views { void Create() => new Label().BindTwoWay(Label.TextProperty, static (Model vm) => vm.Name); }", cancellationToken: cancellationToken)],
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		// Act
		var diagnostics = await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(compilation.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(diagnostics, Has.Length.EqualTo(expectedReports));
		});
	}

	// The advice and the fix come from one check, so no message advises a BindTwoWay that no fix can write.
	[TestCase("Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, stringFormat: \"{0}\")")]
	[TestCase("Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name) => name!, convertBack: static text => text!, targetNullValue: \"none\")")]
	[TestCase("Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name) => name!, convertBack: static text => text!, fallbackValue: \"none\")")]
	[TestCase("Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, convert: static (string? name, int parameter) => name!, convertBack: static (string? text, int parameter) => text!, converterParameter: 1)")]
	[TestCase("Bind<Entry, WritableViewModel, string, string>(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, converter: new CommunityToolkit.Maui.Markup.FuncConverter<string, string>(static text => text!))")]
	public async Task Bind_WithAnOptionThatBindTwoWayLacks_DoesNotAdviseBindTwoWay(string call)
	{
		// Arrange
		var code = Create($"new Entry().{call};");

		// Act & Assert
		await VerifyAnalyzerAsync(code, new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning)
			.WithLocation(0)
			.WithMessage("Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Name'. " + setterAdvice));
	}

	[Test]
	public async Task BindTwoWay_HundredBindingsThatWriteBack_ReportsNothing()
	{
		// Arrange
		var code = Create(string.Join(Environment.NewLine, Enumerable.Repeat("new Entry().BindTwoWay(static (WritableViewModel vm) => vm.Child.Name);", 100)));

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public async Task Bind_ReportsInEveryCulture_WithTheSameMessages(string culture)
	{
		// Arrange
		var previousCulture = Thread.CurrentThread.CurrentCulture;
		var previousUICulture = Thread.CurrentThread.CurrentUICulture;
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(culture);

		try
		{
			var code = Create(
				"""
				new Entry().Bind({|#0:static (WritableViewModel vm) => vm.InternalName|});
						new Entry().BindTwoWay({|#1:static (WritableViewModel vm) => (object)vm.Count|});
						new Entry().BindTwoWay({|#2:static (ReadOnlyViewModel vm) => vm.Initialized|});
						new Label().BindTwoWay({|#3:static (WritableViewModel vm) => vm.InternalName|});
				""");

			// Act & Assert
			await VerifyAnalyzerAsync(
				code,
				new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(0).WithMessage($"Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches 'InternalName'. {twoWayAdvice}"),
				new DiagnosticResult("MCTM008", DiagnosticSeverity.Error).WithLocation(1).WithMessage("BindTwoWay needs a lambda that names one property or field, such as vm => vm.Name, but this one converts 'Count' to object, so the call throws at run time. Name the property without the conversion, such as vm => vm.Count."),
				new DiagnosticResult("MCTM012", DiagnosticSeverity.Warning).WithLocation(2).WithMessage("BindTwoWay can't write to 'Initialized': its setter is init-only. Give it a setter that this code can use, or use Bind to only read it."),
				new DiagnosticResult("MCTM013", DiagnosticSeverity.Warning).WithLocation(3).WithMessage("Label's default property is Text, which the user can't change, so BindTwoWay has nothing to write back to 'InternalName'. Name the property to bind, or use Bind."));
		}
		finally
		{
			Thread.CurrentThread.CurrentCulture = previousCulture;
			Thread.CurrentThread.CurrentUICulture = previousUICulture;
		}
	}

	[TestCase("new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { });", "Bind getter", "setter")]
	[TestCase("new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: {|#0:static (string text) => text|}, parameterSetter: static (string text, string? value) => { });", "BindCommand parameterGetter", "parameterSetter")]
	public async Task Bind_SetterForTheItemItself_ReportsMCTM008(string call, string getter, string setter)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBack().WithMessage($"The {getter} returns the item itself, which nothing can write back, so this call throws at run time. Remove the {setter}."));
	}

	[TestCase("new ListView().Bind(ListView.SelectedItemProperty, {|#0:static (WritableViewModel vm) => vm.Child|});", "ListView.SelectedItem")]
	[TestCase("new Grid().Bind(VisualElement.WidthProperty, {|#0:static (WritableViewModel vm) => vm.Price|});", "VisualElement.Width")]
	public async Task Bind_OneWayToSourceByDefaultWithoutASetter_SaysThatTheModeIsTheDefault(string call, string property)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage($"{property} only writes to the source by default, but this Bind has no setter, so it does nothing. Pass a setter."));
	}

	[Test]
	public async Task Bind_ConvertWithoutConvertBackOrSetter_AsksForBoth()
	{
		// Arrange
		var code = Create("""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $"{count}");""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Count'. Pass a setter and a convertBack, or only read with mode: BindingMode.OneWay."));
	}

	[TestCase("static (WritableViewModel vm) => vm.Name + \"!\"", "calculates a value", "Name the property, pass the control's property, and calculate in convert and convertBack.")]
	[TestCase("static (WritableViewModel vm) => (int)vm.Day", "converts 'Day' to int", "Name the property without the conversion, pass the control's property, and give convert and convertBack its own type, DayOfWeek.")]
	public async Task BindTwoWay_DefaultPropertyWithALambdaThatNamesNoProperty_AsksForTheControlsProperty(string lambda, string reason, string advice)
	{
		// Arrange
		var code = Create($$"""new Entry().BindTwoWay({|#0:{{lambda}}|});""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBack().WithMessage($"BindTwoWay needs a lambda that names one property or field, such as vm => vm.Name, but this one {reason}, so the call throws at run time. {advice}"));
	}

	[TestCase("new Label().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "Label", "Text", "Name", "Name the property to bind, or use Bind.")]
	[TestCase("new SearchBar().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Command|});", "SearchBar", "SearchCommand", "Command", "Name the property to bind, or use Bind.")]
	[TestCase("new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "CollectionView", "ItemsSource", "Name", "Name the property to bind, such as CollectionView.SelectedItemProperty.")]
	[TestCase("new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Cities|});", "CollectionView", "ItemsSource", "Cities", "Use Bind.")]
	[TestCase("new CollectionView().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Towns|});", "CollectionView", "ItemsSource", "Towns", "Use Bind.")]
	public async Task BindTwoWay_DefaultPropertyThatTheUserCantChange_ReportsMCTM013(string call, string control, string property, string member, string advice)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, ControlCannotBindTwoWay().WithMessage($"{control}'s default property is {property}, which the user can't change, so BindTwoWay has nothing to write back to '{member}'. {advice}"));
	}

	[TestCase("new Label().Assign(out Label title).BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name); title.Text(\"changed\");")]
	[TestCase("Label title; new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name).Assign(out title); title.Text = \"changed\";")]
	[TestCase("var title = new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name); title.Set(Label.TextProperty, \"changed\");")]
	[TestCase("new Label().BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name).Set(Label.TextProperty, \"changed\");")]
	public async Task BindTwoWay_PropertyThatTheClassSetsThroughAssignOrSet_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[Test]
	public async Task BindTwoWay_SetOfAnotherProperty_ReportsMCTM013()
	{
		// Arrange
		var code = Create("""var title = new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}); title.Set(Label.TextColorProperty, null);""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, ControlCannotBindTwoWay());
	}

	[TestCase("new Picker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Day|});", "'Day': Picker.SelectedIndex", "Pass the control's property, convert and convertBack.")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Day|});", "'Day': Picker.SelectedIndex", "Pass convert and convertBack.")]
	[TestCase("new Picker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Holiday|});", "'Holiday': Picker.SelectedIndex", "Pass the control's property, convert and convertBack.")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Holiday|});", "'Holiday': Picker.SelectedIndex", "Pass convert and convertBack.")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Selection|});", "'Selection': Picker.SelectedIndex", "Pass convert and convertBack, or name another property, such as Picker.SelectedItemProperty.")]
	[TestCase("new CarouselView().BindTwoWay(CarouselView.PositionProperty, {|#0:static (WritableViewModel vm) => vm.Selection|});", "'Selection': CarouselView.Position", "Pass convert and convertBack.")]
	[TestCase("new Stepper().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Day|});", "'Day': Stepper.Value", "Pass the control's property, convert and convertBack.")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Name|});", "'Name': Picker.SelectedIndex", "Pass convert and convertBack, or name another property, such as Picker.SelectedItemProperty.")]
	[TestCase("new Picker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Child|});", "'Child': Picker.SelectedIndex", "Name another property, such as Picker.SelectedItemProperty, or pass the control's property with convert and convertBack.")]
	[TestCase("new Slider().BindTwoWay(Slider.ValueProperty, {|#0:static (WritableViewModel vm) => vm.Day|});", "'Day': Slider.Value", "Pass convert and convertBack.")]
	[TestCase("new Slider().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Child|});", "'Child': Slider.Value", "Pass the control's property, convert and convertBack.")]
	public async Task BindTwoWay_SourceThatANumberCannotBecome_ReportsMCTM012(string call, string sourceAndProperty, string advice)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to {sourceAndProperty} is a number. {advice}"));
	}

	[TestCase("new Picker().BindTwoWay(static (WritableViewModel vm) => vm.Count);")]
	[TestCase("new Slider().BindTwoWay(static (WritableViewModel vm) => vm.Price);")]
	[TestCase("new Picker().BindTwoWay(static (WritableViewModel vm) => vm.MaybeCount);")]
	[TestCase("new Slider().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedItemProperty, static (WritableViewModel vm) => vm.Day);")]
	[TestCase("new Picker().BindTwoWay(Picker.SelectedIndexProperty, static (WritableViewModel vm) => vm.Day, static day => (int)day, static index => (DayOfWeek)index);")]
	public async Task BindTwoWay_SourceThatANumberCanBecome_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[Test]
	public async Task Bind_EnumOnANumberWithoutASetter_DoesNotAdviseBindTwoWay()
	{
		// Arrange
		var code = Create("new Picker().Bind({|#0:static (WritableViewModel vm) => vm.Day|});");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Picker.SelectedIndex is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Day'. Pass a setter, convert and convertBack, or only read with mode: BindingMode.OneWay."));
	}

	[Test]
	public async Task Bind_ObjectOnASliderWithoutASetter_DoesNotNameAPropertyOfPicker()
	{
		// Arrange
		var code = Create("new Slider().Bind({|#0:static (WritableViewModel vm) => vm.Child|});");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Slider.Value is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Child'. Pass a setter, convert and convertBack, or only read with mode: BindingMode.OneWay."));
	}

	[TestCase("new Picker().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Name")]
	[TestCase("new Picker().Bind(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Selection|});", "Selection")]
	public async Task Bind_StringOrObjectOnAPickersIndexWithoutASetter_NamesSelectedItemProperty(string call, string member)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage($"Picker.SelectedIndex is two-way by default, but this Bind has no setter, so a change in the control never reaches '{member}'. Pass a setter, convert and convertBack, name another property, such as Picker.SelectedItemProperty, or only read with mode: BindingMode.OneWay."));
	}

	[Test]
	public async Task Bind_EnumOnANumberWithAValueConverter_AsksOnlyForASetter()
	{
		// Arrange
		var code = Create("new Picker().Bind<Picker, WritableViewModel, DayOfWeek, int>(Picker.SelectedIndexProperty, {|#0:static (WritableViewModel vm) => vm.Day|}, converter: new CommunityToolkit.Maui.Markup.FuncConverter<DayOfWeek, int>(static day => (int)day));");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Picker.SelectedIndex is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Day'. Pass a setter, or only read with mode: BindingMode.OneWay."));
	}

	[TestCase("Cost", "Money", "(string)vm.Cost")]
	[TestCase("Sku", "Code", "(string)vm.Sku")]
	public async Task BindTwoWay_ConversionThatTheAppDefines_AsksForConverters(string member, string type, string body)
	{
		// Arrange
		var code = Create($"new Entry().BindTwoWay(Entry.TextProperty, {{|#0:static (WritableViewModel vm) => {body}|}});");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBack().WithMessage($"BindTwoWay needs a lambda that names one property or field, such as vm => vm.Name, but this one converts '{member}' to string, so the call throws at run time. Name the property without the conversion, and give convert and convertBack its own type, {type}."));
	}

	[Test]
	public async Task BindTwoWay_PropertyThatAPartInAnotherFileSetsWithSet_ReportsNothing()
	{
		// Arrange
		var code = CreateClass(
			"""
			public partial class Views
			{
				Label title = new();

				void Create() => title.BindTwoWay(Label.TextProperty, static (WritableViewModel vm) => vm.Name);
			}
			""");
		const string otherPart =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			namespace Sample;

			public partial class Views
			{
				void Change() => title.Set(Label.TextProperty, "a");
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(code, otherPart);
	}

	[Test]
	public async Task BindTwoWay_SetThatIsNotMarkups_ReportsMCTM013()
	{
		// Arrange
		var code = CreateClass(
			"""
			class Views
			{
				void Create()
				{
					var title = new Label().BindTwoWay(Label.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|});
					title.Set(Label.TextProperty, 1);
				}
			}

			static class AppExtensions
			{
				public static Label Set(this Label label, BindableProperty property, int count) => label;
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, ControlCannotBindTwoWay());
	}

	[TestCase("public string? Name { get; private set; }", "private")]
	[TestCase("public string? Name { get; protected set; }", "protected")]
	public async Task BindTwoWay_RestrictedSetterThatTheCallingClassCanUse_AdvisesBindWithASetter(string member, string accessibility)
	{
		// Arrange
		var code = CreateClass(
			$$"""
			public class ViewModel
			{
				{{member}}

				void Create() => new Entry().BindTwoWay(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|}, source: this);
			}
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to 'Name': its setter is {accessibility}. Use Bind with a setter, or make the setter public or internal."));
	}

	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Birthday|});", "'Birthday': DatePicker.Date is a date", "Pass the control's property, convert and convertBack.")]
	[TestCase("new DatePicker().BindTwoWay(DatePicker.DateProperty, {|#0:static (WritableViewModel vm) => vm.MaybeBirthday|});", "'MaybeBirthday': DatePicker.Date is a date", "Pass convert and convertBack.")]
	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Stamp|});", "'Stamp': DatePicker.Date is a date", "Pass the control's property, convert and convertBack.")]
	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.MaybeStamp|});", "'MaybeStamp': DatePicker.Date is a date", "Pass the control's property, convert and convertBack.")]
	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Duration|});", "'Duration': DatePicker.Date is a date", "Pass the control's property, convert and convertBack.")]
	[TestCase("new DatePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Count|});", "'Count': DatePicker.Date is a date", "Pass the control's property, convert and convertBack.")]
	[TestCase("new TimePicker().BindTwoWay(TimePicker.TimeProperty, {|#0:static (WritableViewModel vm) => vm.Alarm|});", "'Alarm': TimePicker.Time is a time", "Pass convert and convertBack.")]
	[TestCase("new TimePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Due|});", "'Due': TimePicker.Time is a time", "Pass the control's property, convert and convertBack.")]
	[TestCase("new TimePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.MaybeDue|});", "'MaybeDue': TimePicker.Time is a time", "Pass the control's property, convert and convertBack.")]
	[TestCase("new TimePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Stamp|});", "'Stamp': TimePicker.Time is a time", "Pass the control's property, convert and convertBack.")]
	[TestCase("new TimePicker().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});", "'Name': TimePicker.Time is a time", "Pass the control's property, convert and convertBack.")]
	public async Task BindTwoWay_SourceThatADateOrTimeCannotBecome_ReportsMCTM012(string call, string sourceAndKind, string advice)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, UnwritableSource().WithMessage($"BindTwoWay can't write to {sourceAndKind}. {advice}"));
	}

	[TestCase("new DatePicker().BindTwoWay(static (WritableViewModel vm) => vm.Due);")]
	[TestCase("new DatePicker().BindTwoWay(static (WritableViewModel vm) => vm.MaybeDue);")]
	[TestCase("new DatePicker().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new DatePicker().BindTwoWay(static (WritableViewModel vm) => vm.Selection);")]
	[TestCase("new TimePicker().BindTwoWay(static (WritableViewModel vm) => vm.Duration);")]
	[TestCase("new TimePicker().BindTwoWay(static (WritableViewModel vm) => vm.MaybeDuration);")]
	[TestCase("new DatePicker().BindTwoWay(DatePicker.DateProperty, static (WritableViewModel vm) => vm.Birthday, convert: static day => day.ToDateTime(default), convertBack: static date => DateOnly.FromDateTime(date));")]
	public async Task BindTwoWay_SourceThatADateOrTimeCanBecome_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new DatePicker().Bind(DatePicker.DateProperty, {|#0:static (WritableViewModel vm) => vm.Birthday|});", "DatePicker.Date", "Birthday")]
	[TestCase("new TimePicker().Bind({|#0:static (WritableViewModel vm) => vm.Alarm|});", "TimePicker.Time", "Alarm")]
	public async Task Bind_DateOrTimeThatCannotBeWrittenBack_DoesNotAdviseBindTwoWay(string call, string property, string member)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage($"{property} is two-way by default, but this Bind has no setter, so a change in the control never reaches '{member}'. Pass a setter, convert and convertBack, or only read with mode: BindingMode.OneWay."));
	}

	[TestCase("new Button().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Button's default property is Command, which Bind can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property to bind.")]
	[TestCase("new SearchBar().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "SearchBar's default property is SearchCommand, which Bind can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property, such as SearchBar.TextProperty.")]
	[TestCase("new RefreshView().Bind({|#0:static (ReadOnlyViewModel vm) => vm.IsOn|});", "RefreshView's default property is Command, which Bind can't bind to 'IsOn', so the call throws at run time unless the app registers one. Name the property, such as RefreshView.IsRefreshingProperty.")]
	[TestCase("new Button().Bind({|#0:static (string text) => text|});", "Button's default property is Command, which Bind can't bind to the item, so the call throws at run time unless the app registers one. Name the property to bind.")]
	[TestCase("new Button().Bind({|#0:static (WritableViewModel vm) => vm.Name|}, setter: static (vm, value) => vm.Name = value!);", "Button's default property is Command, which Bind can't bind to 'Name', so the call throws at run time unless the app registers one. Name the property to bind.")]
	[TestCase("new Button().Bind({|#0:static (WritableViewModel vm) => vm.Command|}, convert: static command => $\"{command}\");", "Button's default property is Command, which Bind can't bind to 'Command', so the call throws at run time unless the app registers one. Name the property to bind.")]
	[TestCase("new Grid().Bind({|#0:static (WritableViewModel vm) => vm.Name|});", "Grid has no default property, so this Bind call throws at run time unless the app registers one. Name the property to bind.")]
	public async Task Bind_DefaultPropertyThatCantBeBound_InALibrary_WarnsWithMCTM008(string call, string message)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBackInALibrary().WithMessage(message));
	}

	[TestCase("new Button().Bind(static (WritableViewModel vm) => vm.Command);")]
	[TestCase("new Button().Bind(static (WritableViewModel vm) => vm.Name, convert: static name => (System.Windows.Input.ICommand)new Command(static () => { }));")]
	[TestCase("new Button().Bind(static (WritableViewModel vm) => vm.Selection);")]
	[TestCase("DefaultBindableProperties.Register<SearchBar>(SearchBar.TextProperty); new SearchBar().Bind(static (WritableViewModel vm) => vm.Name);")]
	public async Task Bind_DefaultPropertyThatTakesTheValue_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new SearchBar().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new SearchBar().Bind(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Grid().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	public async Task DefaultPropertyThatAReferencedAssemblyMayRegister_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, libraryThatRegistersSearchBar);
	}

	[Test]
	public async Task DefaultPropertyThatAReferencedProjectMayRegister_ReportsNothing()
	{
		// Arrange
		var code = Create("new SearchBar().BindTwoWay(static (WritableViewModel vm) => vm.Name);");

		// Act & Assert
		await VerifyAnalyzerWithReferencedProjectAsync(code, libraryThatRegistersSearchBar);
	}

	[TestCase("new AppChip().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Shared.ChipView().BindTwoWay(static (WritableViewModel vm) => vm.Name);")]
	public async Task ControlOfAReferencedAssemblyThatRegistersItsDefaultProperty_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call) + "\npublic class AppChip : Shared.ChipView;";

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, libraryWithItsOwnControl);
	}

	[TestCase("new Entry().BindTwoWay({|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	[TestCase("new SearchBar().BindTwoWay({|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	public async Task GetOnlyPropertyWhenAReferencedAssemblyMayRegister_StillReportsMCTM012(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, libraryThatRegistersSearchBar, "Package", UnwritableSource().WithMessage("BindTwoWay can't write to 'Name': it has no setter. Give it a setter that this code can use, or use Bind to only read it."));
	}

	[TestCase("Register<SearchBar>(SearchBar.TextProperty);")]
	[TestCase("Register(SearchBar.TextProperty);")]
	public async Task RegisterThroughUsingStatic_ReportsNothing(string registration)
	{
		// Arrange
		var code = Create("new SearchBar().BindTwoWay(static (WritableViewModel vm) => vm.Name);");
		var setup = $$"""
			using Microsoft.Maui.Controls;
			using static CommunityToolkit.Maui.Markup.DefaultBindableProperties;

			static class MauiProgram
			{
				static void CreateMauiApp() => {{registration}}
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(code, setup);
	}

	[Test]
	public async Task RegisterThroughGlobalUsingStaticOfAnotherFile_ReportsNothing()
	{
		// Arrange
		var code = Create("Register<SearchBar>(SearchBar.TextProperty); new SearchBar().BindTwoWay(static (WritableViewModel vm) => vm.Name);");
		const string globalUsings = "global using static CommunityToolkit.Maui.Markup.DefaultBindableProperties;";

		// Act & Assert
		await VerifyAnalyzerAsync(code, globalUsings);
	}

	// The library may register its control's default property by a way that this project doesn't see.
	[Test]
	public async Task BindTwoWay_ControlOfAReferencedAssembly_ReportsNothing()
	{
		// Arrange
		var code = Create("new Library.RatingView().BindTwoWay(static (WritableViewModel vm) => vm.Count);");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, libraryWithoutMarkup);
	}

	[Test]
	public async Task BindTwoWay_OwnControlWithoutADefaultPropertyInALibrary_WarnsWithMCTM008()
	{
		// Arrange
		var code = Create("new AppControl().BindTwoWay({|#0:static (WritableViewModel vm) => vm.Name|});");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NothingToWriteBackInALibrary().WithMessage("AppControl has no default property, so this BindTwoWay call throws at run time unless the app registers one. Name the property to bind."));
	}

	[Test]
	public async Task BindTwoWay_DefaultPropertyRegisteredInAnotherFile_ReportsNothing()
	{
		// Arrange
		var code = Create("""
			new AppControl().BindTwoWay(static (WritableViewModel vm) => vm.Name);
			new AppEntry().BindTwoWay(static (WritableViewModel vm) => vm.Name);
			""");
		const string mauiProgram =
			"""
			using CommunityToolkit.Maui.Markup;
			using Sample;

			static class MauiProgram
			{
				static void CreateMauiApp() => DefaultBindableProperties.Register<AppControl>(AppControl.TextProperty);
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(code, mauiProgram);
	}

	[TestCase("static class MauiProgram { static void Register<TControl>(BindableProperty property) where TControl : BindableObject => DefaultBindableProperties.Register<TControl>(property); }")]
	[TestCase("static class MauiProgram<TControl> where TControl : BindableObject { static void Register(BindableProperty property) => DefaultBindableProperties.Register<TControl>(property); }")]
	[TestCase("static class MauiProgram { static void CreateMauiApp() { static void Register<TControl>(BindableProperty property) where TControl : BindableObject => DefaultBindableProperties.Register<TControl>(property); } }")]
	public async Task DefaultPropertyRegisteredByAGenericHelper_ReportsNothing(string helper)
	{
		// Arrange
		var code = Create("new SearchBar().Bind(static (WritableViewModel vm) => vm.Name);");
		var setup = $$"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			{{helper}}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(code, setup);
	}

	[Test]
	public async Task Bind_HandlersOverloadWithTheItemItselfAndASetter_ReportsNothing()
	{
		// Arrange
		var code = Create("new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name)), (static (WritableViewModel vm) => vm, nameof(WritableViewModel.Count))], static (WritableViewModel vm, WritableViewModel? value) => { }, convert: static (WritableViewModel? vm) => vm!.Name + vm.Count, convertBack: static (string? text) => new WritableViewModel());");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[Test]
	public async Task Bind_ConvertersOnTheDefaultProperty_DoesNotAdviseBindTwoWay()
	{
		// Arrange
		var code = Create("new Entry().Bind({|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $\"{count}\", convertBack: static (string? text) => 0);");

		// Act & Assert
		await VerifyAnalyzerAsync(code, NeverWritesBack().WithMessage("Entry.Text is two-way by default, but this Bind has no setter, so a change in the control never reaches 'Count'. Pass a setter, or only read with mode: BindingMode.OneWay."));
	}

	// The major version is the first number after the hash algorithm in the Assembly table's only row.
	static byte[] WithMajorVersion(byte[] assembly, int majorVersion)
	{
		using var peReader = new PEReader(new MemoryStream(assembly));
		var offset = peReader.PEHeaders.MetadataStartOffset + peReader.GetMetadataReader().GetTableMetadataOffset(TableIndex.Assembly) + sizeof(int);
		var changed = (byte[])assembly.Clone();
		BinaryPrimitives.WriteUInt16LittleEndian(changed.AsSpan(offset), (ushort)majorVersion);

		return changed;
	}

	static DiagnosticResult NothingToWriteBack() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.NothingToWriteBackDiagnosticId, DiagnosticSeverity.Error).WithLocation(0);

	static DiagnosticResult NothingToWriteBackInALibrary() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.NothingToWriteBackDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);

	static DiagnosticResult NeverWritesBack() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.NeverWritesBackDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);

	static DiagnosticResult UnwritableSource() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.UnwritableSourceDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);

	static DiagnosticResult ControlCannotBindTwoWay() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.ControlCannotBindTwoWayDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);
}