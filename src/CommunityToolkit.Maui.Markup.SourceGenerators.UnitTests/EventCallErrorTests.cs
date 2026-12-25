using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// Calls that must not compile, such as the On<Event> calls that the docs' "When a handler doesn't compile" explains. None of them may bind to something else instead.
[TestFixture]
class EventCallErrorTests
{
	[TestCase("button.OnClicked(clickedButton => Refresh());", "CS1593", TestName = "One parameter for an event without data")]
	[TestCase("this.OnAppearing(page => Refresh());", "CS1501", TestName = "One parameter for an event without data, with this")]
	[TestCase("button.OnClicked(RefreshAsync);", "CS1503", TestName = "Method with an optional parameter")]
	[TestCase("this.OnAppearing(RefreshAsync);", "CS1501", TestName = "Method with an optional parameter, with this")]
	[TestCase("button.OnClicked(SaveAsync);", "CS0407", TestName = "Method that returns a ValueTask")]
	[TestCase("button.OnClicked(SaveForAsync);", "CS1503", TestName = "Method with parameters that returns a ValueTask")]
	[TestCase("new Border().OnBindingContextChanged(ShowItem);", "CS1503", TestName = "Method that takes the binding context, without type arguments")]
	[TestCase("EventHandler handleClicked = (_, _) => Refresh(); button.OnClicked(handleClicked);", "CS1503", TestName = "EventHandler variable")]
	[TestCase("button.OnClicked((object? sender, EventArgs e) => Refresh());", "CS0029", TestName = "Lambda that declares the sender as object")]
	[TestCase("button.OnClicked((object? sender, EventArgs e) => { Refresh(); });", "CS1643", TestName = "Lambda with a block that declares the sender as object")]
	[TestCase("new WebView().OnNavigating((object? sender, WebNavigatingEventArgs e) => { Refresh(); });", "CS0311", TestName = "Lambda that declares the sender as object, for an event without async methods")]
	[TestCase("new Label().OnClicked(() => Refresh());", "CS0029", TestName = "Control without the event")]
	[TestCase("new Label().OnClicked(() => { Refresh(); });", "CS1643", TestName = "Control without the event, lambda with a block")]
	[TestCase("button.OnNavigating(async e => await RefreshAsync());", "CS0311", TestName = "Control without the event, async lambda for one of several events of that name")]
	[TestCase("OnAppearing(() => Refresh());", "CS1501", TestName = "Protected method of the same name, without this")]
	[TestCase("OnNavigatedTo(e => Refresh());", "CS1660", TestName = "Protected method with a parameter, without this")]
	[TestCase("OnLoaded(() => Refresh());", "CS0103", TestName = "No method of the same name, without this")]
	// .NET MAUI throws ArgumentNullException when a group is set on a view that isn't a layout
	[TestCase("new ContentView().RadioButtonGroupName(\"size\");", "CS0311", TestName = "Radio button group name on a view that isn't a layout")]
	[TestCase("new Border().RadioButtonGroupSelectedValue(1);", "CS0311", TestName = "Radio button group value on a view that isn't a layout")]
	public void Call_DoesNotCompile(string call, string expectedError)
	{
		// Arrange
		var page = GeneratorTestHost.Parse($$"""
			#nullable enable
			using System;
			using System.Threading;
			using System.Threading.Tasks;
			using CommunityToolkit.Maui.Markup;
			using Microsoft.Maui.Controls;

			class SearchPage : ContentPage
			{
				void Build(Button button)
				{
					{{call}}
				}

				void Refresh() { }

				Task RefreshAsync(CancellationToken token = default) => Task.CompletedTask;

				ValueTask SaveAsync() => ValueTask.CompletedTask;

				ValueTask SaveForAsync(Button button, EventArgs e) => ValueTask.CompletedTask;

				void ShowItem(Border border, string item) { }
			}
			""", "SearchPage.cs");

		// Act
		var errors = GeneratorTestHost.CreateCompilation("App", [page]).GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error).Select(static diagnostic => diagnostic.Id);

		// Assert
		Assert.That(errors, Has.Member(expectedError));
	}
}