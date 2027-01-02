using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

/// <summary>Which statements of a constructor run again. The classes are short versions of pages in public apps</summary>
[TestFixture]
class RebuildAnalysisTests
{
	const string usings =
		"""
		using System;
		using System.Collections.Generic;
		using System.Collections.ObjectModel;
		using System.ComponentModel;
		using System.Linq;
		using System.Threading;
		using System.Threading.Tasks;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.ApplicationModel;
		using Microsoft.Maui.Controls.PlatformConfiguration;
		using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
		using Microsoft.Maui.Devices;
		using Microsoft.Maui.Dispatching;
		using Microsoft.Maui.Graphics;

		namespace Demo;

		// Inside the namespace, so that Label isn't the one of iOSSpecific
		using Microsoft.Maui.Controls;
		""";

	const string helpers =
		"""
		class Model { public string Search { get; set; } = ""; public Label? StatusLabel { get; set; } public Border? EnginePage { get; set; } public List<View> Views { get; } = []; public Action<string>? ShowStatus { get; set; } public object? Popup { get; set; } public int Count { get; set; } public string Name => ""; public ObservableCollection<string> Items { get; } = []; public event EventHandler? Changed; public void Load() => Changed?.Invoke(this, EventArgs.Empty); public Task<string> GetAsync() => Task.FromResult(""); public void Attach(object item) { } public ICommand? Command { get; set; } }
		interface ILogger { void Log(string text); }
		static class AppExtensions
		{
			public static T Apply<T>(this T view, Action<T> action) where T : View { action(view); return view; }
			public static T OnTapped<T>(this T view, Action<T> action) where T : View { view.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => action(view)) }); return view; }
		}
		""";

	const string basePage = "[RebuildOnHotReload] partial class BasePage<T> : ContentPage { protected Grid Root { get; private set; } = new(); protected new CarouselView Content => (CarouselView)base.Content; protected BasePage() { base.Content = new CarouselView { EmptyView = Root }; } }\n";

	// FluidNav: the override that sets Content returns early unless the screen size changed, so a copy that calls it would never show an edit
	const string fluidView = "public abstract class FluidView : ContentView { public FluidView() { Content = GetView(); OnBreakpointChanged(); } public int Breakpoint => 1; public abstract View GetView(); public virtual void OnBreakpointChanged() { } }";

	const string playlist = """
		[RebuildOnHotReload]
		partial class Page : FluidView
		{
			bool isLargeScreen;
			public override View GetView() => new Label();
			public override void OnBreakpointChanged()
			{
				if (isLargeScreen == Breakpoint >= 3) { return; }
				isLargeScreen = Breakpoint >= 3;
				Content = GetView();
			}
		}
		""";

	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	[TestCaseSource(nameof(CopiedStatements))]
	public void Constructor_RunsTheStatementsAgainThatBuildTheUI(string declarations, string[] expected)
	{
		// Arrange
		var compilation = Compile(declarations);

		// Act
		var result = Analyze(compilation);
		var errors = GetErrorsWithGeneratedCode(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(result), Is.EqualTo(expected), result.Failure?.ToString());
			Assert.That(errors, Is.Empty);
		});
	}

	[TestCaseSource(nameof(ContentMethods))]
	public void ContentMethod_RebuildsLikeTheStatementsThatItStandsFor(string chain, string statements)
	{
		// Arrange
		var chainCompilation = Compile($"[RebuildOnHotReload]\npartial class Page : ContentPage\n{{\n{chain}\n}}");
		var statementsCompilation = Compile($"[RebuildOnHotReload]\npartial class Page : ContentPage\n{{\n{statements}\n}}");

		// Act
		var chainResult = Analyze(chainCompilation);
		var statementsResult = Analyze(statementsCompilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(chainResult).Select(ReplaceContentMethod), Is.EqualTo(GetStatements(statementsResult)));
			Assert.That(chainResult.Copy?.PreviousUI, Is.EqualTo(statementsResult.Copy?.PreviousUI));
			Assert.That(chainResult.Failure?.Reason, Is.EqualTo(statementsResult.Failure?.Reason));
			Assert.That(chainResult.Failure?.Symbols.Select(static symbol => symbol.Name), Is.EqualTo(statementsResult.Failure?.Symbols.Select(static symbol => symbol.Name)));
			Assert.That(GetErrorsWithGeneratedCode(chainCompilation), Is.Empty);
			Assert.That(GetErrorsWithGeneratedCode(statementsCompilation), Is.Empty);
		});

		// this.Content(grid);  Content = grid;
		static string ReplaceContentMethod(string statement) =>
			statement.StartsWith("this.Content(", StringComparison.Ordinal) ? $"Content = {statement["this.Content(".Length..^");".Length]};" : statement;
	}

	// The generated file can't name the type, so the rebuild doesn't remove the style first
	[TestCase("file sealed class Heading : Label;")]
	[TestCase("")]
	public void StyleOfATypeThatTheGeneratedFileCannotName_IsNotRemoved(string targetType)
	{
		// Arrange
		var compilation = Compile($$"""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Build();
				void Build()
				{
					Resources.Add(new Style(typeof(Heading)));
					Content = new Label();
				}
			}
			{{targetType}}
			""");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(GetStatements(result), Is.EqualTo(new[] { "Build();" }), result.Failure?.ToString());
	}

	// .NET MAUI uses the target type as the key, and adding it again throws
	[TestCase("void Build() { Style labels = new(typeof(Label)); Resources.Add(labels); Content = new Label(); }", "", TestName = "ImplicitStyleOfATypedLocal_RemovesItsKeyFirst")]
	[TestCase("void Build() { Resources.Add(CreateLabelStyle()); Content = new Label(); } static Style CreateLabelStyle() { var style = new Style(typeof(Label)); return style; }", "", TestName = "ImplicitStyleOfAMethod_RemovesItsKeyFirst")]
	[TestCase("readonly Style labels = new(typeof(Label)); void Build() { Resources.Add(labels); Content = new Label(); }", "", TestName = "ImplicitStyleOfAField_RemovesItsKeyFirst")]
	[TestCase("static Style Labels { get; } = new(typeof(Label)); void Build() { Resources.Add(Labels); Content = new Label(); }", "", TestName = "ImplicitStyleOfAPropertyWithAnInitializer_RemovesItsKeyFirst")]
	[TestCase("static Style<Label> Labels => new(); void Build() { Resources.Add(Labels); Content = new Label(); }", "", TestName = "ImplicitStyleOfAnExpressionBodiedProperty_RemovesItsKeyFirst")]
	[TestCase("void Build() { Resources.Add(Styles.Labels); Content = new Label(); }", "static class Styles { public static readonly Style Labels = CreateLabels(); static Style CreateLabels() => new Style<Label>().CanCascade(true); }", TestName = "ImplicitStyleOfAnotherClass_RemovesItsKeyFirst")]
	[TestCase("void Build() { Resources.Add(new Style<Label>().ApplyToDerivedTypes(true)); Content = new Label(); }", "", TestName = "ImplicitStyleAfterAMethodOfMarkup_RemovesItsKeyFirst")]
	public void MethodThatAddsAnImplicitStyle_RemovesItsKeyFirst(string members, string otherTypes)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() => Build(); {members} }}\n{otherTypes}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
			Assert.That(GetStatements(result).TakeLast(2), Is.EqualTo(new[] { "this.Resources.Remove(typeof(global::Microsoft.Maui.Controls.Label).FullName);", "Build();" }), result.Failure?.ToString());
		});
	}

	[TestCase("void Build() { Resources.Add(CreateStyle(Width > 0)); Content = new Label(); } static Style CreateStyle(bool isWide) { if (isWide) { return new(typeof(Label)); } return new(typeof(Button)); }", TestName = "StyleOfAMethodWithTwoReturns_IsReported")]
	[TestCase("Style? labels; void Build() { labels ??= new(typeof(Label)); Resources.Add(labels); Content = new Label(); }", TestName = "StyleOfAFieldWithoutAnInitializer_IsReported")]
	[TestCase("void Build() { AddStyle(new Style(typeof(Label))); Content = new Label(); } void AddStyle(Style style) => Resources.Add(style);", TestName = "StyleOfAParameter_IsReported")]
	[TestCase("static Style Labels => Labels; void Build() { Resources.Add(Labels); Content = new Label(); }", TestName = "StyleOfAPropertyThatReturnsItself_IsReported")]
	[TestCase("void Build() { Resources.Add(CreateStyle<Label>()); Content = new Label(); } static Style CreateStyle<T>() => new(typeof(T));", TestName = "StyleOfAMethodWithATypeParameter_IsReported")]
	[TestCase("void Build() { Resources.Add(CreateStyle<Label>()); Content = new Label(); } static Style<T> CreateStyle<T>() where T : BindableObject => new();", TestName = "GenericStyleOfAMethodWithATypeParameter_IsReported")]
	[TestCase("void Build() { Resources.Add(CreateStyle(typeof(Label))); Content = new Label(); } static Style CreateStyle(Type targetType) => new(targetType);", TestName = "StyleOfAMethodWithAType_IsReported")]
	public void MethodThatAddsAStyleWithoutAKnownCreation_IsReported(string members)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() => Build(); {members} }}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
			Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.OtherWork));
			Assert.That(result.Failure?.MessageArguments.Last(), Does.StartWith("Resources.Add("));
		});
	}

	// .NET MAUI gives these no key that is still there, so adding them again doesn't throw
	[TestCase("void Build() { Resources.Clear(); AddStyle(new Style(typeof(Label))); Content = new Label(); } void AddStyle(Style style) => Resources.Add(style);", TestName = "StyleWithoutAKnownCreationAfterClear_IsRebuilt")]
	[TestCase("void Build() { Resources.Add(CreateHeaderStyle()); Content = new Label(); } static Style CreateHeaderStyle() => new(typeof(Label)) { Class = \"Header\" };", TestName = "StyleWithAClassOfAMethod_IsRebuilt")]
	[TestCase("void Build() { Resources.Add(CreateColors()); Content = new Label(); } static ResourceDictionary CreateColors() => new();", TestName = "ResourceDictionaryOfAMethod_IsRebuilt")]
	[TestCase("void Build() { Resources.Add(CreateStyle<Label>()); Content = new Label(); } static Style CreateStyle<T>() => new(typeof(T)) { Class = \"Header\" };", TestName = "StyleWithAClassOfAMethodWithATypeParameter_IsRebuilt")]
	public void MethodThatAddsAResourceThatCanBeAddedAgain_IsRebuilt(string members)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() => Build(); {members} }}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
			Assert.That(GetStatements(result), Is.EqualTo(new[] { "Build();" }), result.Failure?.ToString());
		});
	}

	// The first line that the app runs again would throw, so no edit would ever show
	[TestCase("static string StyleKey => \"Title\"; void Build() { Resources.Add(StyleKey, new Style(typeof(Label))); Content = new Label(); }", true)]
	[TestCase("void Build() { AddStyle(\"Title\"); Content = new Label(); } void AddStyle(string key) => Resources.Add(key, new Style(typeof(Label)));", true)]
	[TestCase("void Build() { foreach (var key in new[] { \"Title\", \"Text\" }) { Resources.Add(key, new Style(typeof(Label))); } Content = new Label(); }", true)]
	[TestCase("static string StyleKey => \"Title\"; void Build() { if (!Resources.ContainsKey(StyleKey)) { Resources.Add(StyleKey, new Style(typeof(Label))); } Content = new Label(); }", false)]
	[TestCase("static string StyleKey => \"Title\"; void Build() { Resources.Clear(); Resources.Add(StyleKey, new Style(typeof(Label))); Content = new Label(); }", false)]
	[TestCase("void Build() { Resources.Clear(); AddStyle(\"Title\"); Content = new Label(); } void AddStyle(string key) => Resources.Add(key, new Style(typeof(Label)));", false)]
	[TestCase("static string StyleKey => \"Title\"; void Build() { Resources.Remove(StyleKey); Resources.Add(StyleKey, new Style(typeof(Label))); Content = new Label(); }", false)]
	[TestCase("static string StyleKey => \"Title\"; void Build() { Resources = new ResourceDictionary(); Resources.Add(StyleKey, new Style(typeof(Label))); Content = new Label(); }", false)]
	[TestCase("static string StyleKey => \"Title\"; void Build() { Resources[StyleKey] = new Style(typeof(Label)); Content = new Label(); }", false)]
	[TestCase("static string StyleKey => \"Title\"; void Build() => Content = new Label { Resources = { { StyleKey, new Style(typeof(Label)) } } }.Invoke(label => label.Resources.Add(StyleKey + \"2\", 1));", false)]
	public void MethodThatAddsAResourceWithAnUnknownKey_IsReportedWhenTheKeyIsStillThere(string members, bool isReported)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() => Build(); {members} }}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
			Assert.That(result.Failure?.Reason, Is.EqualTo(isReported ? RebuildFailureReason.OtherWork : (RebuildFailureReason?)null));
			Assert.That(result.Failure?.MessageArguments.Last(), isReported ? Does.StartWith("Resources.Add(") : Is.Null);
		});
	}

	// The rebuild can't log an exception of an async method, and protects the view model only until the first await
	[TestCase("public Page() => Build(); async void Build() { var text = await LoadAsync(); Content = new Label { Text = text }; }", "await LoadAsync()", TestName = "AsyncMethodThatTheConstructorCalls_IsReported")]
	[TestCase("public Page() { _ = BuildAsync(); } async Task BuildAsync() => Content = new Label { Text = await LoadAsync() };", "await LoadAsync()", TestName = "AsyncMethodWhoseTaskIsDiscarded_IsReported")]
	[TestCase("public Page() => Build(); async void Build() { Content = new Label(); await LoadAsync(); }", "await LoadAsync()", TestName = "AsyncMethodThatSetsContentBeforeItsAwait_IsReported")]
	[TestCase("public Page() => Load(); async void Load() { var text = await LoadAsync(); Build(text); } void Build(string text) => Content = new Label { Text = text };", "await LoadAsync()", TestName = "AsyncMethodThatCallsTheOneThatSetsContent_IsReported")]
	[TestCase("public Page() { Build(); async void Build() { await LoadAsync(); Content = new Label(); } }", "await LoadAsync()", TestName = "AsyncLocalFunction_IsReported")]
	[TestCase("async void Build() { var text = await LoadAsync(); Content = new Label { Text = text }; }", "await LoadAsync()", TestName = "AsyncMethodThatOtherCodeCalls_IsReported")]
	[TestCase("async void Build() { await foreach (var text in LoadAllAsync()) { Content = new Label { Text = text }; } } async IAsyncEnumerable<string> LoadAllAsync() { yield return await LoadAsync(); }", "await foreach (var text in LoadAllAsync()) { Content = new L...", TestName = "AsyncMethodWithALoop_IsReported")]
	[TestCase("public Page() => Build(); void Build() => MainThread.BeginInvokeOnMainThread(async () => { await LoadAsync(); Content = new Label(); });", "await LoadAsync()", TestName = "AsyncLambdaOnTheMainThread_IsReported")]
	[TestCase("public Page() => Build(); void Build() { Content = new ActivityIndicator(); Dispatcher.Dispatch(async () => { await LoadAsync(); Content = new Label(); }); }", "await LoadAsync()", TestName = "AsyncLambdaOfTheDispatcherThatReplacesTheUI_IsReported")]
	[TestCase("void Build() => Dispatcher.DispatchAsync(async () => { await LoadAsync(); Content = new Label(); });", "await LoadAsync()", TestName = "AsyncLambdaInAMethodThatOtherCodeCalls_IsReported")]
	[TestCase("public Page() => Build(); void Build() => Task.Run(async () => { await LoadAsync(); MainThread.BeginInvokeOnMainThread(() => Content = new Label()); });", "await LoadAsync()", TestName = "AsyncLambdaOfATaskThatSetsContentOnTheMainThread_IsReported")]
	[TestCase("public Page() => Build(); void Build() => new Label().Invoke(async label => { await LoadAsync(); Content = label; });", "await LoadAsync()", TestName = "AsyncLambdaThatMarkupInvokes_IsReported")]
	[TestCase("public Page() => Build(); void Build() => Task.Factory.StartNew(async () => { await LoadAsync(); Dispatcher.Dispatch(() => Content = new Label()); });", "await LoadAsync()", TestName = "AsyncLambdaOfATaskFactory_IsReported")]
	[TestCase("public Page() => Build(); void Build() { Dispatcher.Dispatch(Load); async void Load() { await LoadAsync(); Content = new Label(); } }", "await LoadAsync()", TestName = "AsyncLocalFunctionThatTheDispatcherRuns_IsReported")]
	[TestCase("public Page() => Build(); void Build() { Content = new ActivityIndicator(); Dispatcher.Dispatch(Load); } async void Load() { await LoadAsync(); Content = new Label(); }", "await LoadAsync()", TestName = "AsyncMethodThatTheDispatcherRunsToReplaceTheUI_IsReported")]
	[TestCase("public Page() => Build(); void Build() { Content = new ActivityIndicator(); Dispatcher.Dispatch(async () => { await LoadAsync(); Show(); }); } void Show() => Content = new Label();", "await LoadAsync()", TestName = "AsyncLambdaThatCallsTheMethodThatSetsContent_IsReported")]
	[TestCase("public Page() { Content = new ActivityIndicator(); Load(); } void Load() => Dispatcher.Dispatch(async () => { await LoadAsync(); Content = new Label(); });", "await LoadAsync()", TestName = "ConstructorWhoseMethodReplacesTheUIInAnAsyncLambda_IsReported")]
	[TestCase("public Page() { Content = new ActivityIndicator(); Dispatcher.Dispatch(async () => { await LoadAsync(); Content = new Label(); }); }", "await LoadAsync()", TestName = "ConstructorThatReplacesTheUIInAnAsyncLambda_IsReported")]
	[TestCase("public Page() { Content = new Label(); Dispatcher.Dispatch(async () => Title = await LoadAsync()); }", null, TestName = "ConstructorWithAnAsyncLambdaNextToTheUI_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() { Content = new Label(); Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(1), Build); }", null, TestName = "MethodThatTheDispatcherRunsAgain_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() { Content = new Label(); _ = LoadAsync(); }", null, TestName = "MethodThatStartsATask_IsRebuilt")]
	[TestCase("async void Load() { await LoadAsync(); Title = \"a\"; } public Page() { Load(); Content = new Label(); }", null, TestName = "AsyncMethodNextToTheUI_IsNotReported")]
	[TestCase("public Page() => Build(); void Build() { var button = new Button(); button.Clicked += async (_, _) => button.Text = await LoadAsync(); Content = button; }", null, TestName = "AsyncEventHandlerInTheUI_IsRebuilt")]
	[TestCase("void Build() => Content = new Button { Command = new Command(async () => { await LoadAsync(); Content = new Label(); }) };", null, TestName = "AsyncLambdaThatReplacesTheUILater_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() { var button = new Button(); button.Clicked += async (_, _) => { await LoadAsync(); Content = new Label(); }; Content = button; }", null, TestName = "AsyncEventHandlerThatReplacesTheUI_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() => Content = new Button().OnClicked(() => MainThread.BeginInvokeOnMainThread(async () => { await LoadAsync(); Content = new Label(); }));", null, TestName = "EventHandlerThatReplacesTheUIOnTheMainThread_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() { Content = new Label(); MainThread.BeginInvokeOnMainThread(async () => Title = await LoadAsync()); }", null, TestName = "AsyncLambdaOnTheMainThreadNextToTheUI_IsRebuilt")]
	[TestCase("public Page() => Build(); void Build() { Content = new Label(); async void Load() => Title = await LoadAsync(); Loaded += (_, _) => Load(); }", null, TestName = "AsyncLocalFunctionInTheUI_IsRebuilt")]
	[TestCase("readonly Label _label = new(); public Page() => Content = _label; protected override async void OnAppearing() => _label.Text = await LoadAsync();", null, TestName = "AsyncOnAppearing_IsRebuilt")]
	public void PageWithAsyncCode_IsReportedOnlyWhenTheCodeThatSetsContentAwaits(string members, string? reportedCode)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} async Task<string> LoadAsync() {{ await Task.Delay(1); return \"a\"; }} }}");

		// Act
		var result = Analyze(compilation);

		// Assert
		AssertAwaitIsReported(compilation, result, reportedCode);
	}

	[TestCase("async void Build() { var text = await LoadAsync(); Content = new Label { Text = text }; }", "await LoadAsync()", TestName = "AsyncMethodThatABaseConstructorCalls_IsReported")]
	[TestCase("void Build() { Content = new Label(); _ = LoadAsync(); }", null, TestName = "MethodThatABaseConstructorCallsAndThatStartsATask_IsRebuilt")]
	public void PageWhoseBaseConstructorCallsItsMethod_IsReportedOnlyWhenThatIsAsync(string build, string? reportedCode)
	{
		// Arrange
		var compilation = Compile($$"""
			abstract class BasePage : ContentPage { protected BasePage() => Build(); protected abstract void Build(); }
			[RebuildOnHotReload] partial class Page : BasePage { protected override {{build}} async Task<string> LoadAsync() { await Task.Delay(1); return "a"; } }
			""");

		// Act
		var result = Analyze(compilation);

		// Assert
		AssertAwaitIsReported(compilation, result, reportedCode);
	}

	// Emptying the collection would lose what the other code added
	[TestCase("class BaseView : ContentView { protected BaseView() => GestureRecognizers.Add(new PanGestureRecognizer()); }", false)]
	[TestCase("class BaseView : ContentView { protected void AddGesture() => this.Padding(5).TapGesture(static () => { }); }", false)]
	[TestCase("class BaseView : ContentView; class Other { public View View { get; } = new Page().Padding(5).TapGesture(static () => { }); }", false)]
	[TestCase("class BaseView : ContentView; class Other { public View View { get; } = new Page { GestureRecognizers = { new PanGestureRecognizer() } }; }", false)]
	[TestCase("class BaseView : ContentView; class Other { public Other(Page page) => page.GestureRecognizers.Add(new PanGestureRecognizer()); }", false)]
	[TestCase("class BaseView : ContentView; class Other { public View View { get; } = new Page().Padding(5); public View Label { get; } = new Label { GestureRecognizers = { new PanGestureRecognizer() } }.TapGesture(static () => { }); }", true)]
	[TestCase("class BaseView : ContentView; class Derived : Page { void Add() => GestureRecognizers.Add(new PanGestureRecognizer()); }", false)]
	[TestCase("class BaseView : ContentView; class Derived : Page { void Add() => this.TapGesture(static () => { }); }", false)]
	[TestCase("class BaseView : ContentView; class Derived : Page { public Derived() => Loaded += (_, _) => GestureRecognizers.Add(new PanGestureRecognizer()); }", false)]
	[TestCase("class BaseView : ContentView; class Derived : Page { public Derived() => GestureRecognizers.Add(new PanGestureRecognizer()); }", true)]
	[TestCase("class BaseView : ContentView; class Other : ContentView { void Add() => GestureRecognizers.Add(new PanGestureRecognizer()); }", true)]
	public void CollectionThatTheMethodFills_IsEmptiedOnlyWhenNoOtherCodeFillsIt(string otherCode, bool isEmptied)
	{
		// Arrange
		var compilation = Compile($$"""
			{{otherCode}}
			[RebuildOnHotReload]
			partial class Page : BaseView
			{
				public Page() => InitializeComponent();
				void InitializeComponent() { GestureRecognizers.Add(new TapGestureRecognizer()); Content = new Label(); }
			}
			""");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(result), Does.Contain("InitializeComponent();"));
			Assert.That(GetStatements(result), Has.Exactly(isEmptied ? 1 : 0).Contains("GestureRecognizers.RemoveAt(0)"));
		});
	}

	// Some apps give their pages a Content property of their own, which for example adds a toolbar item and puts the view into a layout
	[TestCase("class BasePage : ContentPage { protected new View Content { get => base.Content; set { ToolbarItems.Add(new ToolbarItem()); base.Content = new Grid { value }; } } }", "ToolbarItems", TestName = "ContentPropertyOfABasePage_EmptiesTheCollectionThatItFills")]
	[TestCase("class BasePage : Grid { protected View Content { get => (View)Children[0]; set => Children.Add(value); } }", "Children", TestName = "ContentPropertyOfALayout_EmptiesTheCollectionThatItFills")]
	public void ContentPropertyOfTheApp_EmptiesTheCollectionThatItFills(string basePage, string collection)
	{
		// Arrange
		var compilation = Compile($"{basePage}\n[RebuildOnHotReload] partial class Page : BasePage {{ public Page() => Content = new Label(); }}");

		// Act
		var result = Analyze(compilation);
		var errors = GetErrorsWithGeneratedCode(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(result), Has.Exactly(1).Contains($"this.{collection}.RemoveAt(0)"), result.Failure?.ToString());
			Assert.That(errors, Is.Empty);
		});
	}

	[TestCaseSource(nameof(Failures))]
	public void ConstructorThatCannotRunAgain_GetsItsReasonAtTheCodeThatStopsIt(string declarations, RebuildFailureReason reason, string startOfCode, string[] symbols)
	{
		// Arrange
		var compilation = Compile(declarations);

		// Act
		var result = Analyze(compilation);
		var code = result.Failure?.Location.SourceTree?.ToString()[(result.Failure.Location.SourceSpan.Start)..];

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(result.Failure?.Reason, Is.EqualTo(reason), string.Join("\n", GetStatements(result)));
			Assert.That(code, Does.StartWith(startOfCode));
			Assert.That(result.Failure?.Symbols.Select(static symbol => symbol.Name), Is.EqualTo(symbols));
			Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
		});
	}

	// A source generator doesn't see what the other generators add, but the analyzer does
	[TestCaseSource(nameof(GeneratedMembers))]
	public void MembersFromOtherGenerators_ChangeNothing(string declarations, string generated, RebuildFailureReason? reason)
	{
		// Arrange
		var compilation = Compile(declarations);
		var compilationWithGeneratedMembers = compilation.AddSyntaxTrees(GeneratorTestHost.Parse($"{usings}\n{generated}", "obj/Other.Generator/Demo.Page.g.cs", debugOptions));

		// Act
		var resultOfGenerator = Analyze(compilation);
		var resultOfAnalyzer = Analyze(compilationWithGeneratedMembers);
		var errors = GetErrorsWithGeneratedCode(compilationWithGeneratedMembers);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(resultOfGenerator.Failure?.Reason, Is.EqualTo(reason));
			Assert.That(resultOfAnalyzer.Failure?.Reason, Is.EqualTo(reason));
			Assert.That(GetStatements(resultOfGenerator), reason is null ? Is.Not.Empty : Is.Empty);
			Assert.That(GetStatements(resultOfAnalyzer), Is.EqualTo(GetStatements(resultOfGenerator)));
		});
	}

	[Test]
	public void MethodThatTheConstructorOfTheBasePageCalls_RunsAgain()
	{
		// Arrange
		var compilation = Compile("abstract class BasePage : ContentPage { protected BasePage() => Build(); protected abstract void Build(); }\n[RebuildOnHotReload] partial class Page : BasePage { Label _title = new(); public Page() { Title = \"a\"; _title.Text = Title; } protected override void Build() => Content = _title; void ShowError() => Content = new Label(); }");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(GetStatements(result), Is.EqualTo(new[] { "this._title = new();", "this.Build();", "_title.Text = Title;" }));
	}

	// The analysis runs while the developer types, and a stack overflow ends the IDE's process
	[TestCase("var label = label.Row(1); Content = label;")]
	[TestCase("var first = second.Row(1); var second = first?.Row(2)?.Column(3); Content = first;")]
	[TestCase("Content = new Label().Invoke(label => label = label.Invoke(label));")]
	[TestCase("var text = Title?.Trim()?.ToString()?.Trim(); var button = new Button { Command = new Command<object>(item => { var name = item?.ToString()?.Trim(); }) }; Content = button.Text(text);")]
	[TestCase("Content = Create(); View Create() => Build(); View Build() => Create();")]
	public void CodeThatRefersToItself_EndsTheAnalysis(string statements)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] partial class Page : ContentPage {{ public Page() {{ {statements} }} }}");

		// Act & Assert
		Assert.That(() => Analyze(compilation), Throws.Nothing);
	}

	[Test]
	public void HandWrittenInitializeComponent_IsAMethodLikeAnyOther()
	{
		// Arrange
		var compilation = Compile("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { InitializeComponent(); Title = \"a\"; } }")
			.AddSyntaxTrees(GeneratorTestHost.Parse($"{usings}\npartial class Page {{ void InitializeComponent() => Content = new Label(); }}", "Page.designer.cs", debugOptions));

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(GetStatements(result), Is.EqualTo(new[] { "InitializeComponent();" }));
	}

	[TestCase("public Page() { Content.ItemTemplate = new DataTemplate(); Title = \"a\"; }", "Content.ItemTemplate = new DataTemplate();")]
	[TestCase("public Page() { var label = new Label(); Root.Add(label); }", "var label = new Label();\nRoot.Add(label);")]
	public void PageThatChangesTheContentOfItsBasePage_RebuildsTheBasePageFirst(string constructor, string expected)
	{
		// Arrange
		var compilation = Compile($"{basePage}[RebuildOnHotReload] sealed partial class Page : BasePage<int> {{ {constructor} }}");

		// Act
		var result = Analyze(compilation);
		var (output, run) = GeneratorTestHost.Run(compilation, debugOptions);
		var sources = run.Results.SelectMany(static generator => generator.GeneratedSources).ToDictionary(static source => source.HintName.Split('_')[0], static source => source.SourceText.ToString().ReplaceLineEndings("\n"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(string.Join("\n", GetStatements(result)), Is.EqualTo(expected));
			Assert.That(result.Copy?.BaseClass?.Name, Is.EqualTo("BasePage"));
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(sources["Demo.BasePage"], Does.Match(@"protected void __RebuildContent_Demo_BasePage_T__[0-9a-f]{8}\(\)\n\{\n[^}]*typeof\(global::Demo\.BasePage<T>\)\.GetProperty\("));
			Assert.That(sources["Demo.Page"], Does.Match(@"RebuildContent\(bool shouldRunOnDisappearing, bool shouldRunOnAppearing\)\n\{\n[^}]*this\.__RebuildContent_Demo_BasePage_T__[0-9a-f]{8}\(\);\ndidBaseClassFinish = true;\ntypeof\(global::Demo\.Page\)\.GetProperty\("));
			Assert.That(sources["Demo.Page"], Does.Not.Contain("protected void"));
		});
	}

	// rows.Add(label); in a page in between changes the Content too, so its views are created again
	[TestCaseSource(nameof(PagesBelowAPageThatAddsToTheLayoutOfItsBasePage))]
	public void PageBelowAPageThatAddsToTheLayoutOfItsBasePage_RebuildsEachPageOnTopOfTheOneBelow(string declarations, string[] pagesFromTheBasePage)
	{
		// Arrange
		var compilation = Compile(declarations);

		// Act
		var result = Analyze(compilation);
		var (output, run) = GeneratorTestHost.Run(compilation, debugOptions);
		// A page with a field that is created again has two generated files
		var sources = run.Results.SelectMany(static generator => generator.GeneratedSources)
			.GroupBy(static source => source.HintName.Split('_')[0])
			.ToDictionary(static page => page.Key, static page => string.Concat(page.Select(static source => source.SourceText.ToString())));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Copy?.BaseClass?.Name, Is.EqualTo(pagesFromTheBasePage[^2]));
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			foreach (var (pageBelow, page) in pagesFromTheBasePage.Zip(pagesFromTheBasePage.Skip(1)))
			{
				Assert.That(sources[$"Demo.{page}"], Does.Contain($"this.__RebuildContent_Demo_{pageBelow}_").And.Contain($"Text = \"{page}\""));
			}
		});
	}

	// C# runs the initializers of Page before the constructor of BasePage too
	[Test]
	public void FieldsThatTheBasePageShows_AreCreatedAgainBeforeTheBasePage()
	{
		// Arrange
		var compilation = Compile("""
			[RebuildOnHotReload] abstract partial class BasePage : ContentPage { protected BasePage() => Content = CreateContent(); protected abstract View CreateContent(); }
			[RebuildOnHotReload] sealed partial class Page : BasePage { readonly Label _title = new() { Text = "a" }; protected override View CreateContent() => _title; }
			""");

		// Act
		var result = Analyze(compilation);
		var (output, run) = GeneratorTestHost.Run(compilation, debugOptions);
		var page = run.Results.SelectMany(static generator => generator.GeneratedSources).Single(static source => source.HintName.StartsWith("Demo.Page_", StringComparison.Ordinal)).SourceText.ToString();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(result), Is.EqualTo(new[] { "this._title = new() { Text = \"a\" };" }));
			Assert.That(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(page.IndexOf("GetProperty(\"__HotReloadContent\"", StringComparison.Ordinal), Is.GreaterThan(0).And.LessThan(page.IndexOf("this.__RebuildContent_Demo_BasePage_", StringComparison.Ordinal)));
		});
	}

	// The compiler warns in the developer's file when only the generated code makes the class keep the parameter
	[TestCase("sealed partial class Page(Model model) : ContentPage { readonly Model _model = model; readonly Label _title = new() { Text = model.Name }; void Build() => Content = _title; }", "this._title = new() { Text = this._model.Name };", null)]
	[TestCase("sealed partial class Page(Model model) : ContentPage { public Model Model { get; } = model; readonly Label _title = new() { Text = model.Name }; void Build() => Content = _title; }", "this._title = new() { Text = this.Model.Name };", null)]
	[TestCase("sealed partial class Page(Model model) : ContentPage { protected Model Model { get; private set; } = model; readonly Label _title = new() { Text = model.Name }; void Build() => Content = _title; }", "this._title = new() { Text = this.Model.Name };", null)]
	[TestCase("sealed partial class Page(Model model) : ContentPage { readonly Label _title = new() { Text = model.Name }; void Build() => Content = _title; }", "this._title = new() { Text = model.Name };", null)]
	[TestCase("sealed partial class Page(Model model) : BasePage(model) { readonly Label _title = new() { Text = model.Name }; void Build() => Content = _title; }\nclass BasePage(Model model) : ContentPage { protected Model Model { get; } = model; }", null, "KeepInField")]
	public void ParameterOfAPrimaryConstructor_CausesNoCompilerWarning(string declarations, string? expected, string? reason)
	{
		// Arrange
		var compilation = Compile($"[RebuildOnHotReload] {declarations}");

		// Act
		var result = Analyze(compilation);
		var output = GeneratorTestHost.Run(compilation, debugOptions).Output;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Failure?.Reason.ToString(), Is.EqualTo(reason));
			Assert.That(GetStatements(result), expected is null ? Is.Empty : Does.Contain(expected));
			Assert.That(output.GetDiagnostics().Select(static diagnostic => diagnostic.Id), Has.None.EqualTo("CS9107").And.None.EqualTo("CS9124"));
		});
	}

	[TestCase("[RebuildOnHotReload] class Page : BasePage<int> { public Page() { Title = \"a\"; } void ShowError() => base.Content = new Label(); }", TestName = "PageThatReplacesTheContentLater_InheritsTheRebuild")]
	[TestCase("class MiddlePage : BasePage<int> { } [RebuildOnHotReload] class Page : MiddlePage { }", TestName = "PageBelowAPageWithoutUI_InheritsTheRebuild")]
	[TestCase("[RebuildOnHotReload] partial class MiddlePage : BasePage<int> { public MiddlePage() => Root.Add(new Label()); } [RebuildOnHotReload] partial class Page : MiddlePage { }", TestName = "PageBelowAPageThatAddsToTheLayoutOfItsBasePage_InheritsTheRebuild")]
	public void PageThatAddsNothingToTheContent_InheritsTheRebuild(string declarations)
	{
		// Act
		var result = Analyze(Compile($"{basePage}{declarations}"));

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	[TestCase("class BasePage : ContentPage { public BasePage() => Content = new Grid(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => ((Grid)Content).Add(new Label()); }", "BasePage")]
	[TestCase("class BasePage : ContentPage { public BasePage() => Content = new Grid(); }\n[RebuildOnHotReload] class Page : BasePage { }", "BasePage")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Grid(); }\nclass MiddlePage : BasePage { public MiddlePage() => Content.Scale = 2; }\n[RebuildOnHotReload] partial class Page : MiddlePage { public Page() => Content.Scale = 3; }", "MiddlePage")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { protected VerticalStackLayout rows = new(); public BasePage() => Content = rows; }\nclass MiddlePage : BasePage { public MiddlePage() => rows.Add(new Label()); }\n[RebuildOnHotReload] partial class Page : MiddlePage { public Page() => rows.Add(new Label()); }", "MiddlePage")]
	public void PageWhoseBasePageHasNoAttribute_NamesTheBasePage(string declarations, string baseClass)
	{
		// Act
		var result = Analyze(Compile(declarations));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.BaseClassWithoutAttribute));
			Assert.That(result.Failure?.MessageArguments, Is.EqualTo(new[] { "Page", baseClass }));
			Assert.That(result.Failure?.BaseClass?.Name, Is.EqualTo(baseClass));
		});
	}

	// The warning on the base page is enough
	[Test]
	public void PageThatChangesTheContentOfAPageWithAWarning_HasNothingToReport()
	{
		// Arrange
		var compilation = Compile("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage(string title) => Content = new Label { Text = title }; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() : base(\"a\") => Content.Scale = 2; }");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Copy, Is.Null);
			Assert.That(result.Failure, Is.Null);
		});
	}

	[Test]
	public void PageThatChangesTheContentOfAPageInAnotherAssembly_CallsItsRebuild()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"{usings}\n{basePage}".Replace("partial class BasePage", "public partial class BasePage", StringComparison.Ordinal), "Library.cs", debugOptions)]);
		using var assembly = new MemoryStream();
		var emitted = GeneratorTestHost.Run(library, debugOptions).Output.Emit(assembly);
		var page = GeneratorTestHost.Parse($"{usings}\n[RebuildOnHotReload] partial class Page : BasePage<string> {{ public Page() => Content.ItemTemplate = new DataTemplate(); }}", "Page.cs", debugOptions);
		var compilation = GeneratorTestHost.CreateCompilation("App", [page], [MetadataReference.CreateFromImage(assembly.ToArray())]);

		// Act
		var result = Analyze(compilation);
		var errors = GetErrorsWithGeneratedCode(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(emitted.Success, Is.True, string.Join("\n", emitted.Diagnostics));
			Assert.That(result.Copy?.BaseClass?.Name, Is.EqualTo("BasePage"));
			Assert.That(errors, Is.Empty);
		});
	}

	// An IDE compiles the projects of a solution together, a build uses the other project's assembly
	[Test]
	public void BasePageOfAnotherProject_IsReadLikeAnAssembly()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"{usings}\npublic class BasePage : ContentPage {{ public BasePage() => Content = new Grid(); }}", "Library.cs", debugOptions)]);
		var page = GeneratorTestHost.Parse($"{usings}\n[RebuildOnHotReload] partial class Page : BasePage {{ public Page() => Content = new Label(); }}", "Page.cs", debugOptions);
		var compilation = GeneratorTestHost.CreateCompilation("App", [page], [library.ToMetadataReference()]);

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(GetStatements(result), Is.EqualTo(new[] { "Content = new Label();" }));
	}

	[Test]
	public void ViewsInAFieldOfAnotherFile_AreCreatedFirstWithTheUsingsOfThatFile()
	{
		// Arrange
		var compilation = Compile("[RebuildOnHotReload] partial class Page : ContentPage { public Page() { var label = _label; Content = label; } }")
			.AddSyntaxTrees(GeneratorTestHost.Parse("using Other = Microsoft.Maui.Controls.Label;\nnamespace Demo;\npartial class Page { readonly Other _label = new Other(); }", "Page.Fields.cs", debugOptions));

		// Act
		var result = Analyze(compilation);
		var errors = GetErrorsWithGeneratedCode(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(GetStatements(result), Is.EqualTo(new[] { "this._label = new Other();", "var label = _label;", "Content = label;" }));
			Assert.That(result.Copy?.Parts.Length, Is.EqualTo(2));
			Assert.That(errors, Is.Empty);
		});
	}

	[Test]
	[SetCulture("tr-TR")]
	public void NamesWithTurkishLetters_StayTheSame()
	{
		// Arrange
		var compilation = Compile("[RebuildOnHotReload] partial class Page : ContentPage { readonly string INFO; public Page(string info) { INFO = info; var init = new List<string>(); init.Add(info); Content = new Label { Text = info + nameof(info), BindingContext = init }; } }");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(GetStatements(result), Is.EqualTo(new[] { "var init = new List<string>();", "init.Add(this.INFO);", "Content = new Label { Text = this.INFO + \"info\", BindingContext = init };" }));
	}

	[Test]
	public void OverrideThatCanReturnBeforeContent_OfABaseViewInThisProject_ReportsTheBaseClass()
	{
		// Arrange
		var compilation = Compile($"{fluidView}\n{playlist}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.BaseClassWithoutAttribute));
	}

	[Test]
	public void OverrideThatCanReturnBeforeContent_OfABaseViewInAnotherAssembly_IsNotRun()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"{usings}\n{fluidView}", "Library.cs", debugOptions)]);
		using var assembly = new MemoryStream();
		var emitted = library.Emit(assembly);
		var page = GeneratorTestHost.Parse($"{usings}\n{playlist}", "Page.cs", debugOptions);
		var compilation = GeneratorTestHost.CreateCompilation("App", [page], [MetadataReference.CreateFromImage(assembly.ToArray())]);

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(emitted.Success, Is.True, string.Join("\n", emitted.Diagnostics));
			Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.NoContent));
		});
	}

	[Test]
	public void MethodThatReplacesTheContentOfABasePageWithoutTheAttribute_IsNotRun()
	{
		// Arrange
		var compilation = Compile("class BasePage : ContentPage { public BasePage() => Content = new Grid(); }\n[RebuildOnHotReload] partial class Page : BasePage { void ShowError() => Content = new Label(); }");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.BaseClassWithoutAttribute));
	}

	static IEnumerable<TestCaseData> PagesBelowAPageThatAddsToTheLayoutOfItsBasePage()
	{
		yield return Pages("ThroughAFieldOfTheBasePage", """
			[RebuildOnHotReload] partial class BasePage : ContentPage { protected VerticalStackLayout rows = new(); public BasePage() => Content = rows; }
			[RebuildOnHotReload] partial class MiddlePage : BasePage { public MiddlePage() => rows.Add(new Label { Text = "MiddlePage" }); }
			[RebuildOnHotReload] partial class Page : MiddlePage { public Page() => rows.Add(new Label { Text = "Page" }); }
			""", "BasePage", "MiddlePage", "Page");
		yield return Pages("ThroughAPropertyOfTheBasePage", """
			[RebuildOnHotReload] partial class BasePage : ContentPage { protected VerticalStackLayout Rows { get; } = new(); public BasePage() => Content = Rows; }
			[RebuildOnHotReload] partial class MiddlePage : BasePage { public MiddlePage() => Rows.Add(new Label { Text = "MiddlePage" }); }
			[RebuildOnHotReload] partial class Page : MiddlePage { public Page() => Rows.Add(new Label { Text = "Page" }); }
			""", "BasePage", "MiddlePage", "Page");
		yield return Pages("FourClasses", """
			[RebuildOnHotReload] partial class BasePage : ContentPage { protected VerticalStackLayout rows = new(); public BasePage() => Content = rows; }
			[RebuildOnHotReload] partial class MiddlePage : BasePage { protected readonly VerticalStackLayout inner = new(); public MiddlePage() { inner.Add(new Label { Text = "MiddlePage" }); rows.Add(inner); } }
			[RebuildOnHotReload] partial class NextPage : MiddlePage { public NextPage() => inner.Add(new Label { Text = "NextPage" }); }
			[RebuildOnHotReload] partial class Page : NextPage { public Page() => inner.Add(new Label { Text = "Page" }); }
			""", "BasePage", "MiddlePage", "NextPage", "Page");
		yield return Pages("ThroughContent", """
			[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new VerticalStackLayout(); }
			[RebuildOnHotReload] partial class MiddlePage : BasePage { public MiddlePage() => ((VerticalStackLayout)Content).Add(new Label { Text = "MiddlePage" }); }
			[RebuildOnHotReload] partial class Page : MiddlePage { public Page() => ((VerticalStackLayout)Content).Add(new Label { Text = "Page" }); }
			""", "BasePage", "MiddlePage", "Page");

		static TestCaseData Pages(string name, string declarations, params string[] pagesFromTheBasePage) =>
			new TestCaseData(declarations, pagesFromTheBasePage).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> CopiedStatements()
	{
		// The declarations of locals
		yield return Copied("LocalsOfTheContent", """
			public Page()
			{
				var text = "a";
				var label = new Label { Text = text };
				var unused = new Button();
				Content = label;
			}
			""", """var text = "a";""", "var label = new Label { Text = text };", "Content = label;");
		yield return Copied("DeconstructedViews", """
			readonly Model model;
			public Page(Model model)
			{
				this.model = model;
				SearchBar bar;
				ScrollView recent;
				(bar, recent) = BuildSearch(model);
				var (list, header) = BuildList();
				Content = new VerticalStackLayout { Children = { bar, recent, header, list } };
			}
			static (SearchBar, ScrollView) BuildSearch(Model model) => (new SearchBar { Text = model.Search }, new ScrollView());
			static (CollectionView, Label) BuildList() => (new(), new());
			""", "SearchBar bar;", "ScrollView recent;", "(bar, recent) = BuildSearch(this.model);", "var (list, header) = BuildList();", "Content = new VerticalStackLayout { Children = { bar, recent, header, list } };");
		yield return Copied("OutVariableOfAnotherStatement", """
			public Page()
			{
				int.TryParse("1", out var count);
				Content = new Label { Text = $"{count}" };
			}
			""", """int.TryParse("1", out var count);""", """Content = new Label { Text = $"{count}" };""");
		yield return Copied("LocalFunctionOfTheContent", """
			public Page()
			{
				Label CreateLabel(string text) => new() { Text = text };
				Content = CreateLabel("a");
			}
			""", """Label CreateLabel(string text) => new() { Text = text };""", """Content = CreateLabel("a");""");
		yield return Copied("LocalFunctionThatFillsALocal", """
			public Page()
			{
				var grid = new Grid();
				AddLabel();
				Content = grid;
				void AddLabel() => grid.Add(new Label());
			}
			""", "var grid = new Grid();", "AddLabel();", "Content = grid;", "void AddLabel() => grid.Add(new Label());");

		// What fills a local
		yield return Copied("GestureWithAHandler", """
			public Page()
			{
				var tap = new TapGestureRecognizer();
				tap.Tapped += OnTapped;
				tap.Tapped += async (_, _) => await Task.Delay(1);
				Content = new Label { GestureRecognizers = { tap } };
			}
			void OnTapped(object? sender, EventArgs args) { }
			""", "var tap = new TapGestureRecognizer();", "tap.Tapped += OnTapped;", "tap.Tapped += async (_, _) => await Task.Delay(1);", "Content = new Label { GestureRecognizers = { tap } };");
		yield return Copied("LoopsAndConditionsThatFillAGrid", """
			public Page()
			{
				var grid = new Grid();
				var slider = new Slider();
				slider.Minimum = 0;
				grid.Children.Add(slider);
				for (var i = 0; i < 3; i++) { grid.Add(new Label(), i); }
				foreach (var name in new[] { "a", "b" }) grid.Add(new Label { Text = name });
				if (Width > 300) { grid.RowSpacing = 5; }
				Title = "Grid";
				Content = grid;
			}
			""", "var grid = new Grid();", "var slider = new Slider();", "slider.Minimum = 0;", "grid.Children.Add(slider);", "for (var i = 0; i < 3; i++) { grid.Add(new Label(), i); }", """foreach (var name in new[] { "a", "b" }) grid.Add(new Label { Text = name });""", "if (Width > 300) { grid.RowSpacing = 5; }", "Content = grid;");
		yield return Copied("CounterThatPlacesViews", """
			public Page()
			{
				var row = 0;
				var grid = new Grid();
				grid.Add(new Label(), 0, row++);
				row++;
				grid.Add(new Label(), 0, row);
				Content = grid;
			}
			""", "var row = 0;", "var grid = new Grid();", "grid.Add(new Label(), 0, row++);", "row++;", "grid.Add(new Label(), 0, row);", "Content = grid;");
		yield return Copied("StyleWithSetters", """
			public Page()
			{
				var style = new Style(typeof(Label));
				style.Setters.Add(Label.FontSizeProperty, 20);
				Resources.Add("Style", style);
				Content = new Label { Style = style };
			}
			""", "var style = new Style(typeof(Label));", "style.Setters.Add(Label.FontSizeProperty, 20);", "Content = new Label { Style = style };");
		yield return Copied("DrawingOfAGraphicsView", """
			readonly Chart _chart = new();
			public Page()
			{
				_chart.Color = Colors.Red;
				Content = new GraphicsView { Drawable = _chart };
			}
			class Chart : IDrawable { public Color? Color { get; set; } public void Draw(ICanvas canvas, RectF area) { } }
			""", "this._chart = new();", "_chart.Color = Colors.Red;", "Content = new GraphicsView { Drawable = _chart };");
		yield return Copied("ListThatOnlyTheContentUses", """
			public Page()
			{
				var items = new List<string>();
				items.Add("a");
				foreach (var name in new[] { "b" }) { items.Add(name); }
				Content = new CollectionView { ItemsSource = items };
			}
			""", "var items = new List<string>();", """items.Add("a");""", """foreach (var name in new[] { "b" }) { items.Add(name); }""", "Content = new CollectionView { ItemsSource = items };");
		yield return Copied("ChangesOfTheFirstChild", """
			public Page()
			{
				var grid = new Grid { new Label() };
				var first = (Label)grid.Children.First();
				first.Text = "a";
				var count = grid.Children.Count();
				Content = grid;
			}
			""", "var grid = new Grid { new Label() };", "var first = (Label)grid.Children.First();", """first.Text = "a";""", "Content = grid;");

		// Changes of Content
		yield return Copied("ChangesOfContent", """
			public Page()
			{
				Content = new Grid();
				Content.Scale = 0;
				Padding = 10;
				if (DeviceInfo.Platform == DevicePlatform.iOS) { var grid = (Grid)Content; grid.Add(new Label()); }
				if (Content is Grid content) { content.RowSpacing = 5; }
			}
			""", "Content = new Grid();", "Content.Scale = 0;", "if (DeviceInfo.Platform == DevicePlatform.iOS) { var grid = (Grid)Content; grid.Add(new Label()); }", "if (Content is Grid content) { content.RowSpacing = 5; }");
		yield return Copied("ContentThatIsSetTwice", """
			public Page()
			{
				Content = new ActivityIndicator();
				Content = new Label();
				Content = null!;
			}
			""", "Content = new ActivityIndicator();", "Content = new Label();");
		yield return Copied("ReturnBeforeTheContent", """
			readonly bool isPhone;
			public Page(bool isPhone)
			{
				this.isPhone = isPhone;
				if (Width > 5) { Content = new Label(); return; }
				if (Width > 4) { return; }
				Content = new Button { IsVisible = isPhone };
			}
			""", "if (Width > 5) { Content = new Label(); return; }", "if (Width > 4) { return; }", "Content = new Button { IsVisible = this.isPhone };");

		// Views and templates in members
		yield return Copied("ViewsInFieldsAndTheirInitializers", """
			readonly Entry _entry = new() { Placeholder = "Name" };
			readonly Label[] _labels = { new(), new() };
			FlexLayout _list;
			readonly Label _unused = new();
			readonly Model _model = new();
			public Page()
			{
				_entry.TextChanged += OnTextChanged;
				_list = new FlexLayout();
				_list.Add(_entry);
				_model.Load();
				Content = new VerticalStackLayout { Children = { _list, _labels[0] } };
			}
			void OnTextChanged(object? sender, EventArgs args) => _unused.Text = "a";
			""", """this._entry = new() { Placeholder = "Name" };""", "this._labels = new Label[] { new(), new() };", "_entry.TextChanged += OnTextChanged;", "_list = new FlexLayout();", "_list.Add(_entry);", "Content = new VerticalStackLayout { Children = { _list, _labels[0] } };");
		yield return Copied("ConstantsInReadonlyFields", """
			readonly double _spacing = 10;
			readonly string _title;
			double _width = 5;
			public Page(string title)
			{
				_title = title;
				Content = new Grid { RowSpacing = _spacing, WidthRequest = _width, AutomationId = _title };
			}
			""", "this._spacing = 10;", "this._width = 5;", "Content = new Grid { RowSpacing = _spacing, WidthRequest = _width, AutomationId = _title };");
		yield return Copied("ValuesThatTheConstructorOrAHandlerChanges", """
			readonly double _spacing = 10;
			int _count = 5;
			public Page()
			{
				if (DeviceInfo.Idiom == DeviceIdiom.Phone)
				{
					_spacing = 5;
				}

				Content = new Grid { RowSpacing = _spacing, AutomationId = $"{_count}" };
			}
			void Add() => _count++;
			""", """Content = new Grid { RowSpacing = _spacing, AutomationId = $"{_count}" };""");
		yield return Copied("ColorsOfStaticMembers", """
			readonly Color _accent = Colors.Red;
			public Color Selected { get; set; } = Colors.Blue;
			public Page() => Content = new Label { TextColor = _accent, BackgroundColor = Selected };
			""", "this._accent = Colors.Red;", "Content = new Label { TextColor = _accent, BackgroundColor = Selected };");
		yield return Copied("ValuesThatADataTemplateReads", """
			readonly Style _titleStyle = new(typeof(Label));
			readonly double _size = 20;
			readonly ToolbarItem _save = new();
			public Page()
			{
				ToolbarItems.Add(_save);
				Content = new VerticalStackLayout { Children = { new CollectionView { ItemTemplate = new DataTemplate(CreateItem) }, new Button().OnClicked(() => _save.IsEnabled = true) } };
			}
			readonly float[] _samples = new float[10];
			void Measure() => _samples[0] = 1;
			View CreateItem() => new Label { Style = _titleStyle, FontSize = _size, Opacity = _samples[0] };
			""", "this._titleStyle = new(typeof(Label));", "this._size = 20;", "Content = new VerticalStackLayout { Children = { new CollectionView { ItemTemplate = new DataTemplate(CreateItem) }, new Button().OnClicked(() => _save.IsEnabled = true) } };");
		yield return Copied("ForEachThatFillsALocal", """
			public Page(Model model)
			{
				List<string> names = ["a"];
				var stack = new VerticalStackLayout();
				names.ForEach(name => stack.Add(new Label { Text = name }));
				Content = stack;
			}
			""", """List<string> names = ["a"];""", "var stack = new VerticalStackLayout();", "names.ForEach(name => stack.Add(new Label { Text = name }));", "Content = stack;");
		yield return Copied("ForEachThatCallsAMethod", """
			readonly VerticalStackLayout _stack = new();
			readonly Model _model = new();
			public Page()
			{
				_model.Items.ToList().ForEach(AddRow);
				_model.Items.ToList().ForEach(_model.Attach);
				Content = _stack;
			}
			void AddRow(string name) => _stack.Add(new Label { Text = name });
			""", "this._stack = new();", "_model.Items.ToList().ForEach(AddRow);", "Content = _stack;");
		yield return Copied("GestureOnAViewThatAPropertyCreatesEachTime", """
			View Header => new Label();
			public Page() => Content = new VerticalStackLayout { Header.TapGesture(() => Title = "a") };
			""", """Content = new VerticalStackLayout { Header.TapGesture(() => Title = "a") };""");
		yield return Copied("ForEachWithAReturnThatDoesNotEndTheConstructor", """
			readonly Model _model = new();
			public Page()
			{
				_model.Items.ToList().ForEach(name => { if (name.Length is 0) { return; } _model.Attach(name); });
				Content = new Label();
			}
			""", "Content = new Label();");
		yield return Copied("DebugOutputAndArgumentChecks", """
			readonly Model _model = new();
			public Page() => Content = CreateContent(_model);
			static View CreateContent(Model model)
			{
				ArgumentNullException.ThrowIfNull(model);
				System.Diagnostics.Debug.WriteLine("building");
				return new Label { Text = model.Name };
			}
			""", "Content = CreateContent(_model);");
		yield return Copied("InitializerThatTheConstructorReplaces", """
			readonly Label _label = new();
			public Page()
			{
				_label = new Label { Text = "a" };
				Content = _label;
			}
			""", """_label = new Label { Text = "a" };""", "Content = _label;");
		yield return Copied("ViewOfTheViewModel", """
			readonly Model vm;
			public Page(Model vm)
			{
				this.vm = vm;
				vm.EnginePage = new Border();
				vm.Popup = this;
				vm.Search = "a";
				Content = new Grid { vm.EnginePage };
			}
			""", "this.vm.EnginePage = new Border();", "Content = new Grid { this.vm.EnginePage };");
		yield return Copied("ViewsOfTheConstructorsParameters", """
			readonly Label _header;
			public Page(Label header)
			{
				_header = header;
				_header.Text = "a";
				Content = new Grid { _header };
			}
			""", "Content = new Grid { _header };");
		yield return Copied("ViewsThatMethodsCreate", """
			Entry _name = new();
			Label? _error;
			public Page()
			{
				CreateValidation();
				CreateElements();
				LoadData();
				Content = BuildForm();
			}
			void CreateValidation() => _error = new Label();
			void CreateElements() { _name = new Entry(); _name.TextChanged += (_, _) => { }; }
			void LoadData() => Title = "a";
			View BuildForm() => new VerticalStackLayout { Children = { _name, _error! } };
			""", "this._name = new();", "CreateValidation();", "CreateElements();", "Content = BuildForm();");
		yield return Copied("ViewsThatLambdasRead", """
			readonly Label _status = new();
			readonly Label _shown = new();
			public Page()
			{
				Content = new Button().Invoke(button => { button.Clicked += (_, _) => _status.Text = "a"; button.Text = _shown.Text; });
			}
			""", "this._shown = new();", """Content = new Button().Invoke(button => { button.Clicked += (_, _) => _status.Text = "a"; button.Text = _shown.Text; });""");

		// What gives a copied view to something else
		yield return Copied("ViewsThatOtherCodeKeeps", """
			readonly Model _vm = new();
			readonly Label _first;
			public Page()
			{
				var label = new Label();
				var slider = new Slider();
				_vm.StatusLabel = label;
				_first = label;
				Grid.SetRow(label, 1);
				var binding = new Binding("Value", source: slider);
				this.SetBinding(ScaleProperty, binding);
				NavigationPage.SetTitleView(this, label);
				_vm.Attach(slider);
				Title = label.Text;
				Content = new Grid { label, slider };
			}
			""", "var label = new Label();", "var slider = new Slider();", "_vm.StatusLabel = label;", "_first = label;", "Grid.SetRow(label, 1);", """var binding = new Binding("Value", source: slider);""", "this.SetBinding(ScaleProperty, binding);", "NavigationPage.SetTitleView(this, label);", "_vm.Attach(slider);", "Content = new Grid { label, slider };");
		yield return Copied("ResultsOfMethodsWithCopiedViews", """
			readonly Model _vm = new();
			readonly Grid _grid = new();
			public Page()
			{
				var entry = new Entry();
				_vm.Attach(entry.Row(1));
				AddHint(entry, "a").Placeholder("b");
				GetGrid().Add(new Label());
				Content = new VerticalStackLayout { Children = { _grid, entry, BuildInput() } };
			}
			Grid GetGrid() => _grid;
			static T AddHint<T>(T view, string text) where T : View => view;
			View BuildInput() { var input = new Entry(); AddHint(input, "c").Placeholder("d"); return input; }
			""", "this._grid = new();", "var entry = new Entry();", "_vm.Attach(entry.Row(1));", "AddHint(entry, \"a\").Placeholder(\"b\");", "GetGrid().Add(new Label());", "Content = new VerticalStackLayout { Children = { _grid, entry, BuildInput() } };");
		yield return Copied("ViewsThatInvokeAndTheAppsOwnMethodsAssign", """
			Label? _icon, _title, _tapped;
			public Page()
			{
				Content = new VerticalStackLayout { Children = { new Label().Invoke(it => _icon = it), new Label().Apply(it => _title = it), new Label().OnTapped(it => { _tapped = it; _vm.Load(); }) } };
				_icon.Scale = 2;
				VisualStateManager.SetVisualStateGroups(_title, []);
				_tapped?.Focus();
			}
			readonly Model _vm = new();
			""", "Content = new VerticalStackLayout { Children = { new Label().Invoke(it => _icon = it), new Label().Apply(it => _title = it), new Label().OnTapped(it => { _tapped = it; _vm.Load(); }) } };", "_icon.Scale = 2;", "VisualStateManager.SetVisualStateGroups(_title, []);");
		yield return Copied("ResourcesInTheMethodThatSetsContent", """
			public Page() => InitializeComponent();
			void InitializeComponent()
			{
				const string key = "Header\"Style";
				Resources.Add(key, new Style(typeof(Label)));
				Resources.Add(new Style(typeof(Button)));
				Resources.Add(new Style<BoxView>());
				var imageStyle = new Style(typeof(Image));
				Resources.Add(imageStyle);
				Resources.Add(new Style(typeof(Label)) { Class = "Header" });
				this.Resources.Add("Spacing", 10d);
				Content = new Label();
			}
			""", "this.Resources.Remove(\"Header\\\"Style\");", "this.Resources.Remove(typeof(global::Microsoft.Maui.Controls.Button).FullName);", "this.Resources.Remove(typeof(global::Microsoft.Maui.Controls.BoxView).FullName);", "this.Resources.Remove(typeof(global::Microsoft.Maui.Controls.Image).FullName);", "this.Resources.Remove(\"Spacing\");", "InitializeComponent();");
		yield return Copied("CollectionsOfThePageThatTheMethodFills", """
			public Page() => InitializeComponent();
			void InitializeComponent()
			{
				var items = ToolbarItems;
				items.Add(new ToolbarItem());
				items.Insert(0, new ToolbarItem());
				AddTrigger();
				Content = new Label { GestureRecognizers = { new TapGestureRecognizer() } }.TapGesture(static () => { });
				Content.Triggers.Add(new EventTrigger());
			}
			void AddTrigger() => Triggers.Add(new EventTrigger());
			int Count => ToolbarItems.Count + ToolbarItems.IndexOf(ToolbarItems[0]);
			""", [RemoveItems("ToolbarItems"), RemoveItems("Triggers"), "InitializeComponent();", ReturnItems("ToolbarItems"), ReturnItems("Triggers")]);
		yield return Copied("CollectionThatTheConstructorFillsToo", """
			public Page()
			{
				var help = new ToolbarItem();
				ToolbarItems.Add(help);
				InitializeComponent();
				ToolbarItems.Add(new ToolbarItem { Text = "a" });
				Title = "a";
			}
			void InitializeComponent()
			{
				ToolbarItems.Add(new ToolbarItem());
				Content = new Label();
			}
			""", "var help = new ToolbarItem();", RemoveItems("ToolbarItems"), "ToolbarItems.Add(help);", ReturnItems("ToolbarItems"), "InitializeComponent();", "ToolbarItems.Add(new ToolbarItem { Text = \"a\" });");
		yield return Copied("CollectionThatTheConstructorFillsWithoutTheMethod", """
			public Page()
			{
				InitializeComponent();
				ToolbarItems.Add(new ToolbarItem());
			}
			void InitializeComponent() => Content = new Label();
			""", "InitializeComponent();");
		yield return Copied("CollectionThatAnotherMethodFillsToo", """
			public Page() => InitializeComponent();
			void InitializeComponent()
			{
				ToolbarItems.Add(new ToolbarItem());
				Triggers.Add(new EventTrigger());
				Content = new Label();
			}
			void AddHelp() => ToolbarItems.Add(new ToolbarItem());
			""", RemoveItems("Triggers"), "InitializeComponent();", ReturnItems("Triggers"));
		yield return Copied("CollectionThatAHandlerFillsToo", """
			public Page()
			{
				InitializeComponent();
				Loaded += (_, _) => ToolbarItems.Add(new ToolbarItem());
			}
			void InitializeComponent()
			{
				ToolbarItems.Add(new ToolbarItem());
				Content = new Label();
			}
			""", "InitializeComponent();");
		yield return Copied("ViewsThatOnAppearingAddsToTheContent", """
			readonly Model _vm = new();
			readonly Label _header, _footer, _help, _other;
			readonly View[] _animated;
			public Page()
			{
				Content = new VerticalStackLayout();
				_header = new Label { Text = "a" };
				_footer = new Label { Text = "b" };
				_help = new Label { Text = "c" };
				_other = new Label { Text = "d" };
				_animated = [_footer];
			}
			protected override void OnAppearing()
			{
				base.OnAppearing();
				if (Content is VerticalStackLayout layout && !layout.Contains(_footer))
				{
					layout.Children.Insert(0, _header);
					layout.Add(_footer);
					AddHelp();
				}
				_vm.Attach(_other);
			}
			void AddHelp() => ((VerticalStackLayout)Content).Children.Add(_help);
			""", "Content = new VerticalStackLayout();", "_header = new Label { Text = \"a\" };", "_footer = new Label { Text = \"b\" };", "_help = new Label { Text = \"c\" };", "_animated = [_footer];");
		yield return Copied("PageEventThatOnlyChangesCopiedViews", """
			public DateTime Date { get; set; }
			readonly Label _status = new();
			public Page()
			{
				var picker = new DatePicker();
				var isSmall = false;
				PropertyChanged += (_, _) => picker.Date = Date;
				this.SizeChanged += (_, _) => { isSmall = Width < 300; picker.IsVisible = isSmall; };
				Loaded += async (_, _) => await picker.FadeToAsync(1);
				Loaded += (_, _) => _status.Text = "a";
				Appearing += OnAppearing;
				Content = picker;
			}
			void OnAppearing(object? sender, EventArgs args) { }
			""", "var picker = new DatePicker();", "var isSmall = false;", "PropertyChanged += (_, _) => picker.Date = Date;", "this.SizeChanged += (_, _) => { isSmall = Width < 300; picker.IsVisible = isSmall; };", "Loaded += async (_, _) => await picker.FadeToAsync(1);", "Content = picker;");
		yield return Copied("PageEventWithALocalFunction", """
			public Page()
			{
				var grid = new Grid();
				SizeChanged += UpdateLayout;
				Content = grid;
				void UpdateLayout(object? sender, EventArgs args) => grid.IsVisible = Width > 300;
			}
			""", "var grid = new Grid();", "SizeChanged += UpdateLayout;", "Content = grid;", "void UpdateLayout(object? sender, EventArgs args) => grid.IsVisible = Width > 300;");
		yield return Copied("CallbackThatChangesACopiedView", """
			readonly Model _vm = new();
			public Page()
			{
				var label = new Label();
				_vm.ShowStatus = text => label.Text = text;
				Content = label;
			}
			""", "var label = new Label();", "_vm.ShowStatus = text => label.Text = text;", "Content = label;");

		// Parameters and locals that a member keeps
		yield return Copied("ParametersThatMembersKeep", """
			Model _vm;
			readonly ILogger _logger;
			string Name { get; set; }
			public Page(Model vm, ILogger logger, string name)
			{
				Content = new Label { Text = vm.Search + nameof(vm.Search) + name };
				BindingContext = _vm = vm;
				_logger = logger ?? throw new ArgumentNullException(nameof(logger));
				Name = name;
				logger.Log("a");
			}
			""", """Content = new Label { Text = this._vm.Search + "Search" + this.Name };""");
		yield return Copied("StateThatAMemberKeeps", """
			readonly Model _model;
			public Page()
			{
				var model = _model = new Model();
				BindingContext = model;
				Content = new Label { Text = model.Search };
			}
			""", "Content = new Label { Text = this._model.Search };");
		yield return Copied("OtherNameOfAMember", """
			readonly Model _model;
			public Page(Model model)
			{
				_model = model;
				BindingContext = _model;
				var vm = _model;
				vm.Load();
				Content = new Label { Text = vm.Search };
			}
			""", "var vm = _model;", "Content = new Label { Text = vm.Search };");
		yield return Copied("NamesOfAnonymousObjectsAndTuples", """
			readonly string _title;
			public Page(string title)
			{
				_title = title;
				Content = new Label { BindingContext = new { title }, Text = (title, 1).title };
			}
			""", "Content = new Label { BindingContext = new { title = this._title }, Text = (title: this._title, 1).title };");
		yield return Copied("ListThatOnlyTheContentUses", """
			public Page()
			{
				var items = new List<string>();
				items.Add("a");
				Content = new CollectionView { ItemsSource = items };
			}
			""", "var items = new List<string>();", """items.Add("a");""", "Content = new CollectionView { ItemsSource = items };");

		// What stays out
		yield return Copied("PageSetupThatStaysOut", """
			readonly Model _vm;
			readonly CancellationTokenSource _source = new();
			public Page(Model vm)
			{
				BindingContext = _vm = vm;
				Title = "a";
				ToolbarItems.Add(new ToolbarItem { Text = "b" });
				var item = new ToolbarItem();
				item.Clicked += (_, _) => vm.Load();
				ToolbarItems.Add(item);
				_vm.Changed += (_, _) => Title = "c";
				Shell.SetNavBarIsVisible(this, false);
				On<iOS>().SetUseSafeArea(true);
				Content = new Label();
				vm.Load();
				_source.Cancel();
			}
			""", "Content = new Label();");
		yield return Copied("PageSettingsNextToTheContent", """
			public Page()
			{
				if (DeviceInfo.Idiom == DeviceIdiom.Phone)
				{
					Title = "a";
					Shell.SetNavBarIsVisible(this, false);
					On<iOS>().SetUseSafeArea(true);
					Content = new Label();
				}
			}
			""", "if (DeviceInfo.Idiom == DeviceIdiom.Phone)\n\t{\n\t\tTitle = \"a\";\n\t\tShell.SetNavBarIsVisible(this, false);\n\t\tOn<iOS>().SetUseSafeArea(true);\n\t\tContent = new Label();\n\t}");
		yield return Copied("MethodOfTheConstructorThatDoesEverything", """
			readonly Model _vm = new();
			Model? _other;
			public Page()
			{
				Title = "a";
				Build();
			}
			void Build() { _vm.Load(); _other = new Model(); ToolbarItems.Add(new ToolbarItem()); Content = new Label(); }
			""", RemoveItems("ToolbarItems"), "Build();", ReturnItems("ToolbarItems"));

		// Constructors
		yield return Copied("ConstructorThatCallsAnother", """
			readonly Label _label;
			public Page() : this(new Label()) { Padding = 5; }
			public Page(Label label) { var text = "a"; _label = new Label { Text = text }; Content = _label; }
			""", """var text = "a";""", """_label = new Label { Text = text };""", "Content = _label;");
		yield return Copied("PrivateConstructorThatOnlyAnotherCalls", """
			public Page(string title) : this() { var label = (Label)Content; label.Scale = 2; }
			Page() { var label = new Label(); Content = label; }
			""", "var label = new Label();", "Content = label;", "var label = (Label)Content;", "label.Scale = 2;");
		yield return Copied("ConstructorWithoutContentNextToOne", """
			public Page(int count) { Title = "a"; }
			public Page() { Content = new Label(); }
			""", "Content = new Label();");

		// One method builds the UI
		yield return Copied("MethodThatTheConstructorDoesNotCall", """
			readonly Label _label = new();
			Grid? _grid;
			public Page() { _grid = new Grid(); Loaded += (_, _) => Build(); }
			void Build() { _grid!.Add(_label); Content = _grid; }
			protected override void OnDisappearing() { Content = null!; }
			""", "this._label = new();", "_grid = new Grid();", "this.Build();");
		yield return Copied("MethodThatSetsContentOnTheMainThread", """
			protected override void OnNavigatedTo(NavigatedToEventArgs args) => Initialize();
			void Initialize() { var grid = new Grid(); MainThread.BeginInvokeOnMainThread(() => Content = grid); }
			""", "this.Initialize();");
		yield return Copied("MethodWithStatementsInAnArgument", """
			readonly VerticalStackLayout _rows = new();
			public Page()
			{
				_rows.Children.Add(CreateDivider());
				Content = _rows;
			}
			static BoxView CreateDivider() { var divider = new BoxView(); divider.SetAppThemeColor(BoxView.ColorProperty, Colors.Black, Colors.White); return divider; }
			""", "this._rows = new();", "_rows.Children.Add(CreateDivider());", "Content = _rows;");

		// Markup's Content method
		yield return Copied("ContentMethodAfterOtherMethods", """
			public Page(Model vm)
			{
				this
					.BindingContext(vm)
					.NavigationPageHasNavigationBar(false)
					.Content(new Label { Text = "a" });
			}
			""", "this\n\t\t.Content(new Label { Text = \"a\" });");
		yield return Copied("ContentMethodWithFieldsAndLocals", """
			readonly Label _label;
			public Page(Model vm)
			{
				var grid = new Grid();
				this.NavigationPageTitleView(new SearchBar()).BindingContext(vm).Content(grid.Invoke(grid => grid.Add(new Button())));
				_label = new Label().Assign(out var label);
				grid.Add(label);
			}
			""", "var grid = new Grid();", "this.Content(grid.Invoke(grid => grid.Add(new Button())));", "_label = new Label().Assign(out var label);", "grid.Add(label);");
		yield return Copied("ContentMethodWithABrushOfThePage", "public Page() => this.Title(\"a\").Background(new SolidColorBrush(Colors.Red)).Content(new Label { Background = Background });", "this.Background(new SolidColorBrush(Colors.Red));", "this.Content(new Label { Background = Background });");
		yield return Copied("ContentMethodOfTheBaseType", "public Page() => ((ContentPage)this).Content(new Label());", "((ContentPage)this).Content(new Label());");
		yield return Copied("ContentMethodInAnIf", """
			public Page()
			{
				if (Width > 0)
				{
					this.Title("a").BackgroundColor(Colors.Red).Content(new Label());
				}
			}
			""", "if (Width > 0)\n\t{\n\t\tthis.Title(\"a\").BackgroundColor(Colors.Red).Content(new Label());\n\t}");

		static string RemoveItems(string collection) => $"var __old{collection} = global::System.Linq.Enumerable.ToArray(this.{collection}); while (this.{collection}.Count > 0) {{ this.{collection}.RemoveAt(0); }}";

		static string ReturnItems(string collection) => $"if (this.{collection}.Count is 0) {{ foreach (var __item in __old{collection}) {{ this.{collection}.Add(__item); }} }}";

		static TestCaseData Copied(string name, string members, params string[] statements) =>
			new TestCaseData($"[RebuildOnHotReload]\npartial class Page : ContentPage\n{{\n{members}\n}}", statements).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> Failures()
	{
		yield return Failure("ParameterWithoutAField", RebuildFailureReason.KeepInField, "vm.Search", ["vm"], """
			public Page(Model vm)
			{
				BindingContext = vm;
				Content = new Label { Text = vm.Search };
			}
			""");
		yield return Failure("ParameterInAFieldThatChangesLater", RebuildFailureReason.KeepInField, "title }", ["title"], """
			string _title;
			public Page(string title)
			{
				_title = title;
				Content = new Label { Text = title };
			}
			void Rename() => _title = "a";
			""");
		yield return Failure("StateThatThePageUsesToo", RebuildFailureReason.KeepInField, "model.Search", ["model"], """
			public Page()
			{
				var model = new Model();
				BindingContext = model;
				Content = new Label { Text = model.Search };
			}
			""");
		// A second view model would start without what the first one loaded
		yield return Failure("ViewModelThatOnlyTheContentUses", RebuildFailureReason.KeepInField, "model }", ["model"], """
			public Page()
			{
				var model = new Model();
				model.Load();
				Content = new Label { BindingContext = model };
			}
			""");
		yield return Failure("NumberThatTwoHandlersShare", RebuildFailureReason.KeepInField, "count++", ["count"], """
			public Page()
			{
				var count = 0;
				Disappearing += (_, _) => Title = $"{count}";
				Content = new Button().Invoke(button => button.Clicked += (_, _) => count++);
			}
			""");
		yield return Failure("SeveralValues", RebuildFailureReason.KeepInField, "title,", ["title", "model"], """
			public Page(string title, ILogger logger)
			{
				var model = new Model();
				model.Load();
				BindingContext = model;
				logger.Log(title);
				Content = new Label { Text = title, BindingContext = model };
			}
			""");
		yield return Failure("PageEventThatDoesMore", RebuildFailureReason.ViewInHandler, "picker.Date = Date", ["picker"], """
			int changing;
			public DateTime Date { get; set; }
			public Page()
			{
				var picker = new DatePicker();
				PropertyChanged += (_, _) => { changing++; picker.Date = Date; };
				Content = picker;
			}
			""");
		yield return Failure("PageEventThatLoadsData", RebuildFailureReason.ViewInHandler, "label.Text = text", ["label"], """
			readonly Model _vm = new();
			public Page()
			{
				var label = new Label();
				Loaded += async (_, _) => { var text = await _vm.GetAsync(); label.Text = text; };
				Content = label;
			}
			""");
		yield return Failure("TimerThatChangesALocalView", RebuildFailureReason.ViewInHandler, "label.Text = \"a\"", ["label"], """
			public Page()
			{
				var label = new Label();
				Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(1), () => label.Text = "a");
				Content = label;
			}
			""");
		yield return Failure("HandlerWithAnotherNameOfAView", RebuildFailureReason.ViewInHandler, "list.Text = Title", ["list"], """
			readonly Label _list = new();
			public Page()
			{
				var list = _list;
				Loaded += (_, _) => { Title = "a"; list.Text = Title; };
				Content = _list;
			}
			""");
		yield return Failure("CommandThatUsesALocalView", RebuildFailureReason.ViewInHandler, "entry.Focus()", ["entry"], """
			readonly Model _vm = new();
			public Page()
			{
				var entry = new Entry();
				_vm.Command = new Command(() => entry.Focus());
				Content = entry;
			}
			""");
		yield return Failure("GestureOnAViewThatAPropertyCreatesOnce", RebuildFailureReason.OtherWork, "Header.TapGesture(() => Title = \"a\")", [], """
			View? header;
			View Header => header ??= new Label();
			public Page() => Content = new VerticalStackLayout { Header.TapGesture(() => Title = "a") };
			""");
		yield return Failure("GestureOnAViewThatThePageGets", RebuildFailureReason.OtherWork, "_header.TapGesture(() => Title = \"a\")", [], """
			readonly View _header;
			public Page(View header)
			{
				_header = header;
				Content = new VerticalStackLayout { _header.TapGesture(() => Title = "a") };
			}
			""");
		yield return Failure("TimerWhoseHandlerReadsTheViewModel", RebuildFailureReason.ViewInHandler, "label.Text = _vm.Name", ["label"], """
			readonly Model _vm = new();
			public Page()
			{
				var label = new Label();
				var timer = Dispatcher.CreateTimer();
				timer.Tick += (_, _) => label.Text = _vm.Name;
				timer.Start();
				Content = label;
			}
			""");
		yield return Failure("ToolbarItemNextToTheContent", RebuildFailureReason.OtherWork, "ToolbarItems.Add(new ToolbarItem())", [], """
			public Page()
			{
				if (Width > 0) { ToolbarItems.Add(new ToolbarItem()); Content = new Label(); }
			}
			""");
		yield return Failure("ToolbarItemOfAMethodNextToTheContent", RebuildFailureReason.OtherWork, "ToolbarItems.Add(CreateItem())", [], """
			public Page()
			{
				if (Width > 0) { ToolbarItems.Add(CreateItem()); Content = new Label(); }
			}
			static ToolbarItem CreateItem() => new();
			""");
		yield return Failure("ViewInACollectionOfTheViewModel", RebuildFailureReason.OtherWork, "_vm.Views.Add(label)", [], """
			readonly Model _vm = new();
			public Page()
			{
				var label = new Label();
				_vm.Views.Add(label);
				Content = label;
			}
			""");
		yield return Failure("NewStateNextToTheContent", RebuildFailureReason.OtherWork, "BindingContext = new Model()", [], """
			public Page()
			{
				if (Width > 0) { BindingContext = new Model(); Content = new Label(); }
			}
			""");
		yield return Failure("CallNextToTheContent", RebuildFailureReason.OtherWork, "logger.Log(\"a\")", [], """
			readonly ILogger logger;
			public Page(ILogger logger)
			{
				this.logger = logger;
				try { logger.Log("a"); Content = new Label(); } catch (Exception) { }
			}
			""");
		yield return Failure("EventNextToTheContent", RebuildFailureReason.OtherWork, "Loaded += OnLoaded", [], """
			public Page()
			{
				if (Width > 0) { Loaded += OnLoaded; Content = new Label(); }
			}
			void OnLoaded(object? sender, EventArgs args) { }
			""");
		yield return Failure("MethodThatCreatesViewsAndDoesMore", RebuildFailureReason.OtherWork, "CreateElements()", [], """
			readonly Model _vm = new();
			Label? _label;
			public Page()
			{
				CreateElements();
				Content = _label!;
			}
			void CreateElements() { _label = new Label(); _vm.Load(); }
			""");
		yield return Failure("ConstructorsWithDifferentContent", RebuildFailureReason.DifferentContent, "Content = new Button();", [], """
			public Page(int count) { var grid = new Label(); Content = grid; }
			public Page(string name) { Content = new Button(); }
			""");
		yield return Failure("PrivateConstructorThatTheClassAlsoCalls", RebuildFailureReason.DifferentContent, "Content = new Label(); }", [], """
			public Page(string title) : this() { Content.Scale = 2; }
			Page() { Content = new Label(); }
			public static Page Create() => new();
			""");
		yield return Failure("TwoMethodsThatSetContent", RebuildFailureReason.NoContent, "Page : ContentPage", [], """
			void Build() => Content = new Label();
			void ShowError() => Content = new Label();
			""");
		yield return Failure("MethodWithAParameter", RebuildFailureReason.NoContent, "Page : ContentPage", [], "void Build(string title) => Content = new Label { Text = title };");
		yield return Failure("MethodThatOverridesOneOfMaui", RebuildFailureReason.NoContent, "Page : ContentPage", [], "protected override void OnAppearing() => Content = new Label();");
		yield return Failure("SetBindingWithAParameter", RebuildFailureReason.SetBindingWithLambda, "BindingBase.Create(", ["title"], """
			public Page(string title)
			{
				var label = new Label { Text = title };
				label.SetBinding(Label.TextProperty, BindingBase.Create(static (Model vm) => vm.Name));
				Content = label;
			}
			""");

		// Markup's Content method
		yield return Failure("ContentMethodAfterANewViewModelInAnIf", RebuildFailureReason.OtherWork, "BindingContext(new Model())", [], "public Page() { if (Width > 0) { this.BindingContext(new Model()).Content(new Label()); } }");
		yield return Failure("ContentMethodAfterAMethodOfTheApp", RebuildFailureReason.NoContent, "Page : ContentPage", [], "public Page() => Create(this).Content(new Label()); static T Create<T>(T page) => page;");
		yield return Failure("ContentMethodsWithDifferentContent", RebuildFailureReason.DifferentContent, "Content(new Button())", [], "public Page() => this.Content(new Label()); public Page(int count) => this.Title(\"a\").Content(new Button());");
		yield return Failure("ContentMethodOfAnotherPage", RebuildFailureReason.NoContent, "Page : ContentPage", [], "public Page() => new ContentPage().Content(new Label());");

		static TestCaseData Failure(string name, RebuildFailureReason reason, string startOfCode, string[] symbols, string members) =>
			new TestCaseData($"[RebuildOnHotReload]\npartial class Page : ContentPage\n{{\n{members}\n}}", reason, startOfCode, symbols).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> ContentMethods()
	{
		yield return Same("OnlyContent", "public Page() => this.Content(new Label());", "public Page() => Content = new Label();");
		yield return Same("ParameterWithoutAField",
			"public Page(Model vm) => this.BindingContext(vm).Content(new Label { Text = vm.Search });",
			"public Page(Model vm) { BindingContext = vm; Content = new Label { Text = vm.Search }; }");
		yield return Same("ParameterInAField",
			"readonly Model _vm; public Page(Model vm) { _vm = vm; this.BindingContext(vm).Content(new Label { Text = vm.Search }); }",
			"readonly Model _vm; public Page(Model vm) { _vm = vm; BindingContext = vm; Content = new Label { Text = vm.Search }; }");
		yield return Same("NewViewModel",
			"public Page() => this.BindingContext(new Model()).Title(\"a\").Content(new Label());",
			"public Page() { BindingContext = new Model(); Title = \"a\"; Content = new Label(); }");
		yield return Same("ToolbarItemWithACommandOfTheViewModel",
			"public Page(Model vm) => this.ToolbarItems(new ToolbarItem { Command = vm.Command }).Content(new Label());",
			"public Page(Model vm) { ToolbarItems.Add(new ToolbarItem { Command = vm.Command }); Content = new Label(); }");
		yield return Same("MethodsAfterContent",
			"public Page() => this.Content(new Label()).Title(\"a\").Padding(12);",
			"public Page() { Content = new Label(); Title = \"a\"; Padding = 12; }");
		yield return Same("ContentTwice",
			"public Page() => this.Content(new Label()).Content(new Button());",
			"public Page() { Content = new Label(); Content = new Button(); }");
		yield return Same("ContentThatReadsWhatTheOtherMethodsSet",
			"public Page() => this.Title(\"a\").Content(new Label { Text = Title });",
			"public Page() { Title = \"a\"; Content = new Label { Text = Title }; }");
		yield return Same("NullInOnDisappearing",
			"public Page() => this.Content(new Label()); protected override void OnDisappearing() => this.Content(null);",
			"public Page() => Content = new Label(); protected override void OnDisappearing() => Content = null!;");
		yield return Same("ContentThatOtherCodeReplaces",
			"readonly Label _label; public Page() => this.Title(\"a\").Content(new Label().Assign(out _label)); void ShowError() => this.Content(new Button()); void Rename() => _label.Text = \"b\";",
			"readonly Label _label; public Page() { Title = \"a\"; Content = new Label().Assign(out _label); } void ShowError() => Content = new Button(); void Rename() => _label.Text = \"b\";");
		yield return Same("MethodThatSetsContent",
			"public Page() => Build(); void Build() => this.Title(\"a\").Content(new Label());",
			"public Page() => Build(); void Build() { Title = \"a\"; Content = new Label(); }");
		yield return Same("CallbackInAMethod",
			"public Page() => Build(); void Build() => Dispatcher.Dispatch(() => this.Title(\"a\").Content(new Label()));",
			"public Page() => Build(); void Build() => Dispatcher.Dispatch(() => { Title = \"a\"; Content = new Label(); });");
		yield return Same("CallbackInTheConstructor",
			"public Page() => Dispatcher.Dispatch(() => this.Title(\"a\").Content(new Label()));",
			"public Page() => Dispatcher.Dispatch(() => { Title = \"a\"; Content = new Label(); });");
		yield return Same("TwoMethodsThatSetContent",
			"void Build() => this.Content(new Label()); void ShowError() => this.Content(new Label());",
			"void Build() => Content = new Label(); void ShowError() => Content = new Label();");
		yield return Same("AsyncMethod",
			"public Page(Model vm) => Build(vm); async void Build(Model vm) { var text = await vm.GetAsync(); this.Content(new Label { Text = text }); }",
			"public Page(Model vm) => Build(vm); async void Build(Model vm) { var text = await vm.GetAsync(); Content = new Label { Text = text }; }");
		yield return Same("SetBindingWithALambda",
			"public Page() => this.Title(\"a\").Content(new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (Model vm) => vm.Name)));",
			"public Page() { Title = \"a\"; Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (Model vm) => vm.Name)); }");
		yield return Same("ViewOfAHandler",
			"public Page() { var label = new Label(); this.OnLoaded(() => label.Text = \"a\").Content(label); }",
			"public Page() { var label = new Label(); this.OnLoaded(() => label.Text = \"a\"); Content = label; }");

		static TestCaseData Same(string name, string chain, string statements) => new TestCaseData(chain, statements).SetArgDisplayNames(name);
	}

	static IEnumerable<TestCaseData> GeneratedMembers()
	{
		// MVVM Toolkit commands
		yield return WithGenerated("CommandOfTheViewModel", "partial class ViewModel { public ICommand SaveCommand => new Command(() => { }); }", null, """
			partial class ViewModel { public ObservableCollection<string> Items { get; } = []; }
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly ViewModel _vm;
				public Page(ViewModel vm)
				{
					BindingContext = _vm = vm;
					var list = new CollectionView().BindCommand(static (ViewModel vm) => vm.SaveCommand);
					list.ItemsSource = vm.Items;
					var button = new Button { Command = vm.SaveCommand };
					Resources.Add("Save", vm.SaveCommand);
					Content = new Grid { list, button };
				}
			}
			""");
		yield return WithGenerated("PropertyInAChainWithTheContentMethod", "partial class ViewModel { public string Heading { get; set; } = \"\"; public ICommand SaveCommand => new Command(() => { }); }", null, """
			partial class ViewModel;
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(ViewModel vm) => this
					.BindingContext(vm)
					.Bind(Page.TitleProperty, static (ViewModel vm) => vm.Heading)
					.NavigationPageHasNavigationBar(false)
					.Content(new Button().BindCommand(static (ViewModel vm) => vm.SaveCommand));
			}
			""");
		yield return WithGenerated("PropertyInAChainWithTheContentMethodOfAMethod", "partial class ViewModel { public string Heading { get; set; } = \"\"; }", null, """
			partial class ViewModel;
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Build();
				void Build() => this.Bind(Page.TitleProperty, static (ViewModel vm) => vm.Heading).Padding(4).Content(new Label());
			}
			""");
		yield return WithGenerated("CommandInAChainWithTheContentMethodOfAContentView", "partial class ViewModel { public ICommand OpenCommand => new Command(() => { }); }", null, """
			partial class ViewModel;
			[RebuildOnHotReload]
			partial class Page : ContentView
			{
				public Page() => this.BindTapGesture(static (ViewModel vm) => vm.OpenCommand).Margins(left: 4).Content(new Label());
			}
			""");
		yield return WithGenerated("PropertyOfThePage", "partial class Page { public Label Header { get; } = new(); public string Name { get; set; } = \"\"; }", null, """
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Name = "a";
					Header.Text = Name;
					Content = new Grid { Header };
				}
			}
			""");
		yield return WithGenerated("NamesInXaml", "partial class Page { Label title = null!; void InitializeComponent() { Content = new Grid { new Label() }; title = new(); } }", RebuildFailureReason.NoContent, """
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					InitializeComponent();
					title.Text = "a";
				}
			}
			""");
		yield return WithGenerated("NamesInXamlNextToTheContent", "partial class Page { void InitializeComponent() { Resources.Add(new Style(typeof(Label))); } }", null, """
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					InitializeComponent();
					Content = new Label();
				}
			}
			""");

		static TestCaseData WithGenerated(string name, string generated, RebuildFailureReason? reason, string declarations) => new TestCaseData(declarations, generated, reason).SetArgDisplayNames(name);
	}

	static string[] GetStatements(RebuildResult result) => [.. (result.Copy?.Parts ?? []).SelectMany(static part => part.Statements).Select(static statement => statement.ReplaceLineEndings("\n").Trim())];

	static CSharpCompilation Compile(string declarations) =>
		GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse($"{usings}\n{helpers}\n{declarations}\n", "Page.cs", debugOptions)]);

	static ImmutableArray<Diagnostic> GetErrorsWithGeneratedCode(CSharpCompilation compilation) =>
		[.. GeneratorTestHost.Run(compilation, debugOptions).Output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)];

	static void AssertAwaitIsReported(CSharpCompilation compilation, RebuildResult result, string? reportedCode) => Assert.Multiple(() =>
	{
		Assert.That(GetErrorsWithGeneratedCode(compilation), Is.Empty);
		Assert.That(result.Copy, reportedCode is null ? Is.Not.Null : Is.Null);
		Assert.That(result.Failure?.Reason, Is.EqualTo(reportedCode is null ? (RebuildFailureReason?)null : RebuildFailureReason.AsyncMethod));
		Assert.That(result.Failure?.MessageArguments.Last(), Is.EqualTo(reportedCode));
		Assert.That(result.Failure?.Location.SourceTree?.ToString().Substring(result.Failure.Location.SourceSpan.Start), reportedCode is null ? Is.Null : Does.StartWith("await "));
	});

	static RebuildResult Analyze(Compilation compilation)
	{
		var type = compilation.GetSymbolsWithName("Page", SymbolFilter.Type).OfType<INamedTypeSymbol>().First();

		return RebuildAnalysis.Analyze(type, compilation, CancellationToken.None);
	}
}