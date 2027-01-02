using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class TogglesAndRangesPage : BaseContentPage<TogglesAndRangesViewModel>
{
	const double volumeStep = 5;

	static readonly Color accentColorLight = Color.FromArgb("#C3560E"),
							accentColorDark = Color.FromArgb("#FF8A3D"),
							trackColorLight = Color.FromArgb("#767676"),
							trackColorDark = Color.FromArgb("#A0A0A0");

	public TogglesAndRangesPage(TogglesAndRangesViewModel togglesAndRangesViewModel) : base(togglesAndRangesViewModel, "Toggles and Ranges")
	{
		Content = new ScrollView()
			.Content(new Grid()
				.RowDefinitions(
					(Row.Header, Auto),
					(Row.Notifications, Auto),
					(Row.Terms, Auto),
					(Row.TermsMessage, Auto),
					(Row.VolumeValue, Auto),
					(Row.Volume, Auto),
					(Row.Quantity, Auto),
					(Row.DeliveryHeading, Auto),
					(Row.Delivery, Auto),
					(Row.DeliveryValue, Auto),
					(Row.Download, Auto),
					(Row.DownloadProgress, Auto),
					(Row.DownloadValue, Auto))
				.ColumnDefinitions(
					(Column.Label, Star),
					(Column.Input, Auto))
				.RowSpacing(16)
				.ColumnSpacing(12)
				.Padding(16)
				.Children(
					CreateLabel().Text("A switch, a check box, a slider, a stepper and radio buttons. Change them to try them, and press Start Download to see the progress controls.")
						.Row(Row.Header).Column(Column.Label, Column.Input),

					CreateLabel("Notifications")
						.Row(Row.Notifications).Column(Column.Label)
						.CenterVertical(),

					new Switch()
						.Row(Row.Notifications).Column(Column.Input)
						.End()
						.AppThemeBinding(Switch.OnColorProperty, accentColorLight, accentColorDark)
						// Without it, the white thumb can't be seen on Windows while the switch is off
						.OffColor(Colors.Gray)
						.ThumbColor(Colors.White)
						.SemanticDescription("Notifications")
						.Bind(Switch.IsToggledProperty, static (TogglesAndRangesViewModel vm) => vm.AreNotificationsEnabled, static (vm, areEnabled) => vm.AreNotificationsEnabled = areEnabled),

					CreateLabel("I accept the terms of use")
						.Row(Row.Terms).Column(Column.Label)
						.CenterVertical(),

					new CheckBox()
						.Row(Row.Terms).Column(Column.Input)
						// Without it, Windows keeps room for a text next to the box, and the box isn't at the edge
						.MinWidth(0)
						.End()
						.AppThemeBinding(CheckBox.ColorProperty, accentColorLight, accentColorDark)
						.SemanticDescription("I accept the terms of use")
						.Bind(CheckBox.IsCheckedProperty, static (TogglesAndRangesViewModel vm) => vm.AreTermsAccepted, static (vm, areAccepted) => vm.AreTermsAccepted = areAccepted)
						.Command(BindingContext.ReportTermsChangeCommand, "Terms of use"),

					CreateLabel()
						.Row(Row.TermsMessage).Column(Column.Label, Column.Input)
						.Font(size: 13)
						.Bind(Label.TextProperty, static (TogglesAndRangesViewModel vm) => vm.TermsChangeMessage),

					CreateLabel()
						.Row(Row.VolumeValue).Column(Column.Label, Column.Input)
						.Bind(Label.TextProperty, static (TogglesAndRangesViewModel vm) => vm.Volume, convert: static (double volume) => string.Format(CultureInfo.CurrentCulture, "Volume: {0:N0}", volume)),

					new Slider()
						.Row(Row.Volume).Column(Column.Label, Column.Input)
						.Range(0, 100)
						.AppThemeBinding(Slider.MinimumTrackColorProperty, accentColorLight, accentColorDark)
						.AppThemeBinding(Slider.MaximumTrackColorProperty, trackColorLight, trackColorDark)
						.AppThemeBinding(Slider.ThumbColorProperty, accentColorLight, accentColorDark)
						.SemanticDescription("Volume")
						.Bind(Slider.ValueProperty, static (TogglesAndRangesViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume)
						.OnValueChanged(static (slider, e) => slider.Value = Math.Round(e.NewValue / volumeStep) * volumeStep),

					CreateLabel()
						.Row(Row.Quantity).Column(Column.Label)
						.CenterVertical()
						.Bind(Label.TextProperty, static (TogglesAndRangesViewModel vm) => vm.Quantity, convert: static (double quantity) => string.Format(CultureInfo.CurrentCulture, "Quantity: {0:N0}", quantity)),

					new Stepper()
						.Row(Row.Quantity).Column(Column.Input)
						.End()
						.Range(1, 10)
						.Increment(1)
						// No screen reader name: on iOS it would hide the stepper's two buttons from VoiceOver
						.Bind(Stepper.ValueProperty, static (TogglesAndRangesViewModel vm) => vm.Quantity, static (vm, quantity) => vm.Quantity = quantity),

					CreateLabel("Delivery")
						.Row(Row.DeliveryHeading).Column(Column.Label, Column.Input)
						.Font(bold: true)
						.SemanticHeadingLevel(SemanticHeadingLevel.Level2),

					new VerticalStackLayout()
						.Row(Row.Delivery).Column(Column.Label, Column.Input)
						.RadioButtonGroupName("delivery")
						.Bind(RadioButtonGroup.SelectedValueProperty, static (TogglesAndRangesViewModel vm) => vm.DeliverySpeed, static (vm, deliverySpeed) => vm.DeliverySpeed = deliverySpeed)
						.Children([.. Enum.GetValues<DeliverySpeed>().Select(CreateDeliveryOption)]),

					CreateLabel()
						.Row(Row.DeliveryValue).Column(Column.Label, Column.Input)
						.Bind(Label.TextProperty, static (TogglesAndRangesViewModel vm) => vm.DeliverySpeed, convert: static (DeliverySpeed deliverySpeed) => $"Chosen delivery: {deliverySpeed}"),

					new Button()
						.Row(Row.Download).Column(Column.Label)
						.Text("Start Download")
						.Style(AppStyles.ButtonStyle)
						.BindCommand(static (TogglesAndRangesViewModel vm) => vm.DownloadCommand, mode: BindingMode.OneTime),

					new ActivityIndicator()
						.Row(Row.Download).Column(Column.Input)
						.AppThemeBinding(ActivityIndicator.ColorProperty, accentColorLight, accentColorDark)
						.SemanticDescription("Downloading")
						.Bind(ActivityIndicator.IsRunningProperty, static (TogglesAndRangesViewModel vm) => vm.IsDownloading),

					new ProgressBar()
						.Row(Row.DownloadProgress).Column(Column.Label, Column.Input)
						.AppThemeBinding(ProgressBar.ProgressColorProperty, accentColorLight, accentColorDark)
						.SemanticDescription("Download progress")
						.Bind(ProgressBar.ProgressProperty, static (TogglesAndRangesViewModel vm) => vm.DownloadProgress),

					CreateLabel()
						.Row(Row.DownloadValue).Column(Column.Label, Column.Input)
						.Bind(Label.TextProperty, static (TogglesAndRangesViewModel vm) => vm.DownloadProgress, convert: static (double progress) => string.Format(CultureInfo.CurrentCulture, "Downloaded: {0:P0}", progress))));
	}

	enum Row { Header, Notifications, Terms, TermsMessage, VolumeValue, Volume, Quantity, DeliveryHeading, Delivery, DeliveryValue, Download, DownloadProgress, DownloadValue }

	enum Column { Label, Input }

	static Label CreateLabel(string text = "") => new Label()
		.Text(text)
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);

	static RadioButton CreateDeliveryOption(DeliverySpeed deliverySpeed) => new RadioButton()
		.Content(deliverySpeed.ToString())
		.Value(deliverySpeed)
		// Without it, Android paints a gray box behind each option on a dark page
		.BackgroundColor(Colors.Transparent)
		.AppThemeBinding(RadioButton.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);
}