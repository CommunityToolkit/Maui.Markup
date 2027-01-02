using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class PickersPage : BaseContentPage<PickersViewModel>
{
	public PickersPage(PickersViewModel pickersViewModel) : base(pickersViewModel, "Pickers")
	{
		var today = DateTime.Today;

		Content = new ScrollView()
			.Content(new Grid()
				.RowDefinitions(
					(Row.Header, Auto),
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
					CreateLabel().Text("A small booking form with two pickers, a date picker and a time picker. Change them to see the booking below.")
						.Row(Row.Header).Column(Column.Label, Column.Input),

					CreateLabel("Destination")
						.Row(Row.Destination).Column(Column.Label)
						.CenterVertical(),

					new Picker()
						.Row(Row.Destination).Column(Column.Input)
						.ScreenReaderName("Destination")
						.Title("Choose a destination")
						.AppThemeBinding(Picker.TitleColorProperty, Colors.DimGray, Colors.LightGray)
						.ItemsSource(pickersViewModel.Destinations)
						.ItemDisplayBinding(static (Destination destination) => $"{destination.City} ({destination.Country})")
						.AppThemeBinding(Picker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.Bind(Picker.SelectedItemProperty, static (PickersViewModel vm) => vm.SelectedDestination, static (vm, destination) => vm.SelectedDestination = destination),

					CreateLabel("Room size")
						.Row(Row.RoomSize).Column(Column.Label)
						.CenterVertical(),

					new Picker()
						.Row(Row.RoomSize).Column(Column.Input)
						.ScreenReaderName("Room size")
						.Title("Choose a room size")
						.AppThemeBinding(Picker.TitleColorProperty, Colors.DimGray, Colors.LightGray)
						.Items("Small", "Medium", "Large")
						.SelectedIndex(1)
						.AppThemeBinding(Picker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						// The page chooses the first room size, so the view model only receives it
						.Bind(Picker.SelectedItemProperty, static (PickersViewModel vm) => vm.RoomSize, static (vm, roomSize) => vm.RoomSize = roomSize, mode: BindingMode.OneWayToSource),

					CreateLabel("Arrival")
						.Row(Row.Arrival).Column(Column.Label)
						.CenterVertical(),

					new DatePicker()
						.Row(Row.Arrival).Column(Column.Input)
						.ScreenReaderName("Arrival date")
						.Range(today, today.AddYears(1))
						.Format("yyyy-MM-dd")
						.AppThemeBinding(DatePicker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.Bind(DatePicker.DateProperty, static (PickersViewModel vm) => vm.ArrivalDate, static (vm, arrivalDate) => vm.ArrivalDate = arrivalDate)
						.Assign(out DatePicker arrivalDatePicker),

					CreateLabel("Wake-up call")
						.Row(Row.WakeUpCall).Column(Column.Label)
						.CenterVertical(),

					new TimePicker()
						.Row(Row.WakeUpCall).Column(Column.Input)
						.ScreenReaderName("Wake-up call time")
						.Time(7, 30)
						.Format("HH:mm")
						.AppThemeBinding(TimePicker.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark)
						.Bind(TimePicker.TimeProperty, static (PickersViewModel vm) => vm.WakeUpTime, static (vm, wakeUpTime) => vm.WakeUpTime = wakeUpTime, mode: BindingMode.OneWayToSource),

					new Button()
						.Row(Row.ChooseDate).Column(Column.Label, Column.Input)
						// .NET MAUI 11 doesn't open the calendar from code on Mac Catalyst
						.IsVisible(!OperatingSystem.IsMacCatalyst())
						.Text("Choose Date")
						.Style(AppStyles.ButtonStyle)
						.OnClicked((_, _) =>
						{
							if (!OperatingSystem.IsMacCatalyst())
							{
								arrivalDatePicker.IsOpen(true);
							}
						}),

					CreateLabel()
						.Row(Row.Summary).Column(Column.Label, Column.Input)
						.Bind(Label.TextProperty, static (PickersViewModel vm) => vm.BookingSummary)));
	}

	enum Row { Header, Destination, RoomSize, Arrival, WakeUpCall, ChooseDate, Summary }

	enum Column { Label, Input }

	static Label CreateLabel(string text = "") => new Label()
		.Text(text)
		.AppThemeBinding(Label.TextColorProperty, AppStyles.BlackColor, AppStyles.PrimaryTextColorDark);
}