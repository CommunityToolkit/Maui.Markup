using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class PickersPage : BaseContentPage<PickersViewModel>
{
	enum Row { Destination, RoomSize, Arrival, WakeUpCall, ChooseDate, Summary }

	enum Column { Label, Input }

	public PickersPage(PickersViewModel pickersViewModel) : base(pickersViewModel, "Pickers")
	{
		var today = DateTime.Today;

		var arrivalDatePicker = new DatePicker()
			.Row(Row.Arrival).Column(Column.Input)
			.MinimumDate(today)
			.MaximumDate(today.AddYears(1))
			.Format("yyyy-MM-dd")
			.AppThemeBinding(DatePicker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
			.Bind(DatePicker.DateProperty, static (PickersViewModel vm) => vm.ArrivalDate, static (vm, arrivalDate) => vm.ArrivalDate = arrivalDate);

		Content = new ScrollView()
			.Content(new Grid()
				.RowDefinitions(
					(Row.Destination, Auto),
					(Row.RoomSize, Auto),
					(Row.Arrival, Auto),
					(Row.WakeUpCall, Auto),
					(Row.ChooseDate, Auto),
					(Row.Summary, Auto))
				.ColumnDefinitions(
					(Column.Label, Auto),
					(Column.Input, Star))
				.RowSpacing(16)
				.ColumnSpacing(12)
				.Padding(16)
				.Children(
					CreateLabel("Destination")
						.Row(Row.Destination).Column(Column.Label)
						.CenterVertical(),

					ScreenReaderName(new Picker(), "Destination")
						.Row(Row.Destination).Column(Column.Input)
						.Title("Choose a destination")
						.TitleColor(Colors.Gray)
						.ItemsSource(pickersViewModel.Destinations)
						.ItemDisplayBinding(static (Destination destination) => $"{destination.City} ({destination.Country})")
						.AppThemeBinding(Picker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.Bind(Picker.SelectedItemProperty, static (PickersViewModel vm) => vm.SelectedDestination, static (vm, destination) => vm.SelectedDestination = destination),

					CreateLabel("Room size")
						.Row(Row.RoomSize).Column(Column.Label)
						.CenterVertical(),

					ScreenReaderName(new Picker(), "Room size")
						.Row(Row.RoomSize).Column(Column.Input)
						.Title("Choose a room size")
						.TitleColor(Colors.Gray)
						.Items("Small", "Medium", "Large")
						.SelectedIndex(1)
						.AppThemeBinding(Picker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						// The page chooses the first room size, so the view model only receives it
						.Bind(Picker.SelectedItemProperty, static (PickersViewModel vm) => vm.RoomSize, static (vm, roomSize) => vm.RoomSize = roomSize, mode: BindingMode.OneWayToSource),

					CreateLabel("Arrival")
						.Row(Row.Arrival).Column(Column.Label)
						.CenterVertical(),

					ScreenReaderName(arrivalDatePicker, "Arrival date"),

					CreateLabel("Wake-up call")
						.Row(Row.WakeUpCall).Column(Column.Label)
						.CenterVertical(),

					ScreenReaderName(new TimePicker(), "Wake-up call time")
						.Row(Row.WakeUpCall).Column(Column.Input)
						.Time(7, 30)
						.Format("HH:mm")
						.AppThemeBinding(TimePicker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.Bind(TimePicker.TimeProperty, static (PickersViewModel vm) => vm.WakeUpTime, static (vm, wakeUpTime) => vm.WakeUpTime = wakeUpTime, mode: BindingMode.OneWayToSource),

					new Button()
						.Row(Row.ChooseDate).Column(Column.Label, Column.Input)
						.Text("Choose Date")
						.Style(AppStyles.ButtonStyle)
						.OnClicked((_, _) => arrivalDatePicker.IsOpen(true)),

					CreateLabel()
						.Row(Row.Summary).Column(Column.Label, Column.Input)
						.Bind(Label.TextProperty, static (PickersViewModel vm) => vm.BookingSummary)));
	}

	static Label CreateLabel(string text = "") => new Label()
		.Text(text)
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);

	// On Android, a description replaces the chosen value that TalkBack reads. On iOS, Mac Catalyst and Windows, only a description names the field.
	static TView ScreenReaderName<TView>(TView view, string name) where TView : View =>
		OperatingSystem.IsAndroid() ? view.SemanticHint(name) : view.SemanticDescription(name);
}