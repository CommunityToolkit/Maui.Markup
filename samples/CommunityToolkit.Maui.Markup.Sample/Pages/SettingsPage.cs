using Microsoft.Maui.Layouts;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;
using static CommunityToolkit.Maui.Markup.MarkupValues;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class SettingsPage : BaseContentPage<SettingsViewModel>
{
	public SettingsPage(SettingsViewModel settingsViewModel) : base(settingsViewModel, "Settings")
	{
		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.Form, Star))
			.Children(
				new Label()
					.Text("This page places a form in an AbsoluteLayout and checks the number while you type. Enter how many stories the news page loads.")
					.Row(Row.Header).Column(0)
					.Padding(16, 10)
					.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark),

				new AbsoluteLayout()
					.Row(Row.Form).Column(0)
					.Children(
						new Image().Source("dotnet_bot.png").Opacity(0.25).IsOpaque(false).Aspect(Aspect.AspectFit)
							.ClearLayoutFlags()
							.LayoutFlags(AbsoluteLayoutFlags.SizeProportional | AbsoluteLayoutFlags.PositionProportional)
							.LayoutBounds(0.5, 0.75, 0.5, 0.5)
							.HideFromScreenReader(),

						new Label()
							.Text("Top Stories To Fetch")
							.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
							.LayoutFlags(AbsoluteLayoutFlags.XProportional | AbsoluteLayoutFlags.WidthProportional)
							.LayoutBounds(0, 0, 1, 40)
							.TextCenterHorizontal()
							.TextBottom()
							.Assign(out var topNewsStoriesToFetchLabel),

						new Entry
						{
							Keyboard = Keyboard.Numeric
						}
						.BackgroundColor(Colors.White)
						.Placeholder($"Provide a value between {SettingsService.MinimumStoriesToFetch} and {SettingsService.MaximumStoriesToFetch}", Colors.Grey)
						.LayoutFlags(AbsoluteLayoutFlags.XProportional, AbsoluteLayoutFlags.WidthProportional)
						.LayoutBounds(0.5, 45, 0.8, 40)
						.Behaviors(inheritBindingContext: true, new NumericValidationBehavior
						{
							Flags = ValidationFlags.ValidateOnValueChanged,
							MinimumValue = SettingsService.MinimumStoriesToFetch,
							MaximumValue = SettingsService.MaximumStoriesToFetch,
							MaximumDecimalPlaces = 0,
							ValidStyle = AppStyles.ValidEntryNumericValidationBehaviorStyle,
							InvalidStyle = AppStyles.InvalidEntryNumericValidationBehaviorStyle,
						}
						.Bind(ValidationBehavior.IsNotValidProperty, static (SettingsViewModel vm) => vm.IsStoryCountOutOfRange, static (vm, isOutOfRange) => vm.IsStoryCountOutOfRange = isOutOfRange))
						.TextCenter()
						.ScreenReaderName(topNewsStoriesToFetchLabel.Text)
						.BindTwoWay(Entry.TextProperty, static (SettingsViewModel vm) => vm.NumberOfTopStoriesToFetch),

						new Label()
							.Text(string.Format(CultureInfo.CurrentUICulture, $"The number must be between {SettingsService.MinimumStoriesToFetch} and {SettingsService.MaximumStoriesToFetch}."))
							.LayoutFlags(AbsoluteLayoutFlags.XProportional | AbsoluteLayoutFlags.WidthProportional)
							.LayoutBounds(0, 90, 1, 40)
							.TextCenter()
							.TextColor(light: StaticResource<Color>("Gray900"), dark: StaticResource<Color>("Gray100"))
							.Font(size: OnPlatform(12.0, windows: 14), italic: true)
							.Bind(Label.IsVisibleProperty, static (SettingsViewModel vm) => vm.IsStoryCountOutOfRange)
							.SemanticHint($"The minimum and maximum possible values for the {topNewsStoriesToFetchLabel.Text} field above."),

						new Label()
							.Bind(
								Label.TextProperty,
								static (SettingsViewModel vm) => string.Format(CultureInfo.CurrentCulture, "{0} top stories will be fetched\nLong press here to reset", vm.NumberOfTopStoriesToFetch),
								[
									(static vm => vm, nameof(SettingsViewModel.NumberOfTopStoriesToFetch))
								])
							.LayoutFlags(AbsoluteLayoutFlags.XProportional | AbsoluteLayoutFlags.WidthProportional)
							.LayoutBounds(0, 135, 1, AbsoluteLayout.AutoSize)
							.TextCenter()
							.TextColor(light: AppStyles.BlackColor, dark: AppStyles.PrimaryTextColorDark)
							.Invoke(label => label.GestureRecognizers.Add(new LongPressGestureRecognizer()
								.BindCommand(static (SettingsViewModel vm) => vm.ResetNumberOfTopStoriesToFetchCommand, mode: BindingMode.OneTime)))));
	}

	enum Row { Header, Form }
}