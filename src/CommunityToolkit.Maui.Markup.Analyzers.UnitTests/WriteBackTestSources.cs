namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class WriteBackTestSources
{
	public const string Models =
		/* language=C#-test */
		//lang=csharp
		"""

		public struct Labelled
		{
			public string Label { get; set; }
		}

		public class ReadOnlyViewModel
		{
			public const string Constant = "constant";
			public static string Shared => "shared";
			public string Name { get; } = string.Empty;
			public bool IsOn { get; }
			public string Initialized { get; init; } = string.Empty;
			public readonly string ReadOnlyField = string.Empty;
			public string PrivateName { get; private set; } = string.Empty;
			public Labelled Frozen { get; }
			public DateTime? Date { get; set; }
			public DateTime Started { get; set; }
			public System.Collections.Generic.List<string> Names { get; } = [];
			public string[] Array { get; } = [];
			public System.Collections.Generic.Dictionary<string, string> Lookup { get; } = [];
			public System.Windows.Input.ICommand Command { get; } = new Command(static () => { });
		}

		public class WritableViewModel
		{
			public string Name { get; set; } = string.Empty;
			public string InternalName { get; internal set; } = string.Empty;
			public string ProtectedInternalName { get; protected internal set; } = string.Empty;
			public string Field = string.Empty;
			public WritableViewModel Child { get; set; } = null!;
			public Labelled Point { get; set; }
			public (string Name, int Count) Pair { get; set; }
			public int Count { get; set; }
			public decimal Price { get; set; }
			public WritableViewModel Fixed { get; } = null!;
			public DayOfWeek Day { get; set; }
			public DayOfWeek? Holiday { get; set; }
			public int? MaybeCount { get; set; }
			public object? Selection { get; set; }
			public System.Collections.Generic.List<string> Cities { get; set; } = [];
			public System.Collections.ObjectModel.ObservableCollection<string> Towns { get; set; } = [];
			public Money Cost { get; set; }
			public Code Sku { get; set; }
			public System.Windows.Input.ICommand Command { get; set; } = null!;
			public DateOnly Birthday { get; set; }
			public DateOnly? MaybeBirthday { get; set; }
			public TimeOnly Alarm { get; set; }
			public DateTimeOffset Stamp { get; set; }
			public DateTimeOffset? MaybeStamp { get; set; }
			public DateTime Due { get; set; }
			public DateTime? MaybeDue { get; set; }
			public TimeSpan Duration { get; set; }
			public TimeSpan? MaybeDuration { get; set; }
		}

		public struct Money
		{
			public static explicit operator string(Money money) => "money";
		}

		public struct Code
		{
			public static implicit operator string(Code code) => "code";
		}

		public class AppEntry : Entry;

		public class AppControl : View
		{
			public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(AppControl), null, BindingMode.TwoWay);
		}
		""";

	const string usings =
		"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Sample;

		""";

	/// <summary>Puts the statements in a method that has a captured view model, a getter in a variable and its handlers.</summary>
	public static string Create(string statements) => CreateClass(
		$$"""
		class Views
		{
			void Create(ReadOnlyViewModel Captured, WritableViewModel Other, Func<ReadOnlyViewModel, string> getName, (Func<ReadOnlyViewModel, object?>, string)[] handlers, Func<int, string>? maybeConvert)
			{
				{{statements}}
			}

			static BindingMode GetMode() => BindingMode.TwoWay;
		}
		""");

	public static string CreateClass(string code) => usings + code + Models;
}