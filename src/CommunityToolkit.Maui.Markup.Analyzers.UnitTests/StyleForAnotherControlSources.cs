namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>The app that the MCTM017 tests write their calls in.</summary>
static class StyleForAnotherControlSources
{
	public const string Usings = """
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;
		using Microsoft.Maui.Graphics;

		""";

	public const string Styles = Usings + """
		static class AppStyles
		{
			public static Style LabelStyle { get; } = new Style<Label>((Label.TextColorProperty, Colors.Red), (Label.MaxLinesProperty, 2));
			public static Style HeadlineStyle => new Style<Label>().Add(Label.TextColorProperty, Colors.Red).Add(Label.MaxLinesProperty, 1);
			public static readonly Style ReadonlyStyle = new Style<Label>(Label.MaxLinesProperty, 2);
			public static readonly Style MauiStyle = new(typeof(Label)) { Setters = { new Setter { Property = Label.MaxLinesProperty, Value = 2 } } };
			public static Style<Label> Title = new((Label.TextColorProperty, Colors.Red), (Label.MaxLinesProperty, 2));
			public static Style TextStyle { get; } = new Style<Label>((Label.TextColorProperty, Colors.Red), (Label.FontSizeProperty, 16d));
			public static Style SharedTextStyle { get; } = new Style<Element>((Label.TextColorProperty, Colors.Red));
			public static Style ViewStyle { get; } = new Style<View>((View.MarginProperty, new Thickness(8)));
			public static Style GridStyle { get; } = new Style<Grid>((Grid.RowSpacingProperty, 12d), (Grid.RowProperty, 1));
			public static Style StackStyle { get; } = new Style<StackLayout>((StackLayout.SpacingProperty, 12d), (Grid.RowProperty, 1));
			public static Style EntryStyle { get; } = new Style<Entry>((Entry.TextColorProperty, Colors.Red), (Entry.PlaceholderColorProperty, Colors.Gray), (Entry.MaxLengthProperty, 5));
			public static Style PasswordStyle { get; } = new Style<Entry>((Entry.IsPasswordProperty, true));
			public static Style HelpStyle { get; } = new Style<Button>((ToolTipProperties.TextProperty, "Help"), (Button.OpacityProperty, 0.5));
			public static Style CurrentStyle { get; set; } = new Style<Label>(Label.MaxLinesProperty, 2);
			public static Style MutableStyle = new Style<Label>(Label.MaxLinesProperty, 2);
			public static Style ResourceStyle => (Style)Application.Current!.Resources["Title"];
			public static Style<Label> ResourceTitle => (Style)Application.Current!.Resources["Title"];
			public static Style ItselfStyle => ItselfStyle;
			public static Style LoginPageStyle { get; } = new Style<Shell>((Shell.FlyoutBehaviorProperty, FlyoutBehavior.Disabled), (Shell.NavBarIsVisibleProperty, false));
			public static Style StarStyle { get; } = new Style<StarView>(StarView.StarsProperty, 5);
		}

		class LinkSpan : Span;
		class PrimaryButton : Button;
		class RatingView<TValue> : ContentView;
		class StarView : RatingView<int>
		{
			public static readonly BindableProperty StarsProperty = BindableProperty.Create(nameof(Stars), typeof(int), typeof(StarView), 0);
			public int Stars { get => (int)GetValue(StarsProperty); set => SetValue(StarsProperty, value); }
			// Must not count as the static Set method of an attached property
			void SetStars(int stars) { }
		}
		abstract class ThemedPage : ContentPage
		{
			protected virtual Style VirtualStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2);
			protected abstract Style AbstractStyle { get; }
			protected virtual Style OverriddenStyle => (Style)Resources["Title"];
		}
		""";

	public static string CreatePage(string code) => Usings + $$"""
		abstract class HomePage : ThemedPage
		{
			protected override Style OverriddenStyle { get; } = new Style<Label>(Label.MaxLinesProperty, 2);
			static Style<Label> CreateStyle(BindableProperty property) => new(Label.TextColorProperty, Colors.Red);

			void Build(Label label, Button button, View view, Span? optionalSpan, bool isBig, Style style, Style<Label> labelStyle)
			{
				{{code}}
			}
		}
		""";
}