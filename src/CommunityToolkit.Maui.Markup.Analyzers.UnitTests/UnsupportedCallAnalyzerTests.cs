using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ShellCallSources;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.UnsupportedCallSources;
using VerifyAsyncDelegate = System.Func<string, string?, Microsoft.CodeAnalysis.Testing.DiagnosticResult[], System.Threading.Tasks.Task>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class UnsupportedCallAnalyzerTests
{
	static readonly VerifyAsyncDelegate verifyAsync = UnsupportedCallSources.VerifyAsync;

	// When .NET MAUI fixes one of these methods, its row has to go, or the analyzer warns about a call that works
	[Test]
	public void FindCalls_IsOpenOnMacCatalyst_AreTheOnesThatTheListWasMadeFrom()
	{
		// Arrange
		var readInMaui = new Dictionary<string, (string Method, string[] Calls)>
		{
			["DatePicker"] = ("SyncOpenState",
			[
				"DatePickerHandler.SetVirtualOpenState",
				"Object.GetType",
				"Type.GetTypeFromHandle",
				"Type.op_Equality",
				"UIControl.get_Enabled",
				"UIResponder.BecomeFirstResponder",
				"UIResponder.ResignFirstResponder",
				"UIResponder.get_IsFirstResponder",
				"UIView.get_UserInteractionEnabled",
				"generic type.get_PlatformView"
			]),
			["Picker"] = ("MapIsOpen", ["IPickerHandler.get_PlatformView", "PickerExtensions.UpdateIsOpen"]),
			["TimePicker"] = ("MapIsOpen", [])
		};

		// Act
		var calls = readInMaui.ToDictionary(static row => row.Key, static row => MauiPlatformCode.FindCalls("maccatalyst", $"{row.Key}Handler", row.Value.Method).ToArray());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(UnsupportedCall.All.Select(static call => call.ControlName), Is.EquivalentTo(readInMaui.Keys), "Each row of UnsupportedCall.All needs the calls that .NET MAUI makes for it.");

			foreach (var (control, (method, expectedCalls)) in readInMaui)
			{
				Assert.That(calls[control], Is.EqualTo(expectedCalls), $"{control}Handler.{method} changed in .NET MAUI. Read it again, and remove the row of UnsupportedCall.All that .NET MAUI fixed.");
			}
		}
	}

	[TestCase("datePicker", "true", "DatePicker")]
	[TestCase("datePicker", "false", "DatePicker")]
	[TestCase("timePicker", "true", "TimePicker")]
	[TestCase("timePicker", "false", "TimePicker")]
	[TestCase("picker", "false", "Picker")]
	// A variable, a field, a property or a constant
	[TestCase("datePicker", "shouldOpen", "DatePicker")]
	[TestCase("datePicker", "isAdmin", "DatePicker")]
	[TestCase("timePicker", "IsExpanded", "TimePicker")]
	[TestCase("datePicker", "opened", "DatePicker")]
	[TestCase("timePicker", "!shouldOpen", "TimePicker")]
	[TestCase("picker", "closed", "Picker")]
	[TestCase("picker", "default", "Picker")]
	public async Task Analyze_DoesNothingOnMacCatalyst_ReportsItInTheBuildsThatRunThere(string receiver, string value, string type)
	{
		// Arrange
		var source = CreatePage($"{receiver}.{{|#0:IsOpen|}}({value});");

		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await verifyAsync(symbol is null or "MACCATALYST" ? source : RemoveMarkup(source), symbol, symbol is null or "MACCATALYST" ? [DoesNothing(value, type)] : []);
		}
	}

	// true opens a Picker's list, and a variable can be true
	[TestCase("picker.IsOpen(true);")]
	[TestCase("picker.IsOpen(opened);")]
	[TestCase("picker.IsOpen(shouldOpen);")]
	[TestCase("picker.IsOpen(isAdmin);")]
	[TestCase("picker.IsOpen(IsExpanded);")]
	// An app's subclass can have a handler that opens it
	[TestCase("new ArrivalDatePicker().IsOpen(true);")]
	[TestCase("new ArrivalDatePicker().IsOpen(false);")]
	[TestCase("new ArrivalDatePicker().IsOpen(shouldOpen);")]
	[TestCase("new WakeUpTimePicker().IsOpen(true);")]
	[TestCase("new WakeUpTimePicker().IsOpen(shouldOpen);")]
	[TestCase("new RoomPicker().IsOpen(false);")]
	// A binding also tells the view model what the user did
	[TestCase("datePicker.Bind(DatePicker.IsOpenProperty, static (BookingPage page) => page.IsExpanded);")]
	[TestCase("timePicker.Bind(TimePicker.IsOpenProperty, static (BookingPage page) => page.IsExpanded);")]
	[TestCase("picker.Bind(Picker.IsOpenProperty, static (BookingPage page) => page.IsExpanded);")]
	// Not Markup's method
	[TestCase("datePicker.IsOpen = true;")]
	[TestCase("datePicker.IsOpen(true, \"Arrival\");")]
	public async Task Analyze_CallThatWorks_ReportsNothing(string code)
	{
		// Arrange
		var source = CreatePage(code) + """


			static class PopoverExtensions
			{
				public static DatePicker IsOpen(this DatePicker datePicker, bool isOpen, string title) => datePicker;
			}
			""".ReplaceLineEndings("\n");

		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await verifyAsync(source, symbol, []);
		}
	}

	[TestCase("if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst()) { } else { datePicker.IsOpen(true); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst()) { return; }\ndatePicker.IsOpen(true);")]
	[TestCase("if (OperatingSystem.IsMacCatalyst() is false) { timePicker.IsOpen(true); }")]
	[TestCase("if (OperatingSystem.IsAndroid() || OperatingSystem.IsWindows()) { picker.IsOpen(false); }")]
	[TestCase("if (OperatingSystem.IsIOS() && !OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); }")]
	[TestCase("if (!OperatingSystem.IsMacCatalyst() && shouldOpen) { datePicker.IsOpen(true); }")]
	[TestCase("_ = OperatingSystem.IsMacCatalyst() ? datePicker : datePicker.IsOpen(true);")]
	[TestCase("if (!OperatingSystem.IsMacCatalyst()) { new Button().OnClicked((_, _) => datePicker.IsOpen(true)); }")]
	[TestCase("new Button().OnClicked((_, _) => { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } });")]
	[TestCase("datePicker.IsOpen(!OperatingSystem.IsMacCatalyst());")]
	[TestCase("datePicker.IsOpen(!OperatingSystem.IsMacCatalyst() && shouldOpen);")]
	[TestCase("timePicker.IsOpen(shouldOpen && !OperatingSystem.IsMacCatalyst());")]
	[TestCase("datePicker.IsOpen(OperatingSystem.IsMacCatalyst() ? false : true);")]
	[TestCase("datePicker.IsOpen(!OperatingSystem.IsMacCatalyst() ? shouldOpen : false);")]
	[TestCase("timePicker.IsOpen(OperatingSystem.IsAndroid() || OperatingSystem.IsWindows());")]
	[TestCase("datePicker.IsOpen(OperatingSystem.IsAndroid());")]
	[TestCase("if (!OperatingSystem.IsMacCatalyst()) { try { Console.WriteLine(); } finally { datePicker.IsOpen(true); } }")]
	[TestCase("try { Console.WriteLine(); } catch { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } }")]
	[TestCase("try { Console.WriteLine(); } finally { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } }")]
	// On Mac Catalyst, nothing in the try can throw
	[TestCase("try { if (OperatingSystem.IsMacCatalyst()) { return; } Console.WriteLine(); } catch { datePicker.IsOpen(false); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst() != true) { datePicker.IsOpen(true); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst() is not true) { datePicker.IsOpen(true); }")]
	[TestCase("if (OperatingSystem.IsMacCatalyst() != false) { return; } datePicker.IsOpen(true);")]
	[TestCase("datePicker.IsOpen(OperatingSystem.IsMacCatalyst() != true);")]
	[TestCase("if (false == OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); }")]
	[TestCase("datePicker.IsOpen(true != OperatingSystem.IsMacCatalyst());")]
	public async Task Analyze_LimitedWithOperatingSystem_ReportsNothing(string code)
	{
		// Arrange
		var source = CreatePage(code);

		foreach (var symbol in PlatformSymbols)
		{
			// Act & Assert
			await verifyAsync(source, symbol, []);
		}
	}

	// IsIOS() is also true on Mac Catalyst
	[TestCase("if (OperatingSystem.IsIOS()) { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("if (!OperatingSystem.IsAndroid()) { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("if (!OperatingSystem.IsMacCatalystVersionAtLeast(18)) { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("if (!isAdmin) { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("if (isAdmin || !OperatingSystem.IsMacCatalyst()) { datePicker.{|#0:IsOpen|}(true); }")]
	public async Task Analyze_LimitedInAnotherWay_ReportsIt(string code)
	{
		// Arrange
		var source = CreatePage(code);

		// Act & Assert
		await verifyAsync(source, null, [DoesNothing("true", "DatePicker")]);
		await verifyAsync(source, "MACCATALYST", [DoesNothing("true", "DatePicker")]);
	}

	[TestCase("try { Console.WriteLine(); } finally { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("try { Console.WriteLine(); } catch { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("try { Console.WriteLine(); } catch (Exception exception) when (exception.Message.Length > 0) { datePicker.{|#0:IsOpen|}(true); }")]
	[TestCase("try { Console.WriteLine(); return; } catch (InvalidOperationException) { } datePicker.{|#0:IsOpen|}(true);")]
	[TestCase("new Button().OnClicked(async (_, _) => { try { await GetIsOpen(); } finally { datePicker.{|#0:IsOpen|}(true); } });")]
	public async Task Analyze_InOrAfterACatchOrFinally_ReportsIt(string code)
	{
		// Arrange
		var source = CreatePage(code);

		// Act & Assert
		await verifyAsync(source, null, [DoesNothing("true", "DatePicker")]);
		await verifyAsync(source, "MACCATALYST", [DoesNothing("true", "DatePicker")]);
	}

	[TestCase("OperatingSystem.IsMacCatalyst()")]
	[TestCase("!OperatingSystem.IsAndroid()")]
	[TestCase("isAdmin || !OperatingSystem.IsMacCatalyst()")]
	[TestCase("OperatingSystem.IsMacCatalyst() ? shouldOpen : false")]
	[TestCase("!OperatingSystem.IsMacCatalystVersionAtLeast(18)")]
	public async Task Analyze_ValueThatCanBeTrueOnMacCatalyst_ReportsIt(string value)
	{
		// Arrange
		var source = CreatePage($"datePicker.{{|#0:IsOpen|}}({value});");

		// Act & Assert
		await verifyAsync(source, null, [DoesNothing(value, "DatePicker")]);
		await verifyAsync(source, "MACCATALYST", [DoesNothing(value, "DatePicker")]);
	}

	// A check could never be false there
	[TestCase("if (OperatingSystem.IsMacCatalyst()) { datePicker.{|#0:IsOpen|}(true); }", null)]
	[TestCase("#if MACCATALYST\ndatePicker.{|#0:IsOpen|}(true);\n#endif", "MACCATALYST")]
	public async Task Analyze_CodeForMacCatalystOnly_ReportsItWithoutACheck(string code, string? symbol)
	{
		// Arrange
		var source = CreatePage(code);

		// Act & Assert
		await verifyAsync(source, symbol, [DoesNothing("true", "DatePicker", string.Empty)]);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task Analyze_TurkishCulture_WritesTheSameMessage(string culture)
	{
		// Arrange
		using var _ = new TypedBindingContextTypeCultureTests.CultureScope(culture);
		var source = CreatePage("datePicker.{|#0:IsOpen|}(\n\tshouldOpen\n\t\t&& isAdmin);");

		// Act & Assert
		await verifyAsync(source, null, [DoesNothing("shouldOpen && isAdmin", "DatePicker")]);
	}
}