using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// A getter without a parameter type only fits the signatures of earlier releases, so each call below runs one of the 30.
#pragma warning disable MCTM104
[TestFixture]
class OldTypedBindingsTests : BaseMarkupTestFixture
{
	static readonly Func<Label, ViewModel, Label>[] bindsWithEveryArgument =
	[
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, setter: static (vm, name) => vm.Written = name, mode: BindingMode.TwoWay, stringFormat: "[{0}]", source: source),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, [(static vm => vm, nameof(ViewModel.Child)), (static vm => vm.Child, nameof(ViewModel.Nickname))], setter: static (vm, name) => vm.Written = name, mode: BindingMode.TwoWay, stringFormat: "[{0}]", source: source)
	];

	static readonly Func<Label, ViewModel, Label>[] convertingBindsWithEveryArgument =
	[
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, static (vm, name) => vm.Written = name, BindingMode.TwoWay, convert: static (string? name) => name!, convertBack: static (string? text) => text + "<", stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, static (vm, name) => vm.Written = name, BindingMode.TwoWay, converter: new MarkWrittenConverter(), stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, static (vm, name) => vm.Written = name, BindingMode.TwoWay, convert: static (string? name, int _) => name!, convertBack: static (string? text, int _) => text + "<", converterParameter: 1, stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, static (vm, name) => vm.Written = name, BindingMode.TwoWay, converter: new MarkWrittenConverter(), converterParameter: 1, stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, [(static vm => vm, nameof(ViewModel.Child)), (static vm => vm.Child, nameof(ViewModel.Nickname))], static (vm, name) => vm.Written = name, BindingMode.TwoWay, convert: static (string? name) => name!, convertBack: static (string? text) => text + "<", stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, [(static vm => vm, nameof(ViewModel.Child)), (static vm => vm.Child, nameof(ViewModel.Nickname))], static (vm, name) => vm.Written = name, BindingMode.TwoWay, converter: new MarkWrittenConverter(), stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, [(static vm => vm, nameof(ViewModel.Child)), (static vm => vm.Child, nameof(ViewModel.Nickname))], static (vm, name) => vm.Written = name, BindingMode.TwoWay, convert: static (string? name, int _) => name!, convertBack: static (string? text, int _) => text + "<", converterParameter: 1, stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback"),
		static (label, source) => label.Bind(Label.TextProperty, static vm => vm.Child!.Nickname, [(static vm => vm, nameof(ViewModel.Child)), (static vm => vm.Child, nameof(ViewModel.Nickname))], static (vm, name) => vm.Written = name, BindingMode.TwoWay, converter: new MarkWrittenConverter(), converterParameter: 1, stringFormat: "[{0}]", source: source, targetNullValue: "none", fallbackValue: "fallback")
	];

	static readonly Func<View, ViewModel, View>[] commandsWithEveryArgument =
	[
		static (view, source) => ((Button)view).BindCommand(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, BindingMode.TwoWay, source: source),
		static (view, source) => ((Button)view).BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, BindingMode.TwoWay, source: source),
		static (view, source) => view.BindTapGesture(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, source: source, mode: BindingMode.TwoWay, numberOfTapsRequired: 2),
		static (view, source) => view.BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, source: source, mode: BindingMode.TwoWay, numberOfTapsRequired: 2),
		static (view, source) => view.BindSwipeGesture(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, source: source, mode: BindingMode.TwoWay, direction: SwipeDirection.Up, threshold: 40),
		static (view, source) => view.BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, source: source, mode: BindingMode.TwoWay, direction: SwipeDirection.Up, threshold: 40)
	];

	// The last call of each group passes no source, so it runs one of the 6 signatures without that parameter
	static readonly Func<View, ViewModel, Item, View>[] commandsWithAParameterAndEveryArgument =
	[
		static (view, source, item) => ((Button)view).BindCommand(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item),
		static (view, _, item) => ((Button)view).BindCommand(static (ViewModel vm) => vm.Save, static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item),
		static (view, source, item) => ((Button)view).BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item),
		static (view, _, item) => ((Button)view).BindCommand(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item),
		static (view, source, item) => view.BindTapGesture(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, numberOfTapsRequired: 2),
		static (view, _, item) => view.BindTapGesture(static (ViewModel vm) => vm.Save, static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, numberOfTapsRequired: 2),
		static (view, source, item) => view.BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, numberOfTapsRequired: 2),
		static (view, _, item) => view.BindTapGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, numberOfTapsRequired: 2),
		static (view, source, item) => view.BindSwipeGesture(static vm => vm.Save, static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, direction: SwipeDirection.Up, threshold: 40),
		static (view, _, item) => view.BindSwipeGesture(static (ViewModel vm) => vm.Save, static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, direction: SwipeDirection.Up, threshold: 40),
		static (view, source, item) => view.BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, source: source, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, direction: SwipeDirection.Up, threshold: 40),
		static (view, _, item) => view.BindSwipeGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], static (vm, command) => vm.WrittenCommand = command, commandBindingMode: BindingMode.TwoWay, parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSetter: static (x, id) => x.WrittenId = id, parameterBindingMode: BindingMode.TwoWay, parameterSource: item, direction: SwipeDirection.Up, threshold: 40)
	];

	[Test]
	public void Bind_UntypedGetterWithASource_ReadsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var converter = new Suffix();

		// Act
		string?[] texts =
		[
			new Label().Bind(Label.TextProperty, static vm => vm.Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name) => name + "!", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, int count) => name + count, converterParameter: 1, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, converter: converter, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, converter: converter, converterParameter: 1, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name) => name + "!", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, int count) => name + count, converterParameter: 1, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], converter: converter, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], converter: converter, converterParameter: 1, targetNullValue: "", source: viewModel).Text
		];

		// Assert
		Assert.That(texts, Is.EqualTo(new[] { "a", "a!", "a1", "a?", "a?1", "a", "a!", "a1", "a?", "a?1" }));
	}

	[Test]
	public void BindCommand_UntypedGetterWithASource_BindsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Button[] buttons =
		[
			new Button().BindCommand(static vm => vm.Save, source: viewModel),
			new Button().BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel)
		];
		Button[] buttonsWithParameter =
		[
			new Button().BindCommand(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Button().BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(buttons.Select(static button => button.Command), Is.All.SameAs(viewModel.Save));
			Assert.That(buttonsWithParameter.Select(static button => button.Command), Is.All.SameAs(viewModel.Save));
			Assert.That(buttonsWithParameter.Select(static button => button.CommandParameter), Is.All.EqualTo(7));
		}
	}

	[Test]
	public void BindGesture_UntypedGetterWithASource_BindsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Label[] labels =
		[
			new Label().BindTapGesture(static vm => vm.Save, source: viewModel),
			new Label().BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel),
			new Label().BindTapGesture(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Label().BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item),
			new Label().BindSwipeGesture(static vm => vm.Save, source: viewModel),
			new Label().BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel),
			new Label().BindSwipeGesture(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Label().BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];
		var commands = labels.Select(static label => label.GestureRecognizers[0] switch
		{
			TapGestureRecognizer tap => tap.Command,
			SwipeGestureRecognizer swipe => swipe.Command,
			_ => null
		});

		// Assert
		Assert.That(commands, Is.All.SameAs(viewModel.Save));
	}

	// Only the parameterSource can give an untyped parameterGetter its type, so these calls need the overloads that have no source parameter
	[Test]
	public void BindCommandAndGestures_UntypedParameterGetterWithoutASource_BindsBoth()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Button[] buttons =
		[
			new Button { BindingContext = viewModel }.BindCommand(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item),
			new Button { BindingContext = viewModel }.BindCommand(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];
		Label[] labels =
		[
			new Label { BindingContext = viewModel }.BindTapGesture(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item, numberOfTapsRequired: 2),
			new Label { BindingContext = viewModel }.BindTapGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item, numberOfTapsRequired: 2),
			new Label { BindingContext = viewModel }.BindSwipeGesture(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item, direction: SwipeDirection.Up),
			new Label { BindingContext = viewModel }.BindSwipeGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item, direction: SwipeDirection.Up)
		];
		var recognizers = labels.Select(static label => label.GestureRecognizers[0]).ToList();
		var taps = recognizers.OfType<TapGestureRecognizer>().ToList();
		var swipes = recognizers.OfType<SwipeGestureRecognizer>().ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(buttons.Select(static button => (button.Command, button.CommandParameter)), Is.All.EqualTo((viewModel.Save, (object)7)));
			Assert.That(taps.Select(static tap => (tap.Command, tap.CommandParameter, tap.NumberOfTapsRequired)), Is.EqualTo(Enumerable.Repeat((viewModel.Save, (object)7, 2), 2)));
			Assert.That(swipes.Select(static swipe => (swipe.Command, swipe.CommandParameter, swipe.Direction)), Is.EqualTo(Enumerable.Repeat((viewModel.Save, (object)7, SwipeDirection.Up), 2)));
		}
	}

	[Test]
	public void Bind_UntypedGetterWithoutAConverterParameter_PassesTheConverterTheDefault()
	{
		// Arrange
		var viewModel = new ViewModel();

		// Act
		string?[] texts =
		[
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, object? parameter) => parameter is null ? "null" : parameter.GetType().Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, string? parameter) => parameter ?? "null", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, Item? parameter) => parameter is null ? "null" : "an item", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, int parameter) => $"{parameter}", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, object? parameter) => parameter is null ? "null" : parameter.GetType().Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, int parameter) => $"{parameter}", source: viewModel).Text
		];

		// Assert
		Assert.That(texts, Is.EqualTo(new[] { "null", "null", "null", "0", "null", "0" }));
	}

	[Test]
	public void Bind_UntypedGetterWithoutAConverterParameter_PassesConvertBackNull()
	{
		// Arrange
		var viewModel = new ViewModel();
		object? convertBackParameter = viewModel;
		var entry = new Entry().Bind(Entry.TextProperty,
			static vm => vm.Name,
			setter: static (vm, name) => vm.Name = name ?? "",
			convert: static (string? name, object? parameter) => name ?? "",
			convertBack: (string? text, object? parameter) =>
			{
				convertBackParameter = parameter;
				return text ?? "";
			},
			source: viewModel);

		// Act
		entry.Text = "b";

		// Assert
		Assert.That(convertBackParameter, Is.Null);
	}

	[TestCaseSource(nameof(bindsWithEveryArgument))]
	public void Bind_UntypedGetter_PassesEveryArgument(Func<Label, ViewModel, Label> bind)
	{
		// Arrange
		var viewModel = new ViewModel { Child = new ViewModel { Nickname = "a" } };
		var label = bind(new Label(), viewModel);
		var firstText = label.Text;

		// Act
		label.Text = "typed";

		// Assert
		Assert.That((firstText, viewModel.Written), Is.EqualTo(("[a]", "typed")));
	}

	[TestCaseSource(nameof(convertingBindsWithEveryArgument))]
	public void Bind_UntypedGetterWithAConverter_PassesEveryArgument(Func<Label, ViewModel, Label> bind)
	{
		// Arrange
		var viewModel = new ViewModel { Child = new ViewModel { Nickname = "a" } };
		var label = bind(new Label(), viewModel);
		var firstText = label.Text;

		// Act
		label.Text = "typed";
		var textForNull = bind(new Label(), new ViewModel { Child = new ViewModel { Nickname = null } }).Text;
		var textWithoutAChild = bind(new Label(), new ViewModel()).Text;

		// Assert
		Assert.That((firstText, viewModel.Written, textForNull, textWithoutAChild), Is.EqualTo(("[a]", "typed<", "[none]", "fallback")));
	}

	[TestCaseSource(nameof(commandsWithEveryArgument))]
	public void BindCommandOrGesture_UntypedGetter_PassesEveryArgument(Func<View, ViewModel, View> bind)
	{
		// Arrange
		var viewModel = new ViewModel();
		var newCommand = new Command(static () => { });
		var commandOwner = GetCommandOwner(bind(new Button(), viewModel));
		var firstCommand = GetCommand(commandOwner);

		// Act
		SetCommandAndParameter(commandOwner, newCommand, null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((firstCommand, viewModel.WrittenCommand), Is.EqualTo((viewModel.Save, newCommand)));
			AssertGestureSettings(commandOwner);
		}
	}

	[TestCaseSource(nameof(commandsWithAParameterAndEveryArgument))]
	public void BindCommandOrGesture_UntypedGetterWithAParameter_PassesEveryArgument(Func<View, ViewModel, Item, View> bind)
	{
		// Arrange
		var (viewModel, item) = (new ViewModel(), new Item());
		var newCommand = new Command(static () => { });
		var commandOwner = GetCommandOwner(bind(new Button { BindingContext = viewModel }, viewModel, item));
		var (firstCommand, firstParameter) = (GetCommand(commandOwner), GetCommandParameter(commandOwner));

		// Act
		item.Id = 8;
		var changedParameter = GetCommandParameter(commandOwner);
		SetCommandAndParameter(commandOwner, newCommand, 9);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((firstCommand, viewModel.WrittenCommand), Is.EqualTo((viewModel.Save, newCommand)));
			Assert.That((firstParameter, changedParameter, item.WrittenId), Is.EqualTo(((object)7, (object)8, 9)));
			AssertGestureSettings(commandOwner);
		}
	}

	[Test]
	public void Bind_UntypedGetterWithAStringBeforeTheSource_PassesItAsTheConverterParameterAsBefore()
	{
		// Arrange
		var viewModel = new ViewModel();

		// Act
		var label = new Label().Bind(Label.TextProperty, static vm => vm.Name, null, BindingMode.OneWay, static (string? name, object? parameter) => FormattableString.Invariant($"{name}|{parameter}"), null, "{0}", source: viewModel);

		// Assert
		Assert.That(label.Text, Is.EqualTo("a|{0}"));
	}

	// With a string? parameter, the signature without a converterParameter must not make this call ambiguous
	[Test]
	public void Bind_UntypedGetterWithAStringConverterParameter_Compiles()
	{
		// Arrange
		var viewModel = new ViewModel();

		// Act
		var label = new Label().Bind(Label.TextProperty, static vm => vm.Name, null, BindingMode.OneWay, static (string? name, string? parameter) => FormattableString.Invariant($"{name}|{parameter}"), null, "{0}", source: viewModel);

		// Assert
		Assert.That(label.Text, Is.EqualTo("a|{0}"));
	}

	// F# can't import a method with an optional parameter of a generic type that has no default value, and then no other method of that name either
	[Test]
	public void OldSignatures_OptionalParametersOfAGenericType_HaveADefaultValue()
	{
		// Act
		var parametersWithoutADefault = GetOldMethods()
			.SelectMany(static method => method.GetParameters())
			.Where(static parameter => parameter.IsOptional && !parameter.HasDefaultValue)
			.Select(static parameter => parameter.Name);

		// Assert
		Assert.That(parametersWithoutADefault, Is.Empty);
	}

	[Test]
	public void OldSignatures_AreObsoleteHiddenAndLastInLine()
	{
		// Act
		var oldMethods = GetOldMethods();
		var withoutAConverterParameter = oldMethods
			.Where(static method => method.GetGenericArguments().Any(static type => type.Name is "TParam") && method.GetParameters().All(static parameter => parameter.Name is not "converterParameter"))
			.ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(oldMethods, Has.Count.EqualTo(30));
			Assert.That(oldMethods.Select(static method => method.GetCustomAttribute<EditorBrowsableAttribute>()?.State), Is.All.EqualTo(EditorBrowsableState.Never));
			Assert.That(withoutAConverterParameter, Has.Count.EqualTo(2));
			Assert.That(withoutAConverterParameter.Select(static method => method.GetCustomAttribute<OverloadResolutionPriorityAttribute>()?.Priority), Is.All.EqualTo(-2));
			Assert.That(oldMethods.Except(withoutAConverterParameter).Select(static method => method.GetCustomAttribute<OverloadResolutionPriorityAttribute>()?.Priority), Is.All.EqualTo(-1));
		}
	}

	static BindableObject GetCommandOwner(View view) => view.GestureRecognizers is [GestureRecognizer recognizer] ? recognizer : view;

	static ICommand? GetCommand(BindableObject commandOwner) => commandOwner switch
	{
		TapGestureRecognizer tap => tap.Command,
		SwipeGestureRecognizer swipe => swipe.Command,
		_ => ((Button)commandOwner).Command
	};

	static object? GetCommandParameter(BindableObject commandOwner) => commandOwner switch
	{
		TapGestureRecognizer tap => tap.CommandParameter,
		SwipeGestureRecognizer swipe => swipe.CommandParameter,
		_ => ((Button)commandOwner).CommandParameter
	};

	static void SetCommandAndParameter(BindableObject commandOwner, ICommand command, object? parameter)
	{
		switch (commandOwner)
		{
			case TapGestureRecognizer tap:
				(tap.Command, tap.CommandParameter) = (command, parameter);
				break;
			case SwipeGestureRecognizer swipe:
				(swipe.Command, swipe.CommandParameter) = (command, parameter);
				break;
			case Button button:
				(button.Command, button.CommandParameter) = (command, parameter);
				break;
		}
	}

	static void AssertGestureSettings(BindableObject commandOwner)
	{
		switch (commandOwner)
		{
			case TapGestureRecognizer tap:
				Assert.That(tap.NumberOfTapsRequired, Is.EqualTo(2));
				break;
			case SwipeGestureRecognizer swipe:
				Assert.That((swipe.Direction, swipe.Threshold), Is.EqualTo((SwipeDirection.Up, 40u)));
				break;
		}
	}

	static List<MethodInfo> GetOldMethods()
	{
		Type[] extensionTypes = [typeof(TypedBindingExtensions), typeof(TypedGesturesExtensions)];

		return [.. extensionTypes
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
			.Where(static method => method.GetCustomAttribute<ObsoleteAttribute>()?.DiagnosticId is "MCTM104")];
	}

	internal sealed class ViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged
		{
			add { }
			remove { }
		}

		public string Name { get; set; } = "a";
		public string? Nickname { get; init; }
		public ViewModel? Child { get; init; }
		public string? Written { get; set; }
		public ICommand Save { get; } = new Command(static () => { });
		public ICommand? WrittenCommand { get; set; }
	}

	internal sealed class Item : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public int Id { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Id))); } } = 7;
		public int? WrittenId { get; set; }
	}

	sealed class MarkWrittenConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value + "<";
	}

	sealed class Suffix : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => FormattableString.Invariant($"{value}?{parameter}");

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}
}