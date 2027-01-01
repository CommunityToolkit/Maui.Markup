using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

/// <summary>Which pages run OnDisappearing and OnAppearing again. The classes are short versions of pages in public apps</summary>
[TestFixture]
class RebuildOnAppearingTests
{
	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	const string usings =
		"""
		using System;
		using System.Collections.ObjectModel;
		using System.Threading;
		using System.Threading.Tasks;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.ApplicationModel;
		using Microsoft.Maui.Controls;

		namespace Demo;

		class Model { public Border? EnginePage { get; set; } public bool IsLoggedIn { get; set; } public event EventHandler? Loaded; public Task LoadAsync() { Loaded?.Invoke(this, EventArgs.Empty); return Task.CompletedTask; } }
		""";

	const string basePage = "[RebuildOnHotReload] partial class BasePage : ContentPage { protected Label Header { get; private set; } protected BasePage() { Header = new Label(); Content = new Grid { Header }; } }\n";

	const string basePageThatFillsItsHeader = "[RebuildOnHotReload] partial class BasePage : ContentPage { protected Label Header { get; private set; } protected BasePage() { Header = new Label(); Content = new Grid { Header }; } protected override void OnAppearing() => Header.Text = \"a\"; }\n";

	const string pageThatFillsItsLabel = "[RebuildOnHotReload] partial class Page : ContentPageOrBasePage { readonly Label _label = new(); public Page() => Content = _label; protected override void OnAppearing() => _label.Text = \"a\";";

	[TestCaseSource(nameof(PagesThatUseARebuiltView))]
	public void OnAppearingThatUsesARebuiltView_RunsAgain(string declarations)
	{
		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.OnDisappearing();").And.Contain("this.OnAppearing();"));
		});
	}

	[TestCaseSource(nameof(PagesThatUseNoRebuiltView))]
	public void OnAppearingThatUsesNoRebuiltView_DoesNotRunAgain(string declarations)
	{
		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("__RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing)"));
			Assert.That(generated, Does.Not.Contain("OnAppearing();").And.Not.Contain("OnDisappearing();"));
		});
	}

	[TestCaseSource(nameof(PagesThatAddAHandlerForever))]
	public void OnAppearingThatAddsAHandlerForever_DoesNotRunAgain(string declarations) =>
		// Act & Assert
		OnAppearingThatUsesNoRebuiltView_DoesNotRunAgain(declarations);

	[TestCaseSource(nameof(PagesThatRemoveTheirHandler))]
	public void OnAppearingThatAddsAHandlerThatOnDisappearingRemoves_RunsAgain(string declarations) =>
		// Act & Assert
		OnAppearingThatUsesARebuiltView_RunsAgain(declarations);

	[TestCase("CancellationTokenSource? _source;", "_source ??= new();")]
	[TestCase("CancellationTokenSource? _source;", "if (_source is null) { _source = new(); }")]
	[TestCase("CancellationTokenSource? _source;", "if (_source == null) { _source = new(); }")]
	[TestCase("readonly CancellationTokenSource _source = new();", "")]
	[TestCase("readonly CancellationTokenSource _source = new();", "", "await _source.CancelAsync();")]
	[TestCase("readonly CancellationTokenSource _source; public Page(int seconds) : this() => _source = new(seconds);", "")]
	public void OnAppearingThatReusesACancelledTokenSource_DoesNotRunAgain(string field, string getSource, string onDisappearing = "_source?.Cancel();") =>
		// Act & Assert
		OnAppearingThatUsesNoRebuiltView_DoesNotRunAgain(GetPageWithTokenSource(field, getSource, onDisappearing));

	[TestCase("_source = new();", "_source?.Cancel();")]
	[TestCase("_source ??= new();", "_source?.Cancel(); _source = null;")]
	[TestCase("if (_source is null || _source.IsCancellationRequested) { _source = new(); }", "_source?.Cancel();")]
	public void OnAppearingThatCreatesATokenSourceEachTime_RunsAgain(string getSource, string onDisappearing) =>
		// Act & Assert
		OnAppearingThatUsesARebuiltView_RunsAgain(GetPageWithTokenSource("CancellationTokenSource? _source;", getSource, onDisappearing));

	// Only what OnDisappearing and OnAppearing themselves do happens after an edit
	[TestCase("_ = ScrollAsync(_source.Token);", "", "_source.Cancel();", false)]
	[TestCase("_ = ScrollAsync(_source.Token);", "", "_source.Cancel(); Restart();", true)]
	[TestCase("Restart(); _ = ScrollAsync(_source.Token);", "", "_source.Cancel();", true)]
	[TestCase("_label.Text = \"a\";", "_ = ScrollAsync(_source.Token);", "_source.Cancel();", true)]
	public void TokenSourceThatAMethodReplaces_StopsOnAppearingOnlyWhenThatUsesTheCancelledOne(string onAppearing, string afterRestart, string onDisappearing, bool runsAgain)
	{
		// Act
		var (problems, generated) = Generate($$"""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				CancellationTokenSource _source = new();
				readonly Label _label = new();
				public Page() => Content = new Grid { _label, new Button { Command = new Command(Retry) } };
				void Retry() { Restart(); {{afterRestart}} }
				void Restart() => _source = new();
				async Task ScrollAsync(CancellationToken token) { while (!token.IsCancellationRequested) { await Task.Delay(1, token); _label.TranslationX++; } }
				protected override void OnAppearing() { base.OnAppearing(); {{onAppearing}} }
				protected override void OnDisappearing() { {{onDisappearing}} base.OnDisappearing(); }
			}
			""");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated.Contains("this.OnAppearing();", StringComparison.Ordinal), Is.EqualTo(runsAgain));
		});
	}

	[TestCase("sealed ", """
		var previousUI = new global::CommunityToolkit.Maui.Markup.__PreviousUI();
		previousUI.KeepViewsAndCollections(this, typeof(global::Demo.Page));
		previousUI.KeepContent(this, global::Microsoft.Maui.Controls.ContentPage.ContentProperty);
		var values = new global::CommunityToolkit.Maui.Markup.__ValuesOfOtherCode(this.__startValues);
		this.__ListValuesOfOtherCode(values);
		try
		{
		typeof(global::Demo.Page).GetProperty("__HotReloadContent", global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.NonPublic).SetMethod.Invoke(this, global::System.Reflection.BindingFlags.DoNotWrapExceptions, null, new object[] { (byte)0 }, null);
		}
		catch
		{
		previousUI.PutBack();
		throw;
		}
		this.__startValues = __GetStartValues();
		values.GiveToNewViews();
		this.__ListValuesOfOtherCode(values);
		""")]
	[TestCase("", "this.__RebuildContent_Demo_Page_#();")]
	public void OnAppearing_RunsAfterTheRebuild_AndAfterAnExceptionOnlyWhenSomethingHasToStart(string modifier, string rebuild)
	{
		// Arrange
		var declarations = $"[RebuildOnHotReload] {modifier}partial class Page : ContentPage {{ public Page() => Content = new Label(); protected override void OnAppearing() => Content.Scale = 1; }}";
		var expected =
			$$"""
			public void __RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing)
			{
			var previousContent = this.GetValue(global::Microsoft.Maui.Controls.ContentPage.ContentProperty);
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
			{{rebuild}}
			}
			catch
			{
			if (shouldRunOnAppearing && ((shouldRunOnDisappearing && ((global::System.Action)this.OnDisappearing).Method.DeclaringType != typeof(global::Microsoft.Maui.Controls.Page)) || !global::System.Object.ReferenceEquals(previousContent, this.GetValue(global::Microsoft.Maui.Controls.ContentPage.ContentProperty))))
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
			}
			""";

		// Act
		var (_, generated) = Generate(declarations);

		// Assert
		Assert.That(HideHashes(generated), Does.Contain(expected.ReplaceLineEndings("\n")));
	}

	[TestCase($"{pageThatFillsItsLabel} protected override void OnDisappearing() {{ }} }}", TestName = "PageWithAnOnDisappearing_IsAskedForItAtRunTime")]
	[TestCase($"abstract class BasePage : ContentPage {{ protected override void OnDisappearing() {{ }} }}\n{pageThatFillsItsLabel} }}", TestName = "PageWhoseBasePageHasTheOnDisappearing_IsAskedForItAtRunTime")]
	[TestCase($"abstract class BasePage : ContentPage {{ }}\n{pageThatFillsItsLabel} }}", TestName = "PageWithoutAnOnDisappearing_IsAskedForOneAtRunTime")]
	// The code of the base page runs for this page, and only the running page shows that it has an OnDisappearing
	[TestCase($"{basePageThatFillsItsHeader}[RebuildOnHotReload] partial class Page : BasePage {{ protected override void OnDisappearing() {{ }} }}", TestName = "BasePageOfAPageWithAnOnDisappearing_AsksForItAtRunTime")]
	public void OnAppearingAfterAnException_DependsOnTheOnDisappearingOfTheRunningPage(string declarations)
	{
		// Act
		var (problems, generated) = Generate(Compile(declarations.Replace("ContentPageOrBasePage", declarations.Contains("class BasePage", StringComparison.Ordinal) ? "BasePage" : "ContentPage", StringComparison.Ordinal)), hintNamePrefix: "Demo.");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.OnAppearing();"));
			Assert.That(generated, Does.Contain("if (shouldRunOnAppearing && ((shouldRunOnDisappearing && ((global::System.Action)this.OnDisappearing).Method.DeclaringType != typeof(global::Microsoft.Maui.Controls.Page)) || "));
		});
	}

	[TestCaseSource(nameof(PagesThatFillANewViewInOnSizeAllocated))]
	public void OnSizeAllocatedThatFillsANewView_RunsBeforeOnAppearing(string declarations)
	{
		// Arrange
		const string expected =
			"""
			this.__RebuildContent_Demo_Page_#();
			if (this.Width >= 0 && this.Height >= 0)
			{
			this.OnSizeAllocated(this.Width, this.Height);
			}
			}
			catch
			{
			if (shouldRunOnAppearing && ((shouldRunOnDisappearing && ((global::System.Action)this.OnDisappearing).Method.DeclaringType != typeof(global::Microsoft.Maui.Controls.Page)) || !global::System.Object.ReferenceEquals(
			""";

		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(HideHashes(generated), Does.Contain(expected.ReplaceLineEndings("\n")));
		});
	}

	[TestCaseSource(nameof(PagesWhoseOnSizeAllocatedUsesNoNewView))]
	public void OnSizeAllocatedThatUsesNoNewView_DoesNotRunAgain(string declarations)
	{
		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.__RebuildContent_Demo_Page_").And.Not.Contain("OnSizeAllocated"));
		});
	}

	[TestCase("args.NewHandler is not null", "args.OldHandler is not null")]
	[TestCase("args.NewHandler != null", "args.OldHandler != null")]
	public void PageThatBuildsInOnHandlerChanging_RunsItInsteadOfTheCopy(string hasNewHandler, string hasOldHandler)
	{
		// Arrange
		const string expected =
			"""
			this.__ListValuesOfOtherCode(values);
			try
			{
			if (this.Handler is global::Microsoft.Maui.IElementHandler handler)
			{
			this.OnHandlerChanging(new global::Microsoft.Maui.Controls.HandlerChangingEventArgs(handler, handler));
			}
			}
			catch
			""";

		// Act
		var (problems, generated) = Generate(GetPageThatBuildsInOnHandlerChanging($"if ({hasNewHandler}) {{ Build(); Subscribe(); }}", $"if ({hasOldHandler}) {{ Unsubscribe(); }}"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(HideHashes(generated), Does.Contain(expected.ReplaceLineEndings("\n")).And.Contain("byte __HotReloadContent\n").And.Not.Contain("GetProperty"));
		});
	}

	[TestCase("if (args.NewHandler is not null) { Build(); Subscribe(); }", "")]
	[TestCase("Build(); Subscribe();", "if (args.OldHandler is not null) { Unsubscribe(); }")]
	[TestCase("if (Content is null) { Build(); Subscribe(); }", "if (args.OldHandler is not null) { Unsubscribe(); }")]
	[TestCase("Build(); if (args.NewHandler is not null) { Subscribe(); }", "if (args.OldHandler is not null) { Unsubscribe(); }")]
	public void OnHandlerChangingWithoutCleanup_KeepsTheCopy(string build, string cleanUp)
	{
		// Act
		var (problems, generated) = Generate(GetPageThatBuildsInOnHandlerChanging(build, cleanUp));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("GetProperty(\"__HotReloadContent\"").And.Not.Contain("OnHandlerChanging"));
		});
	}

	[TestCase("", "ToolbarItems.Add(new ToolbarItem()); Content = new Slider().Assign(out _red);", "this.ToolbarItems.RemoveAt(0);")]
	[TestCase("readonly Label _hex = new();", "Content = new VerticalStackLayout { _hex, new Slider().Assign(out _red) };", "this._hex =")]
	public void OnHandlerChangingThatCreatesLessThanTheCopy_KeepsTheCopy(string field, string build, string expected)
	{
		// Arrange
		var page = GetPageThatBuildsInOnHandlerChanging("if (args.NewHandler is not null) { Build(); }", "if (args.OldHandler is not null) { Unsubscribe(); }")
			.Replace("protected override void Build() => Content = new Slider().Assign(out _red);", $"{field} protected override void Build() {{ {build} }}", StringComparison.Ordinal);

		// Act
		var (problems, generated) = Generate(page);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain(expected).And.Contain("GetProperty(\"__HotReloadContent\"").And.Not.Contain("OnHandlerChanging"));
		});
	}

	// So .NET Hot Reload has nothing but the attribute to change
	[Test]
	public void EditOfTheAttributesArguments_ChangesNoGeneratedCode()
	{
		// Arrange
		const string page = "partial class Page : ContentPage { public Page() => Content = new Label(); protected override void OnAppearing() => Content.Scale = 1; }";

		// Act
		var (_, before) = Generate($"[RebuildOnHotReload] {page}");
		var (_, after) = Generate($"[RebuildOnHotReload(shouldRunOnDisappearing: false, shouldRunOnAppearing: false)] {page}");

		// Assert
		Assert.That(after, Is.EqualTo(before));
	}

	[TestCase("[RebuildOnHotReload(shouldRunOnAppearing: false)] class Page : MiddlePage { }", TestName = "OnAppearingOfTheBasePage_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : MiddlePage { protected override void OnAppearing() { base.OnAppearing(); Content.Scale = 2; } }", TestName = "OnAppearingThatTheBasePageAlreadyRuns_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : BasePage { protected override void OnAppearing() => Title = \"a\"; }", TestName = "OnAppearingWithoutAView_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : MiddlePage { protected override void OnAppearing() => Title = \"a\"; }", TestName = "OnAppearingThatReplacesTheOneOfTheBasePage_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : MiddlePage { protected override void OnDisappearing() => Title = \"a\"; }", TestName = "OnDisappearingOfAPageThatIsNotPartial_IsNoReasonForAWarning")]
	[TestCase("[RebuildOnHotReload] partial class Page : MiddlePage { protected override void OnDisappearing() => Title = \"a\"; }", TestName = "OnDisappearingOfAPartialDerivedPage_NeedsNoCodeInTheDerivedPage")]
	public void DerivedPageThatInheritsEverything_HasNothingToReport(string page)
	{
		// Arrange
		var compilation = Compile($"{basePage}[RebuildOnHotReload] partial class MiddlePage : BasePage {{ public MiddlePage() => Content.Scale = 1; protected override void OnAppearing() => Header.Text = \"a\"; }}\n{page}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	// The code of the base page would call the OnAppearing of this page
	[TestCase("protected override void OnAppearing() { base.OnAppearing(); _model.Loaded += (sender, args) => Title = \"a\"; }", false, TestName = "DerivedPageThatAddsAHandlerForever_GetsOnlyTheUIOfItsBasePageAgain")]
	[TestCase("public Page() => Content.Scale = 2; protected override void OnAppearing() { base.OnAppearing(); _model.Loaded += (sender, args) => Title = \"a\"; }", false, TestName = "DerivedPageThatChangesTheUIAndAddsAHandlerForever_GetsOnlyTheUIAgain")]
	[TestCase("readonly CancellationTokenSource _source = new(); protected override void OnDisappearing() { _source.Cancel(); base.OnDisappearing(); }", false, TestName = "DerivedPageThatCancelsForever_GetsOnlyTheUIOfItsBasePageAgain")]
	[TestCase("public Page() => Content.Scale = 2; protected override void OnAppearing() { base.OnAppearing(); Title = \"a\"; }", true, TestName = "DerivedPageThatChangesTheUI_RunsOnAppearingOfItsBasePage")]
	public void DerivedPageOfAPageThatRunsOnAppearing_RunsItOnlyWhenRepeatingItIsSafe(string members, bool runsAgain)
	{
		// Act
		var (problems, generated) = Generate($$"""
			[RebuildOnHotReload] partial class BasePage : ContentPage { readonly Label _status = new(); protected BasePage() => Content = _status; protected override void OnAppearing() => _status.Text = "a"; }
			[RebuildOnHotReload] partial class Page : BasePage { readonly Model _model = new(); {{members}} }
			""");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.__RebuildContent_Demo_BasePage_").And.Not.Contain("base.__RebuildContent("));
			Assert.That(generated.Contains("this.OnAppearing();", StringComparison.Ordinal), Is.EqualTo(runsAgain));
		});
	}

	[Test]
	public void DerivedPageThatIsNotPartialAndFillsTheViewOfItsBasePage_HasToBecomePartial()
	{
		// Act
		var result = Analyze(Compile($"{basePage}[RebuildOnHotReload] class Page : BasePage {{ protected override void OnAppearing() => Header.Text = \"a\"; }}"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Copy, Is.Null);
			Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.NotPartial));
		});
	}

	// The warning on the base page is enough
	[Test]
	public void DerivedPageThatFillsTheViewOfAPageWithAWarning_HasNothingToReport()
	{
		// Act
		var result = Analyze(Compile("[RebuildOnHotReload] class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] class Page : BasePage { protected override void OnAppearing() => Content.Scale = 1; }"));

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	[Test]
	public void DerivedPageThatFillsTheContentOfAPageInAnotherAssembly_RunsOnAppearingAgain()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"{usings}\n{basePage}".Replace("partial class BasePage", "public partial class BasePage", StringComparison.Ordinal), "Library.cs", debugOptions)]);
		using var assembly = new MemoryStream();
		var emitted = GeneratorTestHost.Run(library, debugOptions).Output.Emit(assembly);
		var page = GeneratorTestHost.Parse("using CommunityToolkit.Maui.Markup;\nnamespace Demo;\n[RebuildOnHotReload] partial class Page : BasePage { protected override void OnAppearing() => Content.Scale = 1; }", "Page.cs", debugOptions);

		// Act
		var (problems, generated) = Generate(GeneratorTestHost.CreateCompilation("App", [page], [MetadataReference.CreateFromImage(assembly.ToArray())]));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(emitted.Success, Is.True, string.Join("\n", emitted.Diagnostics));
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.__RebuildContent_Demo_BasePage_").And.Contain("this.OnAppearing();"));
		});
	}

	static IEnumerable<TestCaseData> PagesThatUseARebuiltView()
	{
		yield return Page("OutArgument", """
			readonly RefreshView _refreshView;
			public Page() => Content = new RefreshView().Assign(out _refreshView);
			protected override void OnAppearing() { base.OnAppearing(); _refreshView.IsRefreshing = true; }
			""");
		yield return Page("AssignmentInTheConstructor", """
			readonly Image _image;
			public Page() { _image = new Image(); Content = new Grid { _image }; }
			protected override async void OnAppearing() => await _image.FadeToAsync(1);
			""");
		yield return Page("FieldWithAnInitializer", """
			readonly Label _balanceLabel = new();
			public Page() => Content = new Grid { _balanceLabel };
			protected override void OnAppearing() => _balanceLabel.Text = "1";
			""");
		yield return Page("AssignmentInAMethodThatTheConstructorCalls", """
			Label? _nameLabel;
			public Page() => Build();
			void Build() { _nameLabel = new Label(); Content = _nameLabel; }
			protected override void OnAppearing() => _nameLabel?.Focus();
			""");
		yield return Page("Content", """
			public Page() => Content = new RefreshView();
			protected override void OnAppearing() { base.OnAppearing(); if (Content is RefreshView refreshView) { refreshView.IsRefreshing = true; } }
			""");
		yield return Page("ContentThatOnAppearingReplaces", """
			readonly Model _model = new();
			public Page() => Content = new ActivityIndicator();
			protected override async void OnAppearing() { await _model.LoadAsync(); Content = new Label(); }
			""");
		yield return Page("ViewAfterAnAwait", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override async void OnAppearing() { await _model.LoadAsync(); _label.Text = "a"; }
			""");
		yield return Page("ViewInALambda", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => Dispatcher.Dispatch(() => _label.Text = "a");
			""");
		yield return Page("ViewInAMethodThatAMethodCalls", """
			readonly VerticalStackLayout _friends = new();
			public Page() => Content = _friends;
			protected override async void OnAppearing() => await Task.Run(() => LoadFriends());
			async Task LoadFriends() { await Task.Delay(1); ShowFriends("a"); }
			void ShowFriends(string name) => _friends.Add(new Label { Text = name });
			""");
		yield return Page("ViewInAMethodThatIsHandedOver", """
			readonly VerticalStackLayout _friends = new();
			public Page() => Content = _friends;
			protected override void OnAppearing() { Task.Run(LoadFriends).Wait(); MainThread.BeginInvokeOnMainThread(this.ShowFriends); }
			async Task LoadFriends() => await Task.Delay(1);
			void ShowFriends() => _friends.Add(new Label());
			""");
		yield return Page("ViewInAnEventHandler", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => _model.Loaded += OnLoaded;
			protected override void OnDisappearing() => _model.Loaded -= OnLoaded;
			void OnLoaded(object? sender, EventArgs args) => _label.Text = "a";
			""");
		yield return Page("ViewInALocalFunction", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { MainThread.BeginInvokeOnMainThread(Show); void Show() => _label.Text = "a"; }
			""");
		yield return Page("ViewThroughAProperty", """
			readonly Label _label = new();
			public Page() => Content = _label;
			Label Status => _label;
			protected override void OnAppearing() => Status.Text = "a";
			""");
		yield return Page("ViewThatAMethodGets", """
			readonly Grid _titleGrid = new();
			public Page() { NavigationPage.SetTitleView(this, _titleGrid); Content = new Grid { new Label { BindingContext = _titleGrid } }; }
			protected override void OnAppearing() { NavigationPage.SetTitleView(this, null); NavigationPage.SetTitleView(this, _titleGrid); }
			""");
		yield return Page("ViewOfTheViewModel", """
			readonly Model _model;
			public Page(Model model) { _model = model; _model.EnginePage = new Border(); Content = new Grid { _model.EnginePage }; }
			protected override void OnAppearing() { if (_model.EnginePage is Border border) { border.Content = new Label(); } }
			""");
		yield return Page("CollectionThatTheMethodCreates", """
			ObservableCollection<string> _names = [];
			public Page() => Build();
			void Build() { _names = []; Content = new CollectionView { ItemsSource = _names }; }
			protected override void OnAppearing() => _names.Add("a");
			""");
		yield return Page("MethodThatTheConstructorCallsWithAnotherArgument", """
			readonly Label _label = new();
			public Page() { Content = _label; Show("Loading"); }
			void Show(string text) => _label.Text = text;
			protected override void OnAppearing() => Show("Loaded");
			""");
		yield return new TestCaseData("abstract class BasePage : ContentPage { protected override void OnAppearing() => Content.Scale = 1; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Label(); }").SetArgDisplayNames("OnAppearingOfTheBasePage");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ public Page() => Content.Scale = 2; protected override void OnAppearing() => Header.Text = \"a\"; }}").SetArgDisplayNames("ViewOfTheBasePage");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ protected override void OnAppearing() => Header.Text = \"a\"; }}").SetArgDisplayNames("InheritedRebuild");
	}

	static IEnumerable<TestCaseData> PagesThatUseNoRebuiltView()
	{
		yield return Page("NoOnAppearing", "readonly Label _label = new(); public Page() => Content = _label;");
		yield return Page("ViewModelOnly", """
			readonly Model _model;
			public Page(Model model) { BindingContext = _model = model; Content = new Label(); }
			protected override async void OnAppearing() { base.OnAppearing(); await _model.LoadAsync(); Title = "a"; }
			""");
		yield return Page("AnalyticsOnly", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { base.OnAppearing(); Console.WriteLine($"{nameof(Page)} {nameof(_label)}"); }
			""");
		yield return Page("StateThatTheMethodOnlyAssignsAgain", """
			readonly Model _model = new();
			public Page() => Build();
			void Build() { BindingContext = _model; Content = new Label(); }
			protected override async void OnAppearing() => await ((Model)BindingContext).LoadAsync();
			""");
		yield return Page("NumberThatIsAssignedAgain", """
			readonly double _spacing = 10;
			public Page() => Content = new Grid { RowSpacing = _spacing };
			protected override void OnAppearing() => Console.WriteLine(_spacing);
			""");
		yield return Page("ViewThatTheUIDoesNotUse", """
			readonly Label _popup = new();
			public Page() => Content = new Label();
			protected override void OnAppearing() => _popup.Text = "a";
			""");
		yield return Page("ViewThatThePageGets", """
			readonly Label _header;
			public Page(Label header) { _header = header; Content = new Grid { _header }; }
			protected override void OnAppearing() => _header.Text = "a";
			""");
		yield return Page("OnAppearingThatBuildsTheSameUI", """
			Label? _label;
			public Page() { }
			void Build() { _label = new Label(); Content = _label; }
			protected override void OnAppearing() { base.OnAppearing(); Build(); }
			""");
		yield return Page("HandlerWithTheNameOfTheMethod", """
			readonly Label _label = new();
			public Page() { Content = _label; Appearing += OnAppearing; }
			void OnAppearing(object? sender, EventArgs args) => _label.Text = "a";
			""");
		yield return new TestCaseData("[RebuildOnHotReload] partial class Page : ContentView { readonly Label _label = new(); public Page() => Content = _label; public void OnAppearing() => _label.Text = \"a\"; }").SetArgDisplayNames("ViewWithAMethodOfThatName");
	}

	static IEnumerable<TestCaseData> PagesThatAddAHandlerForever()
	{
		yield return Page("HandlerThatRemovesItself", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override async void OnAppearing() { await _label.FadeToAsync(1); _model.Loaded += OnLoaded; if (_model.IsLoggedIn) { _model.Loaded -= OnLoaded; } }
			void OnLoaded(object? sender, EventArgs args) => _model.Loaded -= OnLoaded;
			""");
		yield return Page("Lambda", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => _model.Loaded += (sender, args) => _label.Text = "a";
			protected override void OnDisappearing() => _model.Loaded -= (sender, args) => _label.Text = "a";
			""");
		yield return Page("AnotherHandlerIsRemoved", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { _label.Text = "a"; Subscribe(_model); }
			protected override void OnDisappearing() => _model.Loaded -= OnUnloaded;
			void Subscribe(Model model) => model.Loaded += OnLoaded;
			void OnLoaded(object? sender, EventArgs args) { }
			void OnUnloaded(object? sender, EventArgs args) { }
			""");
		yield return Page("ObjectThatAMethodReturns", """
			static readonly Model shared = new();
			readonly Label _label = new();
			Model? _model;
			public Page() => Content = _label;
			protected override void OnAppearing() { _model = GetModel(); _model.Loaded += (sender, args) => _label.Text = "a"; }
			static Model GetModel() => shared;
			""");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ readonly Model _model = new(); protected override void OnAppearing() => _model.Loaded += (sender, args) => Header.Text = \"a\"; }}").SetArgDisplayNames("InheritedRebuild");
	}

	static IEnumerable<TestCaseData> PagesThatRemoveTheirHandler()
	{
		yield return Page("BehindANullConditional", """
			readonly Model? _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { _label.Text = "a"; _model!.Loaded += OnLoaded; }
			protected override void OnDisappearing() => _model?.Loaded -= OnLoaded;
			void OnLoaded(object? sender, EventArgs args) { }
			""");
		yield return Page("InAMethodThatOnDisappearingCalls", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { _label.Text = "a"; _model.Loaded += OnLoaded; }
			protected override void OnDisappearing() => Unsubscribe(_model);
			void Unsubscribe(Model model) => model.Loaded -= OnLoaded;
			void OnLoaded(object? sender, EventArgs args) { }
			""");
		yield return Page("BeforeTheyAddIt", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { _label.Text = "a"; if (BindingContext is Model model) { model.Loaded -= OnLoaded; model.Loaded += OnLoaded; } }
			void OnLoaded(object? sender, EventArgs args) { }
			""");
		yield return Page("WithTheRebuiltView", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => _label.SizeChanged += (sender, args) => Console.WriteLine(_label.Height);
			""");
		yield return Page("WithAViewThatOnAppearingCreates", """
			readonly VerticalStackLayout _badges = new();
			public Page() => Content = _badges;
			protected override void OnAppearing() { _badges.Clear(); var badge = new Button().Text("a"); badge.Clicked += (sender, args) => badge.Text = "b"; _badges.Add(badge); }
			""");
		yield return Page("WithAViewThatOnAppearingCreatesInsideAnotherCall", """
			readonly VerticalStackLayout _badges = new();
			public Page() => Content = _badges;
			protected override void OnAppearing() { _badges.Clear(); _badges.Add(new Button().Invoke(badge => badge.Clicked += (sender, args) => badge.Text = "b")); }
			""");
		yield return Page("WithAViewThatOnAppearingAssigns", """
			readonly VerticalStackLayout _badges = new();
			Button? _badge;
			public Page() => Content = _badges;
			protected override void OnAppearing() { _badges.Clear(); _badge = new Button(); _badge.Clicked += (sender, args) => _badge.Text = "b"; _badges.Add(_badge); }
			""");
	}

	static IEnumerable<TestCaseData> PagesThatFillANewViewInOnSizeAllocated()
	{
		yield return Page("MethodThatItCalls", """
			readonly Label _label = new();
			readonly Grid _root = new();
			public Page() => Content = new Grid { _root, _label };
			protected override void OnSizeAllocated(double width, double height) { UpdateLayout(); base.OnSizeAllocated(width, height); }
			void UpdateLayout() { _root.Clear(); _root.Add(new Label()); }
			protected override void OnAppearing() => _label.Text = "a";
			""");
		yield return new TestCaseData("abstract class BasePage : ContentPage { protected override void OnSizeAllocated(double width, double height) => Content.WidthRequest = width; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Label(); protected override void OnAppearing() => Content.Scale = 1; }").SetArgDisplayNames("OnSizeAllocatedOfTheBasePage");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ protected override void OnSizeAllocated(double width, double height) => Header.WidthRequest = width; protected override void OnAppearing() => Header.Text = \"a\"; }}").SetArgDisplayNames("InheritedRebuild");
	}

	static IEnumerable<TestCaseData> PagesWhoseOnSizeAllocatedUsesNoNewView()
	{
		yield return Page("ViewModelOnly", """
			readonly Model _model = new();
			public Page() => Content = new Label();
			protected override void OnSizeAllocated(double width, double height) { base.OnSizeAllocated(width, height); _model.IsLoggedIn = width > 600; }
			""");
		yield return Page("MethodThatTheConstructorCalls", """
			public Page() => Build();
			void Build() => Content = new Label();
			protected override void OnSizeAllocated(double width, double height) => Build();
			""");
	}

	static string HideHashes(string generated) => Regex.Replace(generated, "_[0-9a-f]{8}", "_#");

	// RxMAUI has such a base page
	static string GetPageThatBuildsInOnHandlerChanging(string build, string cleanUp) => $$"""
		abstract class SubscribingPage : ContentPage
		{
			protected abstract void Build();
			protected abstract void Subscribe();
			protected void Unsubscribe() { }
			protected override void OnHandlerChanging(HandlerChangingEventArgs args) { base.OnHandlerChanging(args); {{cleanUp}} {{build}} }
		}

		[RebuildOnHotReload]
		partial class Page : SubscribingPage
		{
			Slider? _red;
			protected override void Build() => Content = new Slider().Assign(out _red);
			protected override void Subscribe() => _red?.Focus();
		}
		""";

	static string GetPageWithTokenSource(string field, string getSource, string onDisappearing) => $$"""
		[RebuildOnHotReload]
		partial class Page : ContentPage
		{
			{{field}}
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override async void OnAppearing() { base.OnAppearing(); {{getSource}} while (!_source.IsCancellationRequested) { await Task.Delay(1, _source.Token); _label.TranslationX++; } }
			protected override async void OnDisappearing() { base.OnDisappearing(); {{onDisappearing}} }
		}
		""";

	static TestCaseData Page(string name, string members) => new TestCaseData($"[RebuildOnHotReload] partial class Page : ContentPage\n{{\n{members}\n}}").SetArgDisplayNames(name);

	static CSharpCompilation Compile(string declarations) => GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse($"{usings}\n{declarations}\n", "Page.cs", debugOptions)]);

	static (ImmutableArray<Diagnostic> Problems, string GeneratedPage) Generate(string declarations) => Generate(Compile(declarations));

	static (ImmutableArray<Diagnostic> Problems, string GeneratedPage) Generate(CSharpCompilation compilation, string hintNamePrefix = "Demo.Page_")
	{
		var (output, run) = GeneratorTestHost.Run(compilation, debugOptions);
		var sources = run.Results.SelectMany(static generator => generator.GeneratedSources).Where(source => source.HintName.StartsWith(hintNamePrefix, StringComparison.Ordinal));

		return ([.. output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)], string.Join("\n", sources.Select(static source => source.SourceText)).ReplaceLineEndings("\n"));
	}

	static RebuildResult Analyze(Compilation compilation)
	{
		var type = compilation.GetSymbolsWithName("Page", SymbolFilter.Type).OfType<INamedTypeSymbol>().First();

		return RebuildAnalysis.Analyze(type, compilation, CancellationToken.None);
	}
}