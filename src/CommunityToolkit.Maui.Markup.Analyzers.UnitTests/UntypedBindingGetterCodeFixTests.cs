using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UntypedBindingGetterCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class UntypedBindingGetterCodeFixTests
{
	const string usings =
		"""
		#nullable enable
		using System;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		""";

	// From GitTrends (InformationButton, CircleImage) and FocusFriends (SettingsPage, BalanceDisplay)
	[TestCase(
		"""
		new Label()
					.Bind(Label.TextProperty,
						getter: static label => label.Text,
						source: this)
		""",
		"""
		new Label()
					.Bind(Label.TextProperty,
						getter: static (InformationButton label) => label.Text,
						source: this)
		""")]
	[TestCase(
		"""
		new Label()
					.Bind(Label.TextProperty,
						getter: static (settingsPage) => settingsPage.IsLoggedIn,
						convert: static (bool isLoggedIn) => isLoggedIn ? "Logout" : "Login",
						source: this)
		""",
		"""
		new Label()
					.Bind(Label.TextProperty,
						getter: static (InformationButton settingsPage) => settingsPage.IsLoggedIn,
						convert: static (bool isLoggedIn) => isLoggedIn ? "Logout" : "Login",
						source: this)
		""")]
	[TestCase(
		"""
		new Label()
					.Bind(Label.FontSizeProperty,
						getter: static label => label.Text,
						source: this,
						convert: text => text?.Length ?? 0)
		""",
		"""
		new Label()
					.Bind(Label.FontSizeProperty,
						getter: static (InformationButton label) => label.Text,
						source: this,
						convert: text => text?.Length ?? 0)
		""")]
	[TestCase(
		"""new Label().Bind(Label.TextProperty, static /* the title */ label /* of the button */ => label.Text, source: this)""",
		"""new Label().Bind(Label.TextProperty, static /* the title */ (InformationButton label) /* of the button */ => label.Text, source: this)""")]
	[TestCase(
		"""new Label().BindTapGesture(static button => button.Save, source: this, parameterGetter: static item => item.IsPassword, parameterSource: new Entry())""",
		"""new Label().BindTapGesture(static (InformationButton button) => button.Save, source: this, parameterGetter: static (Entry item) => item.IsPassword, parameterSource: new Entry())""")]
	[TestCase(
		"""new Label().BindTapGesture(static (InformationButton button) => button.Save, parameterGetter: static item => item.IsPassword, parameterSource: new Entry())""",
		"""new Label().BindTapGesture(static (InformationButton button) => button.Save, parameterGetter: static (Entry item) => item.IsPassword, parameterSource: new Entry())""")]
	[TestCase(
		"""new Button().BindCommand(static (InformationButton button) => button.Save, parameterGetter: static entry => entry.Text, parameterSource: new Entry())""",
		"""new Button().BindCommand(static (InformationButton button) => button.Save, parameterGetter: static (Entry entry) => entry.Text, parameterSource: new Entry())""")]
	[TestCase(
		"""TypedBindingExtensions.Bind(new Label(), Label.TextProperty, static label => label.Text, source: this)""",
		"""TypedBindingExtensions.Bind(new Label(), Label.TextProperty, static (InformationButton label) => label.Text, source: this)""")]
	public async Task UntypedGetter_IsGivenTheSourcesType(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyFix(CreateSource("{|#0:" + call + "|};"), 1, CreateSource(fixedCall + ";"));
	}

	[Test]
	public async Task UntypedGetter_OfATypeFromAnotherNamespace_AddsTheUsing()
	{
		// Arrange
		const string source =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			namespace Sample;

			class Views
			{
				Label Create() => {|#0:new Label().Bind(Label.TextProperty, static vm => vm.Name, source: Models.Provider.Current)|};
			}
			""";
		const string fixedSource =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Models;

			namespace Sample;

			class Views
			{
				Label Create() => new Label().Bind(Label.TextProperty, static (ViewModel vm) => vm.Name, source: Models.Provider.Current);
			}
			""";
		const string models =
			"""
			namespace Models;

			internal class ViewModel
			{
				public string Name { get; set; } = "";
			}

			internal static class Provider
			{
				public static ViewModel Current { get; } = new();
			}
			""";

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source, models], [Obsolete(0)], [fixedSource, models]);
	}

	[Test]
	public async Task UntypedGetter_WhoseNewUsingWouldMakeAnotherNameAmbiguous_IsGivenTheQualifiedType([Values] bool treatsWarningsAsErrors)
	{
		// Arrange
		const string source =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;
			using Sample.ViewModels;

			namespace Sample.Views;

			class ProfileView : ContentView
			{
				public ProfileView(ProfileViewModel vm) => Content = new VerticalStackLayout
				{
					new Image(),
					{|#0:new Label().Bind(Label.TextProperty, static person => person.Name, source: vm.Person)|},
					{|#1:new Entry().Bind(Entry.PlaceholderProperty, static person => person.Name, source: vm.Person)|}
				};
			}
			""";
		const string viewModels = "#nullable enable\nnamespace Sample.ViewModels; internal class ProfileViewModel { public Sample.Data.Person Person { get; } = new(); }";
		const string models = "#nullable enable\nnamespace Sample.Data; internal class Person { public string Name { get; set; } = \"\"; } internal class Image { }";

		var fixedSource = source
			.Replace("{|#0:", string.Empty, StringComparison.Ordinal)
			.Replace("{|#1:", string.Empty, StringComparison.Ordinal)
			.Replace("|}", string.Empty, StringComparison.Ordinal)
			.Replace("static person =>", "static (Data.Person person) =>", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source, viewModels, models], [Obsolete(0, treatsWarningsAsErrors), Obsolete(1, treatsWarningsAsErrors)], [fixedSource, viewModels, models], treatsWarningsAsErrors: treatsWarningsAsErrors);
	}

	[Test]
	public async Task FixAll_ChainedCallsInTwoFiles_FixesEveryCall()
	{
		// Arrange
		var source = CreateSource("""{|#0:{|#1:new Label().Bind(Label.TextProperty, static label => label.Text, source: this)|}.Bind(Label.FontFamilyProperty, static (label) => label.Text, source: this)|};""");
		var fixedSource = CreateSource("""new Label().Bind(Label.TextProperty, static (InformationButton label) => label.Text, source: this).Bind(Label.FontFamilyProperty, static (InformationButton label) => label.Text, source: this);""");
		const string otherSource =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class OtherViews
			{
				Label Create(Entry entry) => {|#2:new Label().Bind(Label.TextProperty, static x => x.Text, source: entry)|};
			}
			""";
		const string fixedOtherSource =
			"""
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class OtherViews
			{
				Label Create(Entry entry) => new Label().Bind(Label.TextProperty, static (Entry x) => x.Text, source: entry);
			}
			""";

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source, otherSource], [Obsolete(0), Obsolete(1), Obsolete(2)], [fixedSource, fixedOtherSource]);
	}

	[Test]
	public async Task UntypedGetter_AfterACallThatDoesNotCompile_IsStillFixed()
	{
		// Arrange
		var source = CreateSource("""{|#0:new Label().Bind(Label.TextProperty, nameof({|#1:Missing|})).Bind(Label.FontFamilyProperty, static label => label.Text, source: this)|};""");
		var fixedSource = CreateSource("""new Label().Bind(Label.TextProperty, nameof({|#1:Missing|})).Bind(Label.FontFamilyProperty, static (InformationButton label) => label.Text, source: this);""");
		var missing = DiagnosticResult.CompilerError("CS0103").WithLocation(1);

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source], [Obsolete(0), missing], [fixedSource], [missing]);
	}

	[Test]
	public async Task UntypedGetter_OfAnAnonymousType_HasNoFix()
	{
		// Arrange
		var source = CreateSource("""{|#0:new Label().Bind(Label.TextProperty, static x => x.Name, source: new { Name = "" })|};""");

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source], [Obsolete(0)], [source], [Obsolete(0)]);
	}

	// The type can infer a typed binding but writing it is an error, so the fix would leave a call that doesn't compile
	[Test]
	public async Task UntypedGetter_OfATypeThatIsAnErrorToName_HasNoFix([Values] bool treatsWarningsAsErrors)
	{
		// Arrange
		var source = CreateSource("""{|#0:new Label().Bind(Label.TextProperty, static x => x.Name, source: Previews.Current)|};""");
		const string previews =
			"""
			#pragma warning disable APP001
			[System.Diagnostics.CodeAnalysis.Experimental("APP001")]
			class PreviewViewModel
			{
				public string Name { get; set; } = "";
			}

			static class Previews
			{
				public static PreviewViewModel Current => null!;
			}
			""";

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source, previews], [Obsolete(0, treatsWarningsAsErrors)], [source, previews], [Obsolete(0, treatsWarningsAsErrors)], treatsWarningsAsErrors);
	}

	// By position the typed call would pass "{0}" as converterParameter, so the getter can't get a type without changing the call
	[TestCase("""{|#0:new Label().Bind(Label.TextProperty, static label => label.Text, null, BindingMode.OneWay, static (string? text, object? parameter) => text, null, "{0}", this)|};""", TestName = "UntypedGetter_InACallOnlyAnObsoleteSignatureTakes_HasNoFix")]
	[TestCase("""{|#0:new Label().Bind(Label.TextProperty, static text => text.Length, null, BindingMode.OneWay, static (int length, object? parameter) => length, null, "{0}", "source")|};""", TestName = "UntypedGetter_WhoseTypeWouldMoveTheStringSource_HasNoFix")]
	public async Task UntypedGetter_WhoseFixWouldChangeTheCall_HasNoFix(string expression)
	{
		// Arrange
		var source = CreateSource(expression);

		// Act & Assert
		await VerifyCompilerWarningCodeFixAsync([source], [Obsolete(0)], [source], [Obsolete(0)]);
	}

	static async Task VerifyFix(string source, int diagnostics, string fixedSource)
		=> await VerifyCompilerWarningCodeFixAsync([source], [.. Enumerable.Range(0, diagnostics).Select(static location => Obsolete(location))], [fixedSource]);

	static DiagnosticResult Obsolete(int location, bool isTreatedAsError = false)
		=> new DiagnosticResult("MCTM104", isTreatedAsError ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning).WithLocation(location);

	static string CreateSource(string expression) => usings +
		$$"""
		class InformationButton : ContentView
		{
			public string? Text { get; set; }
			public bool IsLoggedIn { get; set; }
			public ICommand Save { get; } = new Command(static () => { });

			void Create()
			{
				_ = {{expression}}
			}
		}
		""";
}