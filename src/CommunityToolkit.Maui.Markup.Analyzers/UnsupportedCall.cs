using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A Markup method that .NET MAUI does nothing with for one control on some platforms.</summary>
/// <param name="OnlyFalseDoesNothing">Whether the call does nothing only with the constant <see langword="false"/>.</param>
sealed record UnsupportedCall(string MethodName, string ControlName, MauiPlatforms PlatformsWithout, bool OnlyFalseDoesNothing)
{
	// Read in .NET MAUI 11.0.20
	public static ImmutableArray<UnsupportedCall> All { get; } =
	[
		// .NET MAUI only assumes that the calendar opened, and nothing closes it: https://github.com/dotnet/maui/issues/42462
		new("IsOpen", "DatePicker", MauiPlatforms.MacCatalyst, false),
		// MapIsOpen is empty: https://github.com/dotnet/maui/issues/42462
		new("IsOpen", "TimePicker", MauiPlatforms.MacCatalyst, false),
		// true opens the list. From .NET MAUI 11.0.30, false closes it in an app with the Mac idiom, so this row goes with that upgrade.
		new("IsOpen", "Picker", MauiPlatforms.MacCatalyst, true)
	];

	/// <summary>Finds the row for a method on one of .NET MAUI's own controls.</summary>
	// An app's subclass can make the call work with a handler of its own, which the code doesn't show
	public static UnsupportedCall? Find(string methodName, INamedTypeSymbol receiverType, MarkupSymbols symbols)
		=> symbols.IsControlsType(receiverType)
			? All.FirstOrDefault(call => string.Equals(call.MethodName, methodName, StringComparison.Ordinal) && string.Equals(call.ControlName, receiverType.Name, StringComparison.Ordinal))
			: null;
}