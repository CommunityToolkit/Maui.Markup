using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

/// <summary>What a new view takes over from the old one after a Hot Reload. Most classes are short versions of pages in public apps</summary>
[TestFixture]
class ValuesOfOtherCodeTests
{
	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	const string usings =
		"""
		using System;
		using System.Collections.Generic;
		using System.Linq;
		using System.Threading.Tasks;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.ApplicationModel;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;
		using Microsoft.Maui.Layouts;

		namespace Demo;

		class ViewModelWithViews
		{
			public Switch CasingSwitch { get; set; } = new();
			public Label Title { get; set; } = new();
			public event EventHandler? Loaded;
			public void Load() { CasingSwitch.IsToggled = true; Title.Text = "Downloading"; }
		}

		class Card : ContentView { public string? Subtitle { get; set; } }

		class Badge : ContentView
		{
			public static BindableProperty CountProperty { get; } = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0);
			public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }
		}

		class Link : Label { public Layout? Target { get; set; } }

		class LabeledRow : HorizontalStackLayout
		{
			public LabeledRow(string name, Label value) { value.Text = "row"; Add(new Label { Text = name }); Add(value); }
		}

		class Panel : ContentView { public Label Body { set { value.Text = "panel"; Content = value; } } }

		static class Theme
		{
			public static void Apply(View view) { if (view is Label label) { label.Text = "theme"; } else if (view is Layout layout) { foreach (var child in layout.OfType<View>()) { Apply(child); } } }
			public static void ApplyTo(ContentPage page) { if (page.Content is Label label) { label.Text = "page"; } }
			public static void AddWords(List<string> words) => words.Add("word");
		}

		static class Views
		{
			static readonly Dictionary<string, Label> labels = [];
			public static Label CreateTitle(string text) => new() { Text = text };
			public static VerticalStackLayout CreateRows() => new() { new Label() };
			public static Label ToTitle(Label label) { label.FontSize = 30; return label; }
			public static Label GetTitle(ContentPage page) => (Label)page.Content;
			public static Label GetFirstLabel(this ContentPage page) => (Label)((Layout)page.Content).Children[0];
			public static Label GetValueLabel(this LabeledRow row) => (Label)row.Children[1];
			public static T Register<T>(this T label, string name) where T : Label { labels[name] = label; return label; }
			public static Label Find(string name) => labels[name];
		}

		abstract class PageWithBody : ContentPage
		{
			protected Label _label = new();
			protected void Build() { _label = new Label(); Content = new VerticalStackLayout { _label, CreateBody() }; Theme.Apply(Content); }
			protected abstract View CreateBody();
		}

		abstract class PageWithHeader : ContentPage
		{
			protected Label _label = new();
			protected View CreateHeader() { _label = new Label(); return new VerticalStackLayout { _label }; }
		}

		class SliderEvents { public IObservable<double> ValueChanged => throw new NotSupportedException(); }

		static class AppExtensions
		{
			static Label? last;
			public static Border Framed(this View view) { var border = new Border(); if (view is Label label) { label.Text = "a"; } border.Content = view; return border; }
			public static T Shown<T>(this T view) where T : View => view.Invoke(shown => shown.IsVisible = true);
			public static Label Pick(Label first) => first;
			public static T Alone<T>(this T view) where T : View { if (view.Parent is Layout parent) { parent.Clear(); } return view; }
			static readonly Dictionary<string, Layout> layouts = [];
			public static T ClearFound<T>(this T view) where T : View { if (layouts.TryGetValue("a", out var found)) { found.Clear(); } return view; }
			public static T ClearFoundLocal<T>(this T view) where T : View { Layout? found; if (layouts.TryGetValue("a", out found)) { found.Clear(); } return view; }
			public static T ClearAll<T>(this T view) where T : View { foreach (var found in layouts.Values) { found.Clear(); } return view; }
			public static T ClearEach<T>(this T view) where T : View { layouts.Values.ToList().ForEach(found => found.Clear()); return view; }
			public static T ClearTarget<T>(this T view) where T : View { if (view is Link link) { link.Target?.Clear(); } return view; }
			public static T ClearIndexed<T>(this T view) where T : View { layouts["a"].Clear(); return view; }
			public static T ClearIndexedLocal<T>(this T view) where T : View { var found = layouts["a"]; found.Clear(); return view; }
			public static T ClearIndexedPattern<T>(this T view) where T : View { if (layouts["a"] is Layout found) { found.Clear(); } return view; }
			public static T ClearParentPattern<T>(this T view) where T : View { if (view is { Parent: Layout parent }) { parent.Clear(); } return view; }
			public static T ClearVisualParent<T>(this T view) where T : View { if (((IVisualTreeElement)view).GetVisualParent() is Layout parent) { parent.Clear(); } return view; }
			public static T ClearVisualParentInALocal<T>(this T view) where T : View { var parent = ((IVisualTreeElement)view).GetVisualParent() as Layout; parent?.Clear(); return view; }
			public static T ClearVisualParentInASwitch<T>(this T view) where T : View { switch (((IVisualTreeElement)view).GetVisualParent()) { case Layout parent: parent.Clear(); break; } return view; }
			public static T ClearVisualParentInASwitchExpression<T>(this T view) where T : View { var count = ((IVisualTreeElement)view).GetVisualParent() switch { Layout parent => RemoveAll(parent), _ => 0 }; return view; }
			static int RemoveAll(Layout layout) { layout.Clear(); return 0; }
			public static T Colored<T>(this T view) where T : View { switch (view) { case Label label: label.TextColor = Colors.Red; break; case Button button: button.TextColor = Colors.Red; break; } return view; }
			public static T Sized<T>(this T view) where T : View { view.HeightRequest = view switch { Label label => label.FontSize * 2, Button button => button.FontSize * 3, _ => 10 }; return view; }
			public static T ClearTargetOfCast<T>(this T view) where T : View { (view as Link)?.Target?.Clear(); return view; }
			public static T Registered<T>(this T view) where T : View { if (last is not null) { last.Text = ""; } return view; }
			public static T Themed<T>(this T view, string theme) where T : View => view;
			public static IObservable<T> Do<T>(this IObservable<T> source, Action<T> action) => source;
			public static T OnLongPressed<T>(this T view, Action action) where T : View => view;
			public static T OnHeld<T>(this T view, Func<Task> action) where T : View => view;
			public static T HoldGesture<T>(this T view, Action action) where T : View => view;
			public static T Titled<T>(this T view, Func<string> getTitle) where T : View => view;
			public static T Badge<T>(this T view, View badge) where T : View => view;
			public static T When<T>(this T view, bool condition, Action<T> change) where T : View { if (condition) { change(view); } return view; }
			public static SliderEvents Events(this Slider slider) => throw new NotSupportedException();
			public static IObservable<double> WhenAnyValue(this Page page, Func<Page, double> getValue) => throw new NotSupportedException();
			public static IObservable<double> CombineLatest(IObservable<double> first, IObservable<double> second, Func<double, double, double> combine) => throw new NotSupportedException();
		}

		""";

	[TestCaseSource(nameof(ValuesThatOtherCodeSets))]
	public void ValueThatOtherCodeSets_IsKept(string members, string[] expected)
	{
		// Act
		var page = Generate(members);

		// Assert
		Assert.That(page.KeptValues.Select(GetName), Is.EqualTo(expected));
	}

	[TestCaseSource(nameof(ValuesThatStayWithTheOldView))]
	public void ValueThatCouldHideAnEditOrStartsOver_IsLeftOut(string members)
	{
		// Act
		var page = Generate(members);

		// Assert
		Assert.That(page.KeptValues, Is.Empty);
	}

	[TestCaseSource(nameof(EditsOfTheStartValue))]
	public void EditOfTheStartValue_ChangesIt(string members, string oldCode, string newCode)
	{
		// Act
		var before = Generate(members);
		var after = Generate(members, edit: code => code.Replace(oldCode, newCode, StringComparison.Ordinal));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues.Select(GetName), Is.EqualTo(["_label.Text"]));
			Assert.That(after.KeptValues.Select(GetName), Is.EqualTo(["_label.Text"]));
			Assert.That(after.KeptValues, Is.Not.EqualTo(before.KeptValues));
		});
	}

	[TestCaseSource(nameof(EditsOfAnAttachedStartValue))]
	public void EditOfAnAttachedStartValue_ChangesIt(string members, string oldCode, string newCode, string keptValue)
	{
		// Arrange
		Assert.That(members, Does.Contain(oldCode));

		// Act
		var before = Generate(members);
		var after = Generate(members.Replace(oldCode, newCode, StringComparison.Ordinal));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues.Select(GetName), Does.Contain(keptValue));
			Assert.That(after.KeptValues.Select(GetName), Does.Contain(keptValue));
			Assert.That(after.KeptValues, Does.Not.Contain(before.KeptValues.FirstOrDefault(value => GetName(value) == keptValue)));
		});
	}

	// A class of the app that has its own Order, and a StackLayout, which has no RowSpacing
	[TestCase("readonly Ranked _label = new(); public Page() => Content = _label; void Show() => _label.Order = 1; class Ranked : Label { public static readonly BindableProperty OrderProperty = BindableProperty.Create(nameof(Order), typeof(int), typeof(Ranked), 0); public int Order { get => (int)GetValue(OrderProperty); set => SetValue(OrderProperty, value); } }", "global::Demo.Page.Ranked.OrderProperty", TestName = "PropertyOfTheViewItself")]
	[TestCase("readonly VerticalStackLayout _stack = []; public Page() => Content = _stack; void Show() => _stack.Spacing(3);", "global::Microsoft.Maui.Controls.StackBase.SpacingProperty", TestName = "PropertyThatOnlyAGridHasToo")]
	public void PropertyOfTheViewType_ComesBeforeTheAttachedOne(string members, string property)
	{
		// Act
		var page = Generate(members);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.KeptValues, Has.Length.EqualTo(1));
			Assert.That(page.Text, Does.Contain(property));
		});
	}

	[TestCase("TextColor = GetAccent()", "TextColor = GetAccent(), FontSize = 20", TestName = "AnotherProperty")]
	[TestCase("new Button()", "new Button { Text = \"start\" }", TestName = "AnotherView")]
	[TestCase("Text = \"start\"", "Text  =\n\"start\" /* comment */", TestName = "SpacesAndComments")]
	[TestCase("\"other\"", "\"edited\"", TestName = "TheOtherCode")]
	[TestCase("static Color GetAccent() => Colors.Red;", "static Color GetAccent() => Colors.Blue;", TestName = "CodeOfAnotherProperty")]
	[TestCase("button.Text = \"invoke\"", "button.Text = \"edited\"", TestName = "InvokeOfAnotherView")]
	[TestCase("button.Text = \"method\"", "button.Text = \"edited\"", TestName = "MethodThatGetsAnotherView")]
	[TestCase("OnLongPressed(() => { })", "OnLongPressed(() => _label.Text = \"held\")", TestName = "LambdaThatRunsLater")]
	[TestCase("OnHeld(async () => { })", "OnHeld(async () => Title = \"held\")", TestName = "AsyncLambdaThatRunsLater")]
	[TestCase("HoldGesture(() => { })", "HoldGesture(() => _label.Text = \"held\")", TestName = "LambdaForAGesture")]
	[TestCase("Title = \"tapped\"", "Title = \"edited\"", TestName = "MethodForAGesture")]
	[TestCase("Resources[\"hint\"] = \"hint\"", "Resources[\"hint\"] = \"edited\"", TestName = "ResourceWithAKey")]
	[TestCase("Title = \"clicked\"", "Title = \"edited\"", TestName = "ClickHandler")]
	[TestCase("Width > 1", "Width > 2", TestName = "ConditionInALambda")]
	[TestCase("BackgroundColor = Colors.White", "BackgroundColor = Colors.Black", TestName = "SamePropertyOfThePage")]
	[TestCase("Text = \"badge\"", "Text = \"edited\"", TestName = "ViewInTheView")]
	[TestCase("Width = 1;", "Width = 2;", TestName = "CallbackOfABindableProperty")]
	public void EditElsewhere_LeavesTheStartValue(string oldCode, string newCode)
	{
		// Arrange
		const string members = """
			static readonly BindableProperty accentProperty = BindableProperty.Create("Accent", typeof(string), typeof(Page), propertyChanged: OnAccentChanged);
			static double Width;
			readonly Label _label;
			string? Accent => (string?)GetValue(accentProperty);
			public Page()
			{
				_label = new() { Text = "start" + Accent + new Label().BackgroundColor + GetName(new Label { BackgroundColor = Colors.Red }), TextColor = GetAccent() };
				_label.OnLongPressed(() => { }).OnHeld(async () => { }).HoldGesture(() => { }).TapGesture(ShowHint).Badge(new Label { Text = "badge" });
				var last = new Button();
				SetText(last);
				last.Clicked += (_, _) => { if (Width > 1) { Title = "clicked"; } };
				Content = new VerticalStackLayout { _label, new Button(), new Button().Invoke(button => button.Text = "invoke"), last };
			}
			void SetText(Button button) { button.Text = "method"; Resources["hint"] = "hint"; BackgroundColor = Colors.White; }
			void ShowHint() => Title = "tapped";
			static Color GetAccent() => Colors.Red;
			static string GetName(View view) => $"{view.BackgroundColor}";
			static void OnAccentChanged(BindableObject bindable, object oldValue, object newValue) => Width = 1;
			void Show() => _label.Text = "other";
			""";

		// Act
		var before = Generate(members);
		var after = Generate(members.Replace(oldCode, newCode, StringComparison.Ordinal));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues, Has.Length.EqualTo(1));
			Assert.That(after.KeptValues, Is.EqualTo(before.KeptValues));
		});
	}

	[TestCase("if (texts.TryGetValue(\"a\", out var text)) { _label.Text = text; _hint.Text = \"start\"; }")]
	[TestCase("if (BindingContext is Card { Subtitle: var text }) { _label.Text = text; _hint.Text = \"start\"; }")]
	public void EditOfAnotherViewInTheSameBlock_LeavesTheStartValue(string block)
	{
		// Arrange
		var members = $$"""
			static readonly Dictionary<string, string> texts = [];
			readonly Label _label = new();
			readonly Label _hint = new();
			public Page() { {{block}} Content = new VerticalStackLayout { _label, _hint }; }
			void Show() => _label.Text = "other";
			""";

		// Act
		var before = Generate(members);
		var after = Generate(members.Replace("\"start\"", "\"edited\"", StringComparison.Ordinal));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues, Has.Length.EqualTo(1));
			Assert.That(after.KeptValues, Is.EqualTo(before.KeptValues));
		});
	}

	// Without the rows of the other code, its children would lie on top of each other
	[Test]
	public void EditOfTheRowsThatOtherCodeAddsTo_ChangesTheStartValueOfTheChildrenToo()
	{
		// Arrange
		const string members = """
			readonly Grid _table = new() { RowDefinitions = [new RowDefinition()] };
			public Page() => Content = _table;
			void AddRow(View cell) { _table.RowDefinitions.Add(new RowDefinition()); _table.Children.Add(cell.Row(1)); }
			""";

		// Act
		var before = Generate(members);
		var after = Generate(members.Replace("RowDefinitions = [", "RowDefinitions = [new RowDefinition(), ", StringComparison.Ordinal));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues.Select(GetName), Is.EqualTo(["_table.RowDefinitions", "_table.Children"]));
			Assert.That(after.KeptValues.Select(GetName), Is.EqualTo(["_table.RowDefinitions", "_table.Children"]));
			Assert.That(after.KeptValues.Intersect(before.KeptValues), Is.Empty);
		});
	}

	// The generator only sees that the library has the text, and not what it is
	[Test]
	public void StartValueFromAnotherLibrary_IsLeftOut_UnlessOnlyAConditionUsesTheLibrary()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse("namespace Library { public static class Texts { public static string Start => \"start\"; public const string Constant = \"start\"; } }\nnamespace Microsoft.Maui.Controls { public static class Themes { public static T UseTheme<T>(this T view, string theme) => view; } }", "Texts.cs", debugOptions)]);
		const string members = "readonly Label _label = new() { Text = Library.Texts.Start }; readonly Button _button = new() { Text = Library.Texts.Constant }; readonly Label _status = new(), _title = new Label().UseTheme(\"start\"); public Page() { if (Library.Texts.Start.Length > 1) { _status.Text = \"start\"; } Content = new VerticalStackLayout { _label, _button, _status, _title }; } void Show() { _label.Text = \"other\"; _button.Text = \"other\"; _status.Text = \"other\"; _title.Text = \"other\"; }";

		// Act
		var page = Generate(members, library.ToMetadataReference());

		// Assert
		Assert.That(page.KeptValues.Select(GetName), Is.EqualTo(["_button.Text", "_status.Text"]));
	}

	// dotnet watch also applies an edit of another project of the app
	[Test]
	public void EditOfAConstantInAnotherProject_ChangesTheStartValue()
	{
		// Arrange
		const string members = "readonly Label _label = new() { Text = Library.Texts.Start }; public Page() => Content = _label; void Show() => _label.Text = \"other\";";

		// Act
		var before = Generate(members, CreateLibrary("start"));
		var after = Generate(members, CreateLibrary("edited"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(before.KeptValues, Has.Length.EqualTo(1));
			Assert.That(after.KeptValues, Has.Length.EqualTo(1));
			Assert.That(after.KeptValues, Is.Not.EqualTo(before.KeptValues));
		});

		static MetadataReference CreateLibrary(string start) =>
			GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"namespace Library; public static class Texts {{ public const string Start = \"{start}\"; }}", "Texts.cs", debugOptions)]).ToMetadataReference();
	}

	// The derived page doesn't see an edit of the balance's start value, so it leaves the balance out
	[Test]
	public void DerivedPageThatFillsALayoutOfItsBasePage_KeepsOnlyWhatItsOwnViewsGot()
	{
		// Act
		var derivedPage = Generate("""
				protected readonly Label Balance = new() { Text = "$0" };
				protected readonly VerticalStackLayout Sections = [];
				public Page() => Content = new VerticalStackLayout { Balance, Sections };
			}

			[RebuildOnHotReload]
			partial class SavingsPage : Page
			{
				readonly VerticalStackLayout _deposits;
				public SavingsPage() { _deposits = []; Sections.Add(_deposits); }
				void AddDeposit(string deposit) { _deposits.Add(new Label { Text = deposit }); Balance.Text = deposit; }
			""");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(derivedPage.Text, Does.Contain("partial class SavingsPage"));
			Assert.That(derivedPage.KeptValues.Select(GetName), Is.EqualTo(["_deposits.Children"]));
		});
	}

	// The text of the page has the same entries as the list, so a value without one would never arrive
	[Test]
	public void ListAndStartValuesOfThePage_HaveTheSameEntries()
	{
		// Act
		var page = Generate("""
			readonly Label @class = new() { Text = "start" };
			readonly Grid _grid = [];
			public Page() => Content = new VerticalStackLayout { @class, _grid };
			void Show() { @class.Text = "other"; _grid.Add(new Label()); }
			""");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.KeptValues.Select(GetName), Is.EqualTo(["class.Text", "_grid.Children"]));
			Assert.That(page.KeptValues[^1], Does.EndWith("=-"));
			Assert.That(page.StartValues, Is.EqualTo($"|{string.Join("|", page.KeptValues)}|"));
			Assert.That(page.Text, Does.Contain("values.KeepValue(this.@class, global::Microsoft.Maui.Controls.Label.TextProperty, \"class.Text="));
			Assert.That(page.Text, Does.Contain("values.KeepChildren(this._grid, \"_grid.Children=-\");"));
		});
	}

	[Test]
	public void ViewOfAViewModelThatThePageCanLose_IsReadWithoutAnException()
	{
		// Act
		var page = Generate("""
			ViewModelWithViews? _vm;
			public Page(ViewModelWithViews vm) { _vm = vm; Build(); }
			void Build() { if (_vm is not null) { _vm.Title = new Label { Text = "Download" }; Content = _vm.Title; } }
			void Close() => _vm = null;
			""");

		// Assert
		Assert.That(page.Text, Does.Contain("values.KeepValue(this._vm?.Title, global::Microsoft.Maui.Controls.Label.TextProperty, \"_vm.Title.Text="));
	}

	[Test]
	[SetCulture("tr-TR")]
	public void StartValues_AreTheSameUnderTurkish()
	{
		// Arrange
		const string members = "readonly Label info = new() { FontSize = 1.5, Text = \"İı\" }; const double width = 2.5; public Page() { info.WidthRequest = width; Content = info; } void Show() { info.Text = \"i\"; info.WidthRequest = 1; info.FontSize = 2; }";

		// Act
		var turkish = Generate(members);
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		var invariant = Generate(members);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(turkish.KeptValues, Has.Length.EqualTo(3));
			Assert.That(turkish.Text, Is.EqualTo(invariant.Text));
		});
	}

	[TestCaseSource(nameof(PagesWithManyCallsOfTheApp))]
	public void ManyCallsOfTheApp_DoNotSlowDownTheGenerator(string members)
	{
		// Arrange
		Generate("public Page() => Content = new Label();");
		var watch = Stopwatch.StartNew();

		// Act
		Generate(members);

		// Assert: it takes about 0.05 seconds, and took 10 seconds when each call tripled the settings
		Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(3)));
	}

	static IEnumerable<TestCaseData> ValuesThatOtherCodeSets()
	{
		yield return Kept("AttachedSettersOfAGrid", """
			readonly Label _label = new();
			readonly Grid _grid;
			public Page() => Content = _grid = new Grid { _label };
			void Move() { Grid.SetRow(_label, 1); Grid.SetRowSpan(_label, 2); _grid.SetColumn(_label, 1); Microsoft.Maui.Controls.Grid.SetColumnSpan(_label, 2); }
			""", "_label.Row", "_label.RowSpan", "_label.Column", "_label.ColumnSpan");
		yield return Kept("MarkupMethodsForRowsAndColumns", """
			enum Line { First, Last }
			readonly Label _label = new(), _other = new();
			public Page() => Content = new Grid { _label, _other };
			void Move() { _label.Row(Line.Last).Column(1, 2); _other.Row(0, 1).Column(Line.First).RowSpan(2).ColumnSpan(2); }
			""", "_label.Column", "_label.ColumnSpan", "_label.Row", "_other.ColumnSpan", "_other.RowSpan", "_other.Column", "_other.Row");
		yield return Kept("AttachedValuesOfAbsoluteAndFlexLayout", """
			readonly Label _label = new(), _other = new();
			public Page() => Content = new VerticalStackLayout { _label, _other };
			void Move()
			{
				AbsoluteLayout.SetLayoutBounds(_label, new Rect(0, 0, 1, 1));
				_label.LayoutFlags(AbsoluteLayoutFlags.All);
				FlexLayout.SetGrow(_label, 1);
				FlexLayout.SetShrink(_label, 0);
				_other.Order(1).AlignSelf(FlexAlignSelf.End).Basis(0.5f, true);
			}
			""", "_label.LayoutBounds", "_label.LayoutFlags", "_label.Grow", "_label.Shrink", "_other.Basis", "_other.AlignSelf", "_other.Order");
		yield return Kept("ItemsOfALayout", """
			readonly VerticalStackLayout _stack = [];
			readonly Grid _grid = [];
			public Page() => Content = new VerticalStackLayout { _stack, _grid };
			void Load(List<string> items) { _stack.ItemsSource(items); BindableLayout.SetEmptyView(_grid, "none"); }
			""", "_stack.ItemsSource", "_grid.EmptyView");
		yield return Kept("ColumnsAndPositionFromASizeChangedHandlerOfThePage", """
			readonly Grid _table;
			readonly Label _details = new();
			public Page() { Content = _table = new Grid { new Label(), _details }; SizeChanged += OnPageSizeChanged; }
			void OnPageSizeChanged(object? sender, EventArgs e)
			{
				if (Width > Height) { _table.ColumnDefinitions = [new ColumnDefinition(300), new ColumnDefinition()]; Grid.SetColumn(_details, 1); }
			}
			""", "_table.ColumnDefinitions", "_details.Column");
		yield return Kept("AssignmentInAnotherMethod", """
			readonly Label _title = new();
			public Page() => Content = _title;
			void IQueryAttributable.ApplyQueryAttributes(IDictionary<string, object> query) => _title.Text = (string)query["title"];
			""", "_title.Text");
		yield return Kept("ViewOfAnOutParameter", """
			Border line;
			public Page() => Content = new VerticalStackLayout().Children(new Border { IsVisible = false }.Assign(out line));
			public bool IsSelected { set => line.IsVisible = value; }
			""", "line.IsVisible");
		yield return Kept("SetValueAndMarkupMethod", """
			readonly ScrollView scroll = new();
			public Page() => Content = scroll;
			protected override void OnSizeAllocated(double width, double height) { base.OnSizeAllocated(width, height); scroll.Padding(4); scroll.SetValue(HeightRequestProperty, height); }
			""", "scroll.Padding", "scroll.HeightRequest");
		yield return Kept("ClickThatShowsAPanel", """
			readonly VerticalStackLayout _panel = new() { IsVisible = false };
			public Page() => Content = new VerticalStackLayout { new Button().OnClicked(Show), _panel };
			void Show() => _panel.IsVisible = true;
			""", "_panel.IsVisible");
		yield return Kept("TextOfAButtonWithAHandler", """
			int count;
			readonly Button _button = new() { Text = "Click me" };
			public Page() { _button.Clicked += OnClicked; Content = _button; }
			void OnClicked(object? sender, EventArgs e) { count++; _button.Text = $"Clicked {count} times"; }
			""", "_button.Text");
		yield return Kept("SeveralFluentCalls", """
			readonly Label _label = new();
			public Page() => Content = _label;
			void Warn() => _label.FontSize(20).Text("Warning");
			""", "_label.Text", "_label.FontSize");
		yield return Kept("Animation", """
			public Page() { Content = new Label { Scale = 0 }; Loaded += Show; }
			async void Show(object? sender, EventArgs e) => await Content.ScaleToAsync(1, 300, Easing.SpringOut);
			""", "Content.Scale");
		yield return Kept("StaticCallbackOfABindableProperty", """
			readonly Label _label = new();
			public static readonly BindableProperty CaptionProperty = BindableProperty.Create(nameof(Caption), typeof(string), typeof(Page), propertyChanged: OnCaptionChanged);
			public string? Caption { get => (string?)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
			public Page() => Content = _label;
			static void OnCaptionChanged(BindableObject bindable, object oldValue, object newValue) => ((Page)bindable)._label.Text = (string)newValue;
			""", "_label.Text");
		yield return Kept("LocalForTheContent", """
			public Page() { SizeChanged += Resize; Content = new Image(); }
			static void Resize(object? sender, EventArgs e)
			{
				var page = (Page)(sender ?? throw new InvalidOperationException());
				var image = (Image)(page.Content ?? throw new InvalidOperationException());
				image.WidthRequest = page.Width;
			}
			""", "Content.WidthRequest");
		yield return Kept("ListFromARefreshOnTheMainThread", """
			CollectionView _friends;
			public Page() { _friends = BuildList(); Content = new RefreshView { Content = _friends }.Invoke(view => view.Refreshing += (_, _) => Load()); }
			static CollectionView BuildList() { var list = new CollectionView { Header = "Friends" }; return list; }
			void Load() => MainThread.BeginInvokeOnMainThread(() => _friends.ItemsSource = new[] { "a" });
			""", "_friends.ItemsSource");
		yield return Kept("SelectedItemAfterTheList", """
			readonly Picker _picker = new();
			public Page() => Content = _picker;
			public void Fill(object context, List<string> items) { _picker.SelectedItem = items[0]; _picker.Title = "a"; _picker.ItemsSource = items; _picker.BindingContext = context; }
			""", "_picker.Title", "_picker.ItemsSource", "_picker.BindingContext", "_picker.SelectedItem");
		yield return Kept("BindablePropertyInAProperty", """
			readonly Badge _badge = new();
			public Page() => Content = _badge;
			void Receive() => _badge.Count = 1;
			""", "_badge.Count");
		yield return Kept("ChildrenOfAnEmptyLayout", """
			readonly Grid _presenter;
			readonly VerticalStackLayout _stack = new() { Spacing = 4 };
			public Page() => Content = new VerticalStackLayout { (_presenter = []), _stack };
			public void Show(View view) { _presenter.Children.Add(view); _stack.Insert(0, new Label()); }
			""", "_presenter.Children", "_stack.Children");
		yield return Kept("ChildrenFromTheMarkupMethod", """
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack;
			void Show() => _stack.Children(new Label());
			""", "_stack.Children");
		yield return Kept("ChildrenFromACollectionExpression", """
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack;
			void Show(List<string> names) => _stack.Children([new Label(), .. names.Select(static name => new Label { Text = name })]);
			""", "_stack.Children");
		yield return Kept("ChildrenOnAPageWithAMethodOfTheApp", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Entry().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""", "_details.Children");
		yield return Kept("ChildrenOnAPageWithTwoMethodsOfTheApp", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Entry().Themed("dark").Themed("light"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""", "_details.Children");
		yield return Kept("ChildrenOnAPageWithMethodsOfTheAppThatWrapViews", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().Framed().Themed("dark").Shown().Themed("light"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""", "_details.Children");
		yield return Kept("ChildrenOnAPageWithMethodsOfTheAppThatCheckTheType", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().Colored().Sized().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""", "_details.Children");
		yield return Kept("ChildrenOnAPageWithAControlOfTheApp", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new LabeledRow("Name", new Label()).Themed("dark").Themed("light"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""", "_details.Children");
		yield return Kept("ContentFromAListOfThePage", """
			readonly List<View> _tabs = [];
			ContentView _host;
			public Page() { _host = new ContentView(); Content = _host; }
			void Select(int index) => _host.Content = _tabs[index];
			""", "_host.Content");
		yield return Kept("ViewsOfTheViewModel", """
			readonly ViewModelWithViews _vm;
			public Page(ViewModelWithViews vm) { _vm = vm; Build(); }
			void Build() { _vm.CasingSwitch = new Switch(); _vm.Title = new Label { Text = "Download" }; Content = new VerticalStackLayout { _vm.Title, _vm.CasingSwitch }; }
			""", "_vm.Title.Text", "_vm.CasingSwitch.IsToggled");
		yield return Kept("ChildrenFromAnOnAppearingThatDoesNotRunAgain", """
			readonly ViewModelWithViews _vm = new();
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack;
			protected override void OnAppearing() { base.OnAppearing(); _vm.Loaded += (_, _) => Title = "Loaded"; _stack.Add(new Button()); }
			""", "_stack.Children");
		yield return Kept("ClickOnAPageThatBuildsInOnHandlerChanging", """
			Label? _status;
			protected override void OnHandlerChanging(HandlerChangingEventArgs args) { if (args.OldHandler is not null) { Title = ""; } if (args.NewHandler is not null) { Build(); } }
			void Build() => Content = new VerticalStackLayout { new Button().OnClicked(() => _status!.Text = "Saved"), new Label().Assign(out _status) };
			""", "_status.Text");
		yield return Kept("ClickThatMovesAView", """
			readonly Image _menu = new();
			public Page() => Content = _menu;
			async Task Open() { await _menu.RotateToAsync(360); await _menu.TranslateToAsync(0, 10); await _menu.FadeToAsync(1); }
			""", "_menu.Rotation", "_menu.TranslationX", "_menu.TranslationY", "_menu.Opacity");
		yield return Kept("EventsThatReportNoInput", """
			readonly Label _label;
			readonly Button _button = new();
			readonly Entry _entry = new();
			readonly RefreshView _refresh = new();
			public Page()
			{
				var tap = new TapGestureRecognizer();
				var swipe = new SwipeGestureRecognizer();
				tap.Tapped += (_, _) => _label.Text = "tapped";
				swipe.Swiped += (_, _) => _label.FontSize = 20;
				_button.Pressed += (_, _) => _label.Opacity = 1;
				_button.Released += (_, _) => _label.Scale = 1;
				_entry.Completed += (_, _) => _label.IsVisible = true;
				_refresh.Refreshing += (_, _) => _label.Rotation = 1;
				_label = new() { GestureRecognizers = { tap, swipe } };
				Content = new VerticalStackLayout { _label, _button, _entry, _refresh };
			}
			""", "_label.Text", "_label.FontSize", "_label.Opacity", "_label.Scale", "_label.IsVisible", "_label.Rotation");
		yield return Kept("ButtonsInALoopAndInAConditional", """
			readonly Button _day = new(), _week = new(), _month = new(), _year = new();
			public Page() => Content = new VerticalStackLayout { _day, _week, _month, _year };
			void Select(bool isDay)
			{
				foreach (var button in new[] { _day, _week }) { button.BackgroundColor = Colors.White; }
				foreach (var button in new Button[] { _month, _year }) { button.Opacity = 1; }
				var selected = isDay ? _day : _week;
				selected.TextColor = Colors.Blue;
			}
			""", "_day.BackgroundColor", "_week.BackgroundColor", "_month.Opacity", "_year.Opacity", "_day.TextColor", "_week.TextColor");
		yield return Kept("RowsAndChildrenOfATable", """
			readonly Grid _table = new();
			public Page() => Content = _table;
			void AddRow(View cell) { _table.RowDefinitions.Add(new RowDefinition()); _table.Children.Add(cell.Row(_table.RowDefinitions.Count - 1)); }
			""", "_table.RowDefinitions", "_table.Children");
		yield return Kept("ChildrenFromOnSizeAllocated", """
			double width;
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack;
			protected override void OnSizeAllocated(double width, double height) { base.OnSizeAllocated(width, height); if (this.width != width) { this.width = width; _stack.Clear(); _stack.Add(new Label()); } }
			""", "_stack.Children");
		yield return Kept("ChildrenFromLoadedOfThePage", """
			readonly VerticalStackLayout _stack = [];
			public Page() { this.Loaded += (_, _) => _stack.Add(new Button()); Content = _stack; }
			""", "_stack.Children");
		yield return Kept("LocalThatNeverChanges", """
			readonly Label _label = new();
			readonly Button _button = new();
			public Page() { var saved = "Saved"; _button.Clicked += (_, _) => _label.Text = saved; Content = new VerticalStackLayout { _label, _button }; }
			""", "_label.Text");
		yield return Kept("MarginFromTheSizeOfAnotherView", """
			readonly Label _label = new();
			readonly Border _card = new();
			public Page() { _card.SizeChanged += (_, _) => _label.Margin = new(_card.Height); Content = new VerticalStackLayout { _label, _card }; }
			""", "_label.Margin");
		yield return Kept("PropertyThatASliderOnlyReads", """
			readonly Label _label = new();
			readonly Slider _slider = new();
			string Status { get => _label.Text; set => _label.Text = value; }
			public Page() { _slider.ValueChanged += (_, _) => Console.WriteLine(Status); Content = new VerticalStackLayout { _label, _slider }; }
			void Save() => Status = "Saved";
			""", "_label.Text");
		yield return Kept("AnimationInOnAppearingAndInAClick", """
			readonly Image _logo = new() { Opacity = 0 };
			public Page() => Content = new VerticalStackLayout { _logo, new Button().OnClicked(Hide) };
			protected override async void OnAppearing() { base.OnAppearing(); await _logo.FadeToAsync(1); }
			void Hide() => _logo.Opacity = 0.5;
			""", "_logo.Opacity");
		yield return Kept("AssignmentBehindANullConditional", """
			Label? _label = new() { Text = "start" };
			public Page() => Content = _label;
			void Show() => _label?.Text = "a";
			""", "_label.Text");
		yield return Kept("CallbackThatReachesTheViewBehindANullConditional", """
			Label _label = new() { Text = "start" };
			public Page() => Content = _label;
			static void OnNameChanged(BindableObject bindable, object oldValue, object newValue) => (bindable as Page)?._label.Text = (string)newValue;
			""", "_label.Text");
		yield return Kept("VariableOfAPattern", """
			Label? _label = new() { Text = "start" };
			public Page() => Content = _label;
			void Show() { if (_label is Label label) { label.Text = "a"; } }
			""", "_label.Text");
		yield return Kept("FluentCallBehindANullConditional", """
			Label? _label = new() { Text = "start" };
			public Page() => Content = _label;
			void Show() => _label?.Text("a");
			""", "_label.Text");
		yield return Kept("AnimationBehindANullConditional", """
			Label? _label = new();
			public Page() => Content = _label;
			void Hide() => _label?.FadeToAsync(0);
			""", "_label.Opacity");
		yield return Kept("ChildrenAddedBehindANullConditional", """
			VerticalStackLayout? _stack = [];
			public Page() => Content = _stack;
			void Show() => _stack?.Children.Add(new Label());
			""", "_stack.Children");
		yield return Kept("ChildAddedToALayoutBehindANullConditional", """
			VerticalStackLayout? _stack = [];
			public Page() => Content = _stack;
			void Show() => _stack?.Add(new Label());
			""", "_stack.Children");

		static TestCaseData Kept(string name, string members, params string[] expected) => new TestCaseData(members, expected).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> ValuesThatStayWithTheOldView()
	{
		yield return LeftOut("AttachedPropertyOfAnotherClass", """
			readonly Label _label = new();
			public Page() => Content = _label;
			void Show() { SemanticProperties.SetDescription(_label, "a"); _label.SemanticDescription("b"); AutomationProperties.SetName(_label, "c"); }
			""");
		yield return LeftOut("ViewOfTheCopyAsTheEmptyView", """
			readonly VerticalStackLayout _stack = [];
			readonly Label _label = new();
			public Page() => Content = new VerticalStackLayout { _stack, _label };
			void Show() => BindableLayout.SetEmptyView(_stack, _label);
			""");
		yield return LeftOut("PositionFromTheUser", """
			readonly Label _label = new();
			readonly Slider _slider = new();
			public Page() => Content = new Grid { _label, _slider };
			void Show() => Grid.SetRow(_label, (int)_slider.Value);
			""");
		yield return LeftOut("PositionThatAHandlerOfTheUserSets", """
			readonly Label _label = new();
			public Page() { var slider = new Slider(); slider.ValueChanged += (_, _) => Grid.SetColumn(_label, 1); Content = new Grid { _label, slider }; }
			""");
		yield return LeftOut("BoundPosition", """
			readonly Label _label = new();
			public Page() => Content = _label.Bind(Grid.RowProperty, "Row");
			void Show() => Grid.SetRow(_label, 1);
			""");
		yield return LeftOut("ChildrenOfALayoutThatAStaticMemberOfTheAppCanHold", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().Registered().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatAMethodOfTheAppCanFindAsTheParent", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().Alone().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsInItsDictionary", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearFound().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsInItsDictionaryWithALocal", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearFoundLocal().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsInALoop", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearAll().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsInALambda", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearEach().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatAControlOfTheAppHolds", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Link().ClearTarget().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ViewOfTheConstructorOnly", """
			readonly Label _title = new();
			public Page(string title) { Content = new VerticalStackLayout { _title }; _title.Text = title; }
			""");
		yield return LeftOut("ViewThatTheRebuildKeeps", """
			readonly Label _title;
			public Page(Label title) { _title = title; Content = new VerticalStackLayout { _title }; }
			void Show() => _title.Text = "a";
			""");
		yield return LeftOut("MethodThatTheRebuildRunsToo", """
			Label _title;
			int step;
			public Page() => Build();
			void Build() { Content = _title = new Label(); ShowStep(); }
			void ShowStep() => _title.Text = $"{step}";
			void Next() { step++; ShowStep(); }
			""");
		yield return LeftOut("MethodThatOnHandlerChangingRunsToo", """
			Label? _title;
			protected override void OnHandlerChanging(HandlerChangingEventArgs args) { if (args.OldHandler is not null) { Title = ""; } if (args.NewHandler is not null) { Build(); ShowTitle(); } }
			void Build() => Content = new Label().Assign(out _title);
			void ShowTitle() => _title.Text = "Title";
			""");
		yield return LeftOut("PropertyWithoutABindableProperty", """
			readonly Card _card = new();
			public Page() => Content = _card;
			void Show() => _card.Subtitle = "a";
			""");
		yield return LeftOut("TextNextToASlider", """
			readonly Slider _red = new();
			readonly Label _hex = new();
			public Page() { _red.ValueChanged += OnValueChanged; Content = new VerticalStackLayout { _red, _hex }; }
			void OnValueChanged(object? sender, ValueChangedEventArgs e) => ShowColor(e.NewValue);
			void ShowColor(double red) => _hex.Text = $"{red}";
			""");
		yield return LeftOut("TextFromAnObservableOfASlider", """
			Slider _red;
			readonly Label _hex = new();
			public Page() => Content = new VerticalStackLayout { new Slider().Assign(out _red), _hex };
			void Observe() => this.WhenAnyValue(page => page._red.Value).Do(red => _hex.Text = $"{red}");
			""");
		yield return LeftOut("TextFromTwoObservables", """
			readonly Slider _red = new(), _blue = new();
			readonly Label _hex = new();
			public Page() => Content = new VerticalStackLayout { _red, _blue, _hex };
			void Observe() => AppExtensions.CombineLatest(this.WhenAnyValue(x => x._red.Value), this.WhenAnyValue(x => x._blue.Value), (red, blue) => red + blue).Do(color => _hex.Text = $"{color}");
			""");
		yield return LeftOut("ColorOfSeveralSliders", """
			readonly Slider _red = new();
			readonly BoxView _box = new();
			public Page() => Content = new VerticalStackLayout { _red, new Button().OnClicked(ShowColor), _box };
			void ShowColor() { var red = _red.Value; _box.Color = Color.FromRgb(red, 0, 0); }
			""");
		yield return LeftOut("CounterThatStartsOver", """
			int count;
			readonly Label _label = new();
			public Page() => Build();
			void Build() { count = 0; Content = new VerticalStackLayout { _label, new Button().OnClicked(Count) }; }
			void Count() { count++; _label.Text = $"{count}"; }
			""");
		yield return LeftOut("BoundProperty", """
			readonly Entry _entry = new Entry().Bind(Entry.TextProperty, "Name");
			public Page() => Content = _entry;
			void Clear() => _entry.Text = "";
			""");
		yield return LeftOut("DynamicResource", """
			readonly Label _label = new();
			public Page() { _label.SetDynamicResource(Label.TextColorProperty, "Accent"); Content = _label; }
			void Warn() => _label.TextColor = Colors.Red;
			""");
		yield return LeftOut("PropertyThatOtherCodeBinds", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnBindingContextChanged() { base.OnBindingContextChanged(); _label.Text = ""; _label.SetBinding(Label.TextProperty, "Name"); }
			""");
		yield return LeftOut("RefreshThatWouldLoadAgain", """
			readonly RefreshView _refresh = new();
			public Page() => Content = _refresh;
			void Load() => _refresh.IsRefreshing = true;
			""");
		yield return LeftOut("InputWithAHandler", """
			readonly Entry _search = new();
			public Page() { _search.TextChanged += (_, _) => Search(); Content = _search; }
			void Search() { }
			void Clear() => _search.Text = "";
			""");
		yield return LeftOut("ContentFromADictionaryThatTheRebuildFills", """
			readonly Dictionary<string, View> _engines = [];
			ContentView _host;
			public Page() => Build();
			void Build() { _engines.Clear(); _engines.Add("a", new Label()); Content = _host = new ContentView(); }
			void Select(string name) => _host.Content = _engines[name];
			""");
		yield return LeftOut("ChildThatTheRebuildCreates", """
			Image _image;
			readonly Grid _grid = [];
			public Page() => Build();
			void Build() { _image = new Image(); Content = _grid; }
			void ShowImage() => _grid.Children.Add(_image);
			""");
		yield return LeftOut("ChildrenNextToThoseOfTheUI", """
			readonly VerticalStackLayout _stack = new() { new Label() };
			public Page() => Content = _stack;
			void Add() => _stack.Children.Add(new Button());
			""");
		yield return LeftOut("ChildrenNextToThoseOfACollectionExpression", """
			readonly VerticalStackLayout _stack = [new Label()];
			public Page() => Content = _stack;
			void Add() => _stack.Children.Add(new Button());
			""");
		yield return LeftOut("ChildrenThatOnAppearingAdds", """
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack;
			protected override void OnAppearing() { base.OnAppearing(); Fill(); }
			void Fill() => _stack.Add(new Button());
			""");
		yield return LeftOut("ChildrenThatEveryNewViewAdds", """
			readonly VerticalStackLayout _stack = [];
			public Page() { _stack.Loaded += (_, _) => _stack.Add(new Button()); Content = _stack; }
			""");
		yield return LeftOut("ChildrenOfALayoutForXamarinForms", """
			readonly Microsoft.Maui.Controls.Compatibility.Grid _grid = new();
			public Page() => Content = _grid;
			void Add(View view) => _grid.Children.Add(view);
			""");
		yield return LeftOut("LocalAfterAnAwait", """
			readonly Button _button = new();
			public Page() => Content = _button;
			async Task Save() { var button = _button; button.IsEnabled = false; await Task.Yield(); button.IsEnabled = true; }
			""");
		yield return LeftOut("OpeningAnimation", """
			readonly Image _logo = new() { Opacity = 0 };
			public Page() => Content = _logo;
			protected override async void OnAppearing() { base.OnAppearing(); _logo.Scale = 0; await Show(); }
			async Task Show() { await _logo.FadeToAsync(1); await _logo.ScaleToAsync(1); }
			""");
		yield return LeftOut("CounterInALocal", """
			readonly Label _label = new() { Text = "0" };
			public Page() { var count = 0; Content = new VerticalStackLayout { _label, new Button().Invoke(button => button.Clicked += (_, _) => _label.Text = $"{++count}") }; }
			""");
		yield return LeftOut("InvokeOfTheLayout", """
			readonly Label _label = new();
			public Page() => Content = new VerticalStackLayout().Invoke(stack => { _label.Text = "a"; stack.Add(_label); });
			""");
		yield return LeftOut("LoopOfACollection", """
			readonly Label _label = new();
			readonly List<string> _names = ["a", "b"];
			public Page() => Build();
			void Build() { _names.ForEach(name => _label.Text += name); Content = _label; }
			""");
		yield return LeftOut("ViewFromALayout", """
			readonly VerticalStackLayout _stack;
			readonly Label _label;
			public Page() { _stack = new VerticalStackLayout { new Label { Text = "start" } }; _label = (Label)_stack.First(); Content = _stack; }
			void Show() => _label.Text = "other";
			""");
		yield return LeftOut("PropertyThatASliderSets", """
			readonly Slider _slider = new();
			readonly Label _label = new();
			double Volume { set => _label.Text = $"{value}"; }
			public Page() { _slider.ValueChanged += (_, e) => Volume = e.NewValue; Content = new VerticalStackLayout { _slider, _label }; }
			""");
		yield return LeftOut("TextFromTheEventsOfASlider", """
			readonly Slider _red = new();
			readonly Label _hex = new();
			public Page() { Content = new VerticalStackLayout { _red, _hex }; }
			void Observe() => _red.Events().ValueChanged.Do(red => _hex.Text = $"{red}");
			""");
		yield return LeftOut("TextFromAMarkupHandler", """
			readonly Label _label = new();
			public Page() => Content = new VerticalStackLayout { new Slider().OnValueChanged(value => _label.Text = $"{value}"), _label };
			""");
		yield return LeftOut("InputWithAMarkupHandler", """
			readonly Entry _search = new Entry().OnTextChanged(_ => { });
			public Page() => Content = _search;
			void Clear() => _search.Text = "";
			""");
		yield return LeftOut("SelectionWithACommand", """
			readonly CollectionView _list = new() { SelectionChangedCommand = new Command(() => { }) };
			public Page() => Content = _list;
			void Select() => _list.SelectedItem = "a";
			""");
		yield return LeftOut("BindingWithoutAProperty", """
			readonly Entry _entry = new Entry().Bind("Name");
			public Page() => Content = _entry;
			void Clear() => _entry.Text = "";
			""");
		yield return LeftOut("ColorForLightAndDark", """
			readonly Label _label = new();
			public Page() { _label.SetAppThemeColor(Label.TextColorProperty, Colors.Black, Colors.White); Content = _label; }
			void Warn() => _label.TextColor = Colors.Red;
			""");
		yield return LeftOut("ChildrenThatAMarkupLoadedHandlerAdds", """
			readonly VerticalStackLayout _stack = [];
			public Page() => Content = _stack.OnLoaded(() => _stack.Add(new Button()));
			""");
		yield return LeftOut("ChildrenThatASizeChangedHandlerAdds", """
			readonly VerticalStackLayout _stack = [];
			public Page() { _stack.SizeChanged += (_, _) => _stack.Add(new Button()); Content = _stack; }
			""");
		yield return LeftOut("ViewFromAnotherLibrary", """
			readonly Label _label = (Label)new DataTemplate(typeof(Label)).CreateContent();
			public Page() => Content = _label;
			void Show() => _label.Text = "a";
			""");

		yield return LeftOut("ChildrenOfALayoutThatTheAppGetsByName", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearIndexed().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppGetsByNameInALocal", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearIndexedLocal().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppGetsByNameInAPattern", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearIndexedPattern().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsAsTheParentInAPattern", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearParentPattern().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsAsTheVisualParent", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearVisualParent().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatAControlOfTheAppHoldsAfterACast", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Link().ClearTargetOfCast().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsAsTheVisualParentInALocal", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearVisualParentInALocal().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsAsTheVisualParentInASwitch", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearVisualParentInASwitch().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ChildrenOfALayoutThatTheAppFindsAsTheVisualParentInASwitchExpression", """
			readonly VerticalStackLayout _details;
			public Page() => Content = new VerticalStackLayout { Children = { new Label().ClearVisualParentInASwitchExpression().Themed("dark"), new VerticalStackLayout().Assign(out _details) } };
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("ViewFromTheAppOrNew", """
			Label _label = new();
			public Page() => Build();
			void Build() { _label = Width > 1 ? Views.CreateTitle("start") : new Label(); Content = _label; }
			void Show() => _label.Text = "other";
			""");
		yield return LeftOut("ViewFromAMethodThatGetsItFromTheAppOrCreatesIt", """
			Label _label;
			public Page() => Content = _label = Create(true);
			static Label Create(bool isTitle) { if (isTitle) { return Views.CreateTitle("start"); } return new Label(); }
			void Show() => _label.Text = "other";
			""");
		yield return LeftOut("ChildrenOfALayoutFromTheAppOrNew", """
			VerticalStackLayout _details = [];
			public Page() => Build();
			void Build() { _details = Width > 1 ? Views.CreateRows() : new VerticalStackLayout(); Content = _details; }
			public void Fill() => _details.Children.Add(new Label().Text("detail"));
			""");
		yield return LeftOut("TextOfAnInputBehindANullConditional", """
			Slider? _slider = new();
			Label? _label = new();
			public Page() => Content = new VerticalStackLayout { _slider, _label };
			void Show() => _label?.Text = $"{_slider?.Value}";
			""");
		yield return LeftOut("TextFromTheEventOfAnInputBehindANullConditional", """
			Slider? _slider = new();
			Label? _label = new();
			public Page() { _slider?.ValueChanged += OnValueChanged; Content = new VerticalStackLayout { _slider, _label }; }
			void OnValueChanged(object? sender, ValueChangedEventArgs args) => _label?.Text = $"{args.NewValue}";
			""");
		yield return LeftOut("PropertyBoundBehindANullConditional", """
			Label? _label;
			public Page() => Build();
			void Build() { _label = new(); _label?.Bind(Label.TextProperty, "Name"); Content = _label; }
			void Show() => _label?.Text = "a";
			""");
		yield return LeftOut("PropertyThatOtherCodeBindsBehindANullConditional", """
			Label? _label = new();
			public Page() => Content = _label;
			void Show() => _label?.Text = "a";
			void ShowName() => _label?.Bind(Label.TextProperty, "Name");
			""");
		yield return LeftOut("PropertyWhoseBindablePropertyThePageCannotUse", """
			readonly Header _header = new();
			public Page() => Content = _header;
			void Show() => _header.Caption = "a";
			class Header : Label { static readonly BindableProperty CaptionProperty = BindableProperty.Create(nameof(Caption), typeof(string), typeof(Header)); public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); } }
			""");

		yield return LeftOut("ViewOfTheUIInACollectionExpression", "readonly Label _title = new() { Text = \"start\" }; readonly VerticalStackLayout _stack = []; public Page() => Content = new VerticalStackLayout { _title, _stack }; void Show() => _stack.Children([new Label(), _title]);");
		yield return LeftOut("ViewOfTheUIInAnArray", "readonly Label _title = new() { Text = \"start\" }; readonly VerticalStackLayout _stack = []; public Page() => Content = new VerticalStackLayout { _title, _stack }; void Show() => _stack.Children(new View[] { _title });");
		yield return LeftOut("ChildrenFromTheMarkupMethodInALayoutThatTheUIFills", "readonly VerticalStackLayout _stack = []; public Page() => Content = _stack.Children(new Button()); void Show() => _stack.Children(new Label());");

		static TestCaseData LeftOut(string name, string members) => new TestCaseData(members).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> EditsOfTheStartValue()
	{
		yield return Edit("Initializer", "readonly Label _label = new() { Text = \"start\" }; public Page() => Content = _label;", "\"start\"", "\"edited\"");
		yield return Edit("NewStartValue", "readonly Label _label = new(); public Page() { Content = _label; }", "Content = _label;", "_label.Text = \"a\"; Content = _label;");
		yield return Edit("FluentCall", "Label _label; public Page() => Content = new Label().Text(\"start\").Row(1).Assign(out _label);", "\"start\"", "\"edited\"");
		yield return Edit("ViewThatAMethodOfTheAppReturns", "readonly Label _label = new(); public Page() { var picked = AppExtensions.Pick(_label); picked.Text = \"a\"; Content = _label; }", "\"a\"", "\"b\"");
		yield return Edit("ExtensionMethodOfTheApp", "Label _label; public Page() => Content = _label = new Label().Themed(\"dark\");", "\"dark\"", "\"light\"");
		yield return Edit("Invoke", "Label _label; public Page() => Content = _label = new Label().Invoke(label => label.Text = \"start\");", "\"start\"", "\"edited\"");
		yield return Edit("FormattedTextThatReplacesTheText", "readonly Label _label = new() { Text = \"start\" }; public Page() => Content = _label;", "{ Text = \"start\" }", "{ Text = \"start\", FormattedText = \"edited\" }");
		yield return Edit("Constant", "const string start = \"start\"; readonly Label _label = new() { Text = start }; public Page() => Content = _label;", "\"start\"", "\"edited\"");
		yield return Edit("Local", "Label _label; public Page() { var text = \"a\"; if (Width > 1) { text = \"start\"; } _label = new() { Text = text }; Content = _label; }", "\"start\"", "\"edited\"");
		yield return Edit("Condition", "Label _label = new(); public Page() { if (Width > 1) { _label.Text = \"start\"; } Content = _label; }", "> 1", "> 2");
		yield return Edit("LocalOfAMethodThatCreatesTheView", "Label _label; public Page() => Content = _label = Create(); static Label Create() { var label = new Label(); label.Text = \"start\"; return label; }", "\"start\"", "\"edited\"");
		yield return Edit("GenericMethodThatCreatesTheView", "Label _label; public Page() => Content = _label = Create<Label>(); static T Create<T>() where T : Label, new() => new T { Text = \"start\" };", "\"start\"", "\"edited\"");
		yield return Edit("ArgumentOfAMethodThatCreatesTheView", "Label _label; public Page() => Content = _label = Create(\"start\"); static Label Create(string text) => new() { Text = text };", "\"start\"", "\"edited\"");
		yield return Edit("ArgumentOfAMethodThatSetsTheValue", "Label _label = new(); public Page() { SetText(\"start\"); Content = _label; } void SetText(string text) => _label.Text = text;", "\"start\"", "\"edited\"");
		yield return Edit("DefaultArgument", "Label _label = new(); public Page() => Build(); void Build() { SetText(); Content = _label; } void SetText(string text = \"start\") => _label.Text = text;", "\"start\"", "\"edited\"");
		yield return Edit("LoopOverViews", "Label _label = new(); public Page() { foreach (var label in new[] { _label }) { label.Text = \"start\"; } Content = _label; }", "\"start\"", "\"edited\"");
		yield return Edit("ConstructorOfTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() => Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ArgumentOfTheAppsControl", "readonly Heading _label = new(\"start\"); public Page() => Content = _label; class Heading : Label { public Heading(string text) => Text = text; }", "\"start\"", "\"edited\"");
		yield return Edit("StaticMethodThatGetsTheView", "readonly Label _label = new(); public Page() { Styles.Apply(_label); Content = _label; } static class Styles { public static void Apply(Label label) => label.Text = \"start\"; }", "\"start\"", "\"edited\"");
		// What decides whether the code runs
		yield return Edit("ConditionOfAReturn", "Label _label; public Page() => Build(); void Build() { Content = _label = new(); if (Width > 1) { return; } _label.Text = \"start\"; }", "> 1", "> 2");
		yield return Edit("ConditionInASwitch", "Label _label = new(); public Page() { switch (Title) { case \"a\" when Width > 1: _label.Text = \"start\"; break; } Content = _label; }", "> 1", "> 2");
		yield return Edit("ValueOfASwitch", "Label _label = new(); public Page() { switch (Title) { case \"a\": _label.Text = \"start\"; break; } Content = _label; }", "switch (Title)", "switch (ClassId)");
		yield return Edit("ConditionOfACaller", "Label _label = new(); public Page() { if (Width > 1) { SetText(); } Content = _label; } void SetText() => _label.Text = \"start\";", "> 1", "> 2");
		yield return Edit("ConditionInTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() { if (Width > 1) { SetText(); } } void SetText() => Text = \"start\"; }", "> 1", "> 2");
		yield return Edit("Loop", "Label _label = new(); public Page() { for (var i = 0; i < 1; i++) { _label.Text += \"start\"; } Content = _label; }", "< 1", "< 2");
		yield return Edit("ConditionInOnAppearing", "Label _label = new(); public Page() => Content = _label; protected override void OnAppearing() { base.OnAppearing(); if (Width > 1) { ShowEmpty(); } } void ShowEmpty() => _label.Text = \"empty\";", "> 1", "> 2");
		yield return Edit("ConditionInOnSizeAllocated", "Label _label = new(); public Page() => Content = _label; protected override void OnSizeAllocated(double width, double height) { base.OnSizeAllocated(width, height); if (width > 1) { _label.Text = \"wide\"; } }", "> 1", "> 2");
		yield return Edit("ConditionBetweenTwoLayouts", "Label _label = new(); public Page() => Content = Width > 1 ? new Grid { _label.Text(\"wide\") } : new VerticalStackLayout { _label.Text(\"tall\") };", "> 1", "> 2");
		yield return Edit("SwitchBetweenLayouts", "Label _label = new(); public Page() => Content = Width switch { > 1 when Height > 3 => new Grid { _label.Text(\"wide\") }, _ => new VerticalStackLayout { _label.Text(\"tall\") } };", "Width switch", "X switch");
		yield return Edit("CaseOfASwitchBetweenLayouts", "Label _label = new(); public Page() => Content = Width switch { > 1 when Height > 3 => new Grid { _label.Text(\"wide\") }, _ => new VerticalStackLayout { _label.Text(\"tall\") } };", "> 1", "> 2");
		yield return Edit("WhenOfASwitchBetweenLayouts", "Label _label = new(); public Page() => Content = Width switch { > 1 when Height > 3 => new Grid { _label.Text(\"wide\") }, _ => new VerticalStackLayout { _label.Text(\"tall\") } };", "> 3", "> 4");
		yield return Edit("ConditionInALoadedHandler", "Label _label = new(); public Page() { _label.Loaded += (_, _) => { if (Width > 1) { _label.Text = \"wide\"; } }; Content = _label; }", "> 1", "> 2");

		// What the UI code does to the object that has the value
		yield return Edit("StyleWithAKey", "Label _label; public Page() => Build(); void Build() { Resources[\"Title\"] = new Style<Label>((Label.TextProperty, \"start\")).MauiStyle; Content = _label = new() { Style = (Style)Resources[\"Title\"] }; }", "\"start\"", "\"edited\"");
		yield return Edit("StyleForEveryLabel", "Label _label; public Page() => Build(); void Build() { Resources = new() { new Style<Label>((Label.TextProperty, \"start\")).MauiStyle }; Content = _label = new(); }", "\"start\"", "\"edited\"");
		yield return Edit("SetterThatIsAddedLater", "Label _label; public Page() { var style = new Style(typeof(Label)); style.Setters.Add(Label.TextProperty, \"start\"); Content = _label = new() { Style = style }; }", "\"start\"", "\"edited\"");
		yield return Edit("SpanThatIsAddedLater", "Label _label = new() { FormattedText = new() }; public Page() { _label.FormattedText.Spans.Add(new Span { Text = \"start\" }); Content = _label; }", "\"start\"", "\"edited\"");
		yield return Edit("ListThatIsFilledLater", "Label _label; public Page() { var words = new List<string>(); words.Add(\"start\"); Content = _label = new() { Text = string.Join(\" \", words) }; }", "\"start\"", "\"edited\"");
		yield return Edit("ListThatAnotherClassFills", "Label _label; public Page() => Build(); void Build() { var words = new List<string>(); Theme.AddWords(words); Content = _label = new() { Text = string.Join(\" \", words) }; }", "words.Add(\"word\")", "words.Add(\"edited\")");
		yield return Edit("SeveralArguments", "Label _label; public Page() => Content = _label = Create(\"a\", \"start\"); static Label Create(params string[] words) => new() { Text = string.Join(\" \", words) };", "\"start\"", "\"edited\"");
		yield return Edit("PropertyThatSetsTheValue", "Label _label = new(); string Caption { set => _label.Text = value; } public Page() { Caption = \"start\"; Content = _label; }", "\"start\"", "\"edited\"");

		yield return Edit("ConditionOfAPropertyThatSetsTheValue", "Label _label = new(); bool IsWide { set => _label.Text = \"start\"; } public Page() => Build(); void Build() { if (Width > 1) { IsWide = true; } Content = _label; }", "> 1", "> 2");

		yield return Edit("NamedArguments", "Label _label; public Page() => Content = _label = Create(text: \"start\", size: 2); static Label Create(double size, string text) => new() { Text = text, FontSize = size };", "\"start\"", "\"edited\"");

		// How the view gets into its member
		yield return Edit("Conditional", "Label _label; public Page() => Content = _label = Width > 1 ? new Label() : new Label { Text = \"start\" };", "\"start\"", "\"edited\"");
		yield return Edit("NullCoalescing", "Label? _shared = new(); Label _label; public Page() => Content = _label = _shared ?? new Label { Text = \"start\" };", "\"start\"", "\"edited\"");
		yield return Edit("BaseClassOfTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Title : Label { public Title() => Text = \"start\"; } class Heading : Title;", "\"start\"", "\"edited\"");
		yield return Edit("OtherConstructorOfTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() : this(\"start\") { } Heading(string text) => Text = text; }", "\"start\"", "\"edited\"");
		yield return Edit("BaseConstructorOfTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading() : TextLabel(\"start\"); class TextLabel : Label { public TextLabel(string text) => Text = text; }", "\"start\"", "\"edited\"");
		yield return Edit("ConstructorOfAClassOfTheApp", "readonly Label _label = new() { Text = new Greeting().Text }; public Page() => Content = _label; class Greeting { public Greeting() => Text = \"start\"; public string Text { get; } }", "\"start\"", "\"edited\"");
		yield return Edit("ThisInTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() => this.Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("CallInTheAppsControl", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() => this.Text(\"start\"); }", "\"start\"", "\"edited\"");

		// Code that gets the view, or a layout with the view
		yield return Edit("Tuple", "readonly Label _label = new(), _other = new(); public Page() { (_label.Text, _other.Text) = (\"start\", \"b\"); Content = new VerticalStackLayout { _label, _other }; }", "\"start\"", "\"edited\"");
		yield return Edit("InvokeWithAMethod", "Label _label; public Page() => Content = _label = new Label().Invoke(SetUp); static void SetUp(Label label) => label.Text = \"start\";", "\"start\"", "\"edited\"");
		yield return Edit("InvokeWithAMethodOfAnotherClass", "Label _label; public Page() => Content = _label = new Label().Invoke(Theme.Apply);", "\"theme\"", "\"edited\"");
		yield return Edit("LambdaForAMethodOfTheApp", "Label _label; public Page() => Content = _label = new Label().When(true, label => label.Text = \"start\");", "\"start\"", "\"edited\"");
		yield return Edit("LambdaThatReturnsTheValue", "Label _label; public Page() => Content = _label = new Label().Titled(() => \"start\");", "\"start\"", "\"edited\"");
		yield return Edit("LambdaInALocal", "readonly Label _label = new(); public Page() => Build(); void Build() { Action setText = () => _label.Text = \"start\"; setText(); Content = _label; }", "\"start\"", "\"edited\"");
		yield return Edit("MethodOnTheMainThread", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; MainThread.BeginInvokeOnMainThread(SetText); } void SetText() => _label.Text = \"start\";", "\"start\"", "\"edited\"");
		yield return Edit("LambdaOnTheMainThread", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; MainThread.BeginInvokeOnMainThread(() => _label.Text = \"start\"); }", "\"start\"", "\"edited\"");
		yield return Edit("ConstructorThatGetsTheView", "readonly Label _label = new(); public Page() => Content = new LabeledRow(\"Name\", _label);", "\"row\"", "\"edited\"");
		yield return Edit("PropertyThatGetsTheView", "readonly Label _label = new(); public Page() => Content = new Panel { Body = _label };", "\"panel\"", "\"edited\"");
		yield return Edit("MethodThatGetsTheLayout", "readonly Label _label = new(); public Page() { var stack = new VerticalStackLayout { _label }; Theme.Apply(stack); Content = stack; }", "\"theme\"", "\"edited\"");
		yield return Edit("MethodThatGetsTheContent", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = new VerticalStackLayout { _label }; Theme.Apply(Content); }", "\"theme\"", "\"edited\"");
		yield return Edit("MethodThatGetsThePage", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; Theme.ApplyTo(this); }", "\"page\"", "\"edited\"");
		yield return Edit("StyleOfTheView", "Label _label = new() { Style = new Style<Label>((Label.TextProperty, \"start\")) }; public Page() => Content = _label;", "\"start\"", "\"edited\"");
		yield return Edit("StyleClassOfTheView", "Label _label = new() { StyleClass = [\"start\"] }; public Page() => Content = _label;", "\"start\"", "\"edited\"");
		yield return Edit("TriggerOfTheView", "Label _label = new() { Triggers = { new DataTrigger(typeof(Label)) { Value = \"start\" } } }; public Page() => Content = _label;", "\"start\"", "\"edited\"");
		yield return Edit("BehaviorOfTheView", "Label _label = new() { Behaviors = { new Greeter() } }; public Page() => Content = _label; class Greeter : Behavior<Label> { protected override void OnAttachedTo(Label label) => label.Text = \"start\"; }", "\"start\"", "\"edited\"");

		yield return Edit("ViewThatTheAppFindsOnThePage", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; Views.GetTitle(this).Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewThatTheAppFindsOnThePageInALocal", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; var title = Views.GetTitle(this); title.Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewThatAnExtensionMethodFindsOnThePage", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = new VerticalStackLayout { _label }; this.GetFirstLabel().Text(\"start\"); }", "\"start\"", "\"edited\"");
		yield return Edit("ViewThatTheAppFindsOnThePageAndChanges", "readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; Views.ToTitle(Views.GetTitle(this)).Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewInAListOfThePage", "readonly List<Label> _labels = []; readonly Label _label = new(); public Page() => Build(); void Build() { Content = _label; _labels.Add(_label); Views.ToTitle(_labels[0]).Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewThatTheAppFindsByName", "Label _label; public Page() => Build(); void Build() { Content = new VerticalStackLayout { new Label().Register(\"title\").Assign(out _label) }; Views.Find(\"title\").Text = \"start\"; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewInAParameterOfThePage", "readonly Label _label = new(); public Page() => Build(); void Build() { var rows = new VerticalStackLayout { _label }; SetUp(rows); Content = rows; } static void SetUp(Layout layout) => Theme.Apply(layout);", "\"theme\"", "\"edited\"");
		yield return Edit("ViewOfAControlInAParameterOfThePage", "readonly Label _label = new(); public Page() => Content = SetUp(new LabeledRow(\"Name\", _label)); static LabeledRow SetUp(LabeledRow row) { row.GetValueLabel().Text = \"start\"; return row; }", "\"start\"", "\"edited\"");
		yield return Edit("ViewInAnInvokedLambda", "readonly Label _label = new(); public Page() => Content = new VerticalStackLayout { _label }.Invoke(layout => Theme.Apply(layout));", "\"theme\"", "\"edited\"");
		// The first brace closes Page, so that the next class can have a base class of the app
		yield return Edit("ViewThatTheBaseClassCreatesInItsBuildMethod", "} [RebuildOnHotReload] partial class PageOfTheApp : PageWithBody { public PageOfTheApp() => Build(); protected override View CreateBody() => new Label();", "\"theme\"", "\"edited\"");
		yield return Edit("ViewInALayoutOfTheBaseClass", "} [RebuildOnHotReload] partial class PageOfTheApp : PageWithHeader { public PageOfTheApp() => Build(); void Build() { var header = CreateHeader(); Theme.Apply(header); Content = header; }", "\"theme\"", "\"edited\"");
		yield return Edit("PropertyOfAnInterface", "public interface ITexts { string Title { get; } } public class Texts : ITexts { public string Title => \" start \"; } readonly ITexts _texts; readonly Label _label; public Page(ITexts texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("PropertyOfAnAbstractClass", "public abstract class Texts { public abstract string Title { get; } } public class English : Texts { public override string Title => \" start \"; } readonly Texts _texts; readonly Label _label; public Page(Texts texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("ExplicitPropertyOfAnInterface", "public interface ITexts { string Title { get; } } public class Texts : ITexts { string ITexts.Title => \" start \"; } readonly ITexts _texts; readonly Label _label; public Page(ITexts texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("PropertyOfAnInterfaceThatABaseClassHas", "public interface ITexts { string Title { get; } } public class TextsBase { public string Title => \" start \"; } public class Texts : TextsBase, ITexts; readonly ITexts _texts; readonly Label _label; public Page(ITexts texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("PropertyThatAClassOverridesAgain", "public abstract class Texts<T> { public abstract string Title { get; } } public class English : Texts<int> { public override string Title => \"a\"; } public class American : English { public override string Title => \" start \"; } readonly Texts<int> _texts; readonly Label _label; public Page(Texts<int> texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("PropertyThatARecordOverridesWithItsParameter", "public abstract record Texts { public abstract string Title { get; init; } } public record English(string Title = \" start \") : Texts; readonly Texts _texts; readonly Label _label; public Page(Texts texts) { _texts = texts; _label = new() { Text = _texts.Title }; Content = _label; }", " start ", " edited ");
		yield return Edit("MethodOfAnInterface", "public interface IStyles { void Apply(Label label); } public class Styles : IStyles { public void Apply(Label label) => label.Text = \" start \"; } readonly IStyles _styles; readonly Label _label = new(); public Page(IStyles styles) { _styles = styles; _styles.Apply(_label); Content = _label; }", " start ", " edited ");
		yield return Edit("VirtualPropertyThatADerivedPageOverrides", "protected readonly Label _label = new(); protected virtual string Header => \"a\"; public Page() { _label.Text = Header; Content = _label; } void Show2() => _label.Text = \"b\"; } class DetailsPage : Page { protected override string Header => \" start \";", " start ", " edited ");
		yield return Edit("OutVariable", "static readonly Dictionary<string, string> texts = []; readonly Label _label = new(); public Page() { texts.TryGetValue(\" start \", out var text); _label.Text = text; Content = _label; }", " start ", " edited ");
		yield return Edit("DeconstructedLocal", "readonly Label _label = new(); public Page() { var (title, hint) = (\" start \", \"b\"); _label.Text = title; _label.AutomationId = hint; Content = _label; }", " start ", " edited ");
		yield return Edit("ControlThatGivesItselfToAMethodOfTheApp", "readonly Heading _label = new(); public Page() => Content = _label; class Heading : Label { public Heading() => Styles.Apply(this, \" start \"); } static class Styles { public static void Apply(Label label, string text) => label.Text = text; }", " start ", " edited ");
		yield return Edit("PlainSetterOfTheAppsControl", "readonly Tag _label = new() { Kind = \" start \" }; public Page() => Content = _label; class Tag : Label { public string Kind { set => Text = value; } }", " start ", " edited ");
		yield return Edit("CallbackOfTheAppsControl", "readonly Tag _label = new() { Kind = \"a\" }; public Page() => Content = _label; class Tag : Label { public static readonly BindableProperty KindProperty = BindableProperty.Create(nameof(Kind), typeof(string), typeof(Tag), null, propertyChanged: (tag, _, kind) => ((Tag)tag).Text = $\" start {kind}\"); public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); } }", " start ", " edited ");
		yield return Edit("CallbackThatReachesTheAppsControlBehindANullConditional", "readonly Tag _label = new() { Kind = \"a\" }; public Page() => Content = _label; class Tag : Label { public static readonly BindableProperty KindProperty = BindableProperty.Create(nameof(Kind), typeof(string), typeof(Tag), null, propertyChanged: (tag, _, kind) => (tag as Tag)?.Text = $\" start {kind}\"); public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); } }", " start ", " edited ");
		yield return Edit("CallbackWithAFluentCallOnTheAppsControl", "readonly Tag _label = new() { Kind = \"a\" }; public Page() => Content = _label; class Tag : Label { public static readonly BindableProperty KindProperty = BindableProperty.Create(nameof(Kind), typeof(string), typeof(Tag), null, propertyChanged: (tag, _, kind) => ((Tag)tag).Text($\" start {kind}\")); public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); } }", " start ", " edited ");
		yield return Edit("CallbackOfTheAppsBaseControl", "readonly LargeTag _label = new() { Kind = \"a\" }; public Page() => Content = _label; class LargeTag : Tag; class Tag : Label { public static readonly BindableProperty KindProperty = BindableProperty.Create(nameof(Kind), typeof(string), typeof(Tag), null, propertyChanged: (tag, _, kind) => ((Tag)tag).Text = $\" start {kind}\"); public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); } }", " start ", " edited ");
		yield return Edit("FluentCallBehindANullConditional", "Label? _label; public Page() => Build(); void Build() { _label = new(); _label?.Text(\"start\"); Content = _label; }", "\"start\"", "\"edited\"");
		yield return Edit("MethodOfTheAppBehindANullConditional", "Label? _label; public Page() => Build(); void Build() { _label = new(); _label?.Themed(\"dark\"); Content = _label; }", "\"dark\"", "\"light\"");
		yield return Edit("StartValueSetBehindANullConditional", "Label? _label; public Page() => Build(); void Build() { _label = new(); _label?.Text = \"start\"; Content = _label; }", "\"start\"", "\"edited\"");

		static TestCaseData Edit(string name, string members, string oldCode, string newCode) =>
			new TestCaseData($"{members} void Show() => _label.Text = \"other\";", oldCode, newCode).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> EditsOfAnAttachedStartValue()
	{
		const string label = "readonly Label _label = new();";
		const string showOnALabel = "_label.Row(3).Column(3).RowSpan(3).ColumnSpan(3).LayoutBounds(3, 3).LayoutFlags(AbsoluteLayoutFlags.All).Grow(3).Shrink(3).Order(3).Basis(3).AlignSelf(FlexAlignSelf.End);";

		// The names of arguments
		yield return InGrid("ColumnInsteadOfRow", "var grid = new Grid(); grid.Add(_label, row: 1); Content = grid;", "row: 1", "column: 1", "Row");
		yield return InLayout("BoundsWithNames", "_label.LayoutBounds(x: 1, y: 2); Content = _label;", "x: 1, y: 2", "y: 1, x: 2", "LayoutBounds");

		// Rows and columns
		yield return InGrid("Row", "_label.Row(1); Content = _label;", "Row(1)", "Row(2)", "Row");
		yield return InGrid("RowName", "_label.Row(Line.Title); Content = _label;", "Row(Line.Title)", "Row(Line.Body)", "Row");
		yield return InGrid("RowAndSpan", "_label.Row(0, 2); Content = _label;", "Row(0, 2)", "Row(0, 4)", "RowSpan");
		yield return InGrid("FirstAndLastRowName", "_label.Row(Line.Title, Line.Body); Content = _label;", "Line.Title, Line.Body", "Line.Title, Line.Footer", "RowSpan");
		yield return InGrid("Column", "_label.Column(1); Content = _label;", "Column(1)", "Column(2)", "Column");
		yield return InGrid("ColumnAndSpan", "_label.Column(0, 2); Content = _label;", "Column(0, 2)", "Column(0, 4)", "ColumnSpan");
		yield return InGrid("FirstAndLastColumnName", "_label.Column(Line.Title, Line.Body); Content = _label;", "Line.Title, Line.Body", "Line.Title, Line.Footer", "ColumnSpan");
		yield return InGrid("RowSpan", "_label.RowSpan(1); Content = _label;", "RowSpan(1)", "RowSpan(2)", "RowSpan");
		yield return InGrid("ColumnSpan", "_label.ColumnSpan(1); Content = _label;", "ColumnSpan(1)", "ColumnSpan(2)", "ColumnSpan");
		yield return InGrid("SetRow", "Grid.SetRow(_label, 1); Content = _label;", "_label, 1", "_label, 2", "Row");
		yield return InGrid("SetColumn", "Grid.SetColumn(_label, 1); Content = _label;", "_label, 1", "_label, 2", "Column");
		yield return InGrid("SetRowSpan", "Grid.SetRowSpan(_label, 1); Content = _label;", "_label, 1", "_label, 2", "RowSpan");
		yield return InGrid("SetColumnSpan", "Grid.SetColumnSpan(_label, 1); Content = _label;", "_label, 1", "_label, 2", "ColumnSpan");
		yield return InGrid("NamedArguments", "Grid.SetRow(value: 1, bindable: _label); Content = _label;", "value: 1", "value: 2", "Row");
		yield return InGrid("SetterOfTheGrid", "var grid = new Grid(); grid.SetRow(_label, 1); Content = grid;", "_label, 1", "_label, 2", "Row");
		yield return InGrid("SetValue", "_label.SetValue(Grid.RowProperty, 1); Content = _label;", "RowProperty, 1", "RowProperty, 2", "Row");
		yield return InGrid("AddInAColumn", "var grid = new Grid(); grid.Add(_label, 1); Content = grid;", "_label, 1", "_label, 2", "Column");
		yield return InGrid("AddInARow", "var grid = new Grid(); grid.Add(_label, 0, 1); Content = grid;", "_label, 0, 1", "_label, 0, 2", "Row");
		yield return InGrid("AddThatGetsAColumn", "var grid = new Grid(); grid.Add(_label); Content = grid;", "Add(_label)", "Add(_label, 1)", "Column");
		yield return InGrid("AddBetweenEdges", "var grid = new Grid(); grid.Add(_label, 0, 1, 0, 1); Content = grid;", "0, 1, 0, 1", "0, 1, 0, 2", "RowSpan");
		yield return InGrid("AddWithSpan", "var grid = new Grid(); grid.AddWithSpan(_label, 0, 0, 1, 2); Content = grid;", "0, 0, 1, 2", "0, 0, 1, 3", "ColumnSpan");
		yield return InGrid("CollectionInitializer", "Content = new Grid { { _label, 0, 1 } };", "_label, 0, 1", "_label, 0, 2", "Row");
		yield return InGrid("AddOfTheAppInACollectionInitializer", "Content = new Grid { { _label, Spot.Top } };", "Spot.Top", "Spot.Bottom", "Row");
		yield return InGrid("MethodOfThePage", "Place(_label, 1); Content = _label;", "_label, 1", "_label, 2", "Row");
		yield return InGrid("MethodOfAnotherClass", "var grid = new Grid(); Spots.Place(grid, _label, 1); Content = grid;", "_label, 1", "_label, 2", "Column");
		yield return InGrid("ExtensionOfTheApp", "_label.AtRow(1); Content = _label;", "AtRow(1)", "AtRow(2)", "Row");
		yield return InGrid("Invoke", "_label.Invoke(label => Grid.SetRow(label, 1)); Content = _label;", "label, 1", "label, 2", "Row");
		yield return Form("ControlOfTheApp", "Footer _label = new(); class Footer : Label { public Footer() => Grid.SetRow(this, 1); }", "Content = _label;", showOnALabel, "this, 1", "this, 2", "_label.Row");
		yield return Form("CallbackOfTheAppsControl", "Tag _label = new() { Kind = 1 }; class Tag : Label { public static readonly BindableProperty KindProperty = BindableProperty.Create(\"Kind\", typeof(int), typeof(Tag), 0, propertyChanged: static (bindable, _, _) => Grid.SetRow((Tag)bindable, 1)); public int Kind { set => SetValue(KindProperty, value); } }", "Content = _label;", showOnALabel, "bindable, 1", "bindable, 2", "_label.Row");

		// AbsoluteLayout
		yield return InLayout("BoundsAtAPosition", "_label.LayoutBounds(1, 1); Content = _label;", "(1, 1)", "(1, 2)", "LayoutBounds");
		yield return InLayout("BoundsAtAPoint", "_label.LayoutBounds(new Point(1, 1)); Content = _label;", "(1, 1)", "(1, 2)", "LayoutBounds");
		yield return InLayout("BoundsFromARect", "_label.LayoutBounds(new Rect(1, 1, 1, 1)); Content = _label;", "(1, 1, 1, 1)", "(1, 1, 1, 2)", "LayoutBounds");
		yield return InLayout("BoundsFromAPointAndASize", "_label.LayoutBounds(new Point(1, 1), new Size(2, 2)); Content = _label;", "Size(2, 2)", "Size(2, 3)", "LayoutBounds");
		yield return InLayout("BoundsFromAPositionAndASize", "_label.LayoutBounds(1, 1, new Size(2, 2)); Content = _label;", "Size(2, 2)", "Size(2, 3)", "LayoutBounds");
		yield return InLayout("BoundsFromAPointWidthAndHeight", "_label.LayoutBounds(new Point(1, 1), 2, 2); Content = _label;", "2, 2)", "2, 3)", "LayoutBounds");
		yield return InLayout("BoundsFromFourNumbers", "_label.LayoutBounds(1, 1, 2, 2); Content = _label;", "2, 2)", "2, 3)", "LayoutBounds");
		yield return InLayout("SetLayoutBounds", "AbsoluteLayout.SetLayoutBounds(_label, new Rect(1, 1, 1, 1)); Content = _label;", "(1, 1, 1, 1)", "(1, 1, 1, 2)", "LayoutBounds");
		yield return InLayout("SetterOfTheAbsoluteLayout", "var layout = new AbsoluteLayout(); layout.SetLayoutBounds(_label, new Rect(1, 1, 1, 1)); Content = layout;", "(1, 1, 1, 1)", "(1, 1, 1, 2)", "LayoutBounds");
		yield return InLayout("Flag", "_label.LayoutFlags(AbsoluteLayoutFlags.XProportional); Content = _label;", "XProportional", "YProportional", "LayoutFlags");
		yield return InLayout("Flags", "_label.LayoutFlags(AbsoluteLayoutFlags.XProportional, AbsoluteLayoutFlags.YProportional); Content = _label;", "YProportional)", "WidthProportional)", "LayoutFlags");
		yield return InLayout("ClearLayoutFlags", "_label.LayoutFlags(AbsoluteLayoutFlags.XProportional).ClearLayoutFlags(); Content = _label;", ".ClearLayoutFlags()", "", "LayoutFlags");
		yield return InLayout("SetLayoutFlags", "AbsoluteLayout.SetLayoutFlags(_label, AbsoluteLayoutFlags.XProportional); Content = _label;", "XProportional", "YProportional", "LayoutFlags");

		// FlexLayout
		yield return InLayout("Grow", "_label.Grow(1); Content = _label;", "Grow(1)", "Grow(2)", "Grow");
		yield return InLayout("Shrink", "_label.Shrink(1); Content = _label;", "Shrink(1)", "Shrink(2)", "Shrink");
		yield return InLayout("Order", "_label.Order(1); Content = _label;", "Order(1)", "Order(2)", "Order");
		yield return InLayout("AlignSelf", "_label.AlignSelf(FlexAlignSelf.Start); Content = _label;", "FlexAlignSelf.Start", "FlexAlignSelf.Center", "AlignSelf");
		yield return InLayout("Basis", "_label.Basis(new FlexBasis(1)); Content = _label;", "FlexBasis(1)", "FlexBasis(2)", "Basis");
		yield return InLayout("RelativeBasis", "_label.Basis(0.5f, true); Content = _label;", "0.5f", "0.6f", "Basis");
		yield return InLayout("BasisPercentage", "_label.BasisPercentage(50); Content = _label;", "Percentage(50)", "Percentage(60)", "Basis");
		yield return InLayout("SetGrow", "FlexLayout.SetGrow(_label, 1); Content = _label;", "_label, 1", "_label, 2", "Grow");

		// BindableLayout
		yield return OfItems("ItemsSource", "_stack.ItemsSource(new[] { \"a\" });", "\"a\"", "\"b\"", "ItemsSource");
		yield return OfItems("SetItemsSource", "BindableLayout.SetItemsSource(_stack, new[] { \"a\" });", "\"a\"", "\"b\"", "ItemsSource");
		yield return OfItems("EmptyView", "_stack.EmptyView(\"a\");", "\"a\"", "\"b\"", "EmptyView");
		yield return OfItems("EmptyViewTemplate", "_stack.EmptyViewTemplate(() => new Label { Text = \"a\" });", "\"a\"", "\"b\"", "EmptyViewTemplate");
		yield return OfItems("ItemTemplate", "_stack.ItemTemplate(() => new Label { Text = \"a\" });", "\"a\"", "\"b\"", "ItemTemplate");
		yield return OfItems("ItemTemplateSelector", "_stack.ItemTemplateSelector(new Selector(1));", "Selector(1)", "Selector(2)", "ItemTemplateSelector");

		static TestCaseData InGrid(string name, string build, string oldCode, string newCode, string property) =>
			Form(name, label, build, showOnALabel, oldCode, newCode, $"_label.{property}");

		static TestCaseData InLayout(string name, string build, string oldCode, string newCode, string property) => InGrid(name, build, oldCode, newCode, property);

		static TestCaseData OfItems(string name, string build, string oldCode, string newCode, string property) => Form(
			name,
			"readonly VerticalStackLayout _stack = []; class Selector(int number) : DataTemplateSelector { protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => new(); }",
			$"{build} Content = _stack;",
			"_stack.ItemsSource(new[] { \"x\" }).EmptyView(\"x\").EmptyViewTemplate(() => new Button()).ItemTemplate(() => new Button()).ItemTemplateSelector(new Selector(3));",
			oldCode,
			newCode,
			$"_stack.{property}");

		// The brace after the members of Page closes it, so that the app can have an extension method
		static TestCaseData Form(string name, string fields, string build, string show, string oldCode, string newCode, string keptValue) => new TestCaseData(
			$"{fields} enum Line {{ Title, Body, Footer }} public Page() {{ {build} }} void Show() {{ {show} }} static void Place(View view, int row) => Grid.SetRow(view, row); }} "
				+ "enum Spot { Top, Bottom } static class Spots { public static void Add(this Grid grid, View view, Spot spot) => grid.Add(view, 0, (int)spot); "
				+ "public static void Place(Grid grid, View view, int column) => grid.Add(view, column); public static T AtRow<T>(this T view, int row) where T : View => view.Row(row);",
			oldCode,
			newCode,
			keptValue).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> PagesWithManyCallsOfTheApp()
	{
		yield return Many("OneLocal", static calls => $"Label _label = new(); public Page() => Build(); void Build() {{ var label = new Label(); {calls(static i => $"label = Views.ToTitle(label); label.Margin = {i};")} Content = _label = label; }}");
		yield return Many("ChainOfLocals", static calls => $"Label _label = new(); public Page() => Build(); void Build() {{ var label0 = new Label(); {calls(static i => $"var label{i} = Views.ToTitle(label{i - 1}); label{i}.Margin = {i};")} Content = _label = label12; }}");
		yield return Many("RowMethods", static calls => $"readonly VerticalStackLayout _rows = []; readonly Label _label = new(); public Page() => Build(); void Build() {{ Content = new VerticalStackLayout {{ _label, _rows }}; {calls(static i => $"AddRow(CreateRow{i}());")} }} void AddRow(View row) => _rows.Children.Add(row); {calls(static i => $"Label CreateRow{i}() {{ var label = new Label(); label = Views.ToTitle(label); label.Margin = {i}; return label; }}")}");

		static TestCaseData Many(string name, Func<Func<Func<int, string>, string>, string> getMembers) =>
			new TestCaseData($"{getMembers(static getCall => string.Join(' ', Enumerable.Range(1, 12).Select(getCall)))} void Show() => _label.Text = \"other\";").SetArgDisplayNames(name);
	}

	static string GetName(string startValue) => startValue[..startValue.IndexOf('=', StringComparison.Ordinal)];

	static GeneratedPage Generate(string members, MetadataReference? library = null, Func<string, string>? edit = null)
	{
		var source = $"{usings}[RebuildOnHotReload]\npartial class Page : ContentPage{(members.Contains("IQueryAttributable", StringComparison.Ordinal) ? ", IQueryAttributable" : "")}\n{{\n{members}\n}}\n";
		var app = GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse(edit?.Invoke(source) ?? source, "Page.cs", debugOptions)], library is null ? [] : [library]);
		var (output, result) = GeneratorTestHost.Run(app, debugOptions);
		var generator = result.Results.Single(static generator => generator.Generator.GetGeneratorType() == typeof(RebuildOnHotReloadGenerator));
		Assert.Multiple(() =>
		{
			// The generator catches its own exceptions, and then a page without values looks like one that has none
			foreach (var type in app.GetSymbolsWithName(static _ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>().Where(RebuildAnalysis.HasAttribute))
			{
				Assert.That(() => RebuildAnalysis.Analyze(type, app, CancellationToken.None).Copy?.FindValuesOfOtherCode(), Throws.Nothing);
			}

			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
		});

		var text = generator.GeneratedSources[^1].SourceText.ToString();
		var methods = CSharpSyntaxTree.ParseText(text, debugOptions).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToDictionary(static method => method.Identifier.Text);

		return new(
			text,
			[.. methods["__ListValuesOfOtherCode"].DescendantNodes().OfType<LiteralExpressionSyntax>().Select(static literal => literal.Token.ValueText)],
			methods["__GetStartValues"].DescendantNodes().OfType<LiteralExpressionSyntax>().Single().Token.ValueText);
	}

	sealed record GeneratedPage(string Text, string[] KeptValues, string StartValues);
}