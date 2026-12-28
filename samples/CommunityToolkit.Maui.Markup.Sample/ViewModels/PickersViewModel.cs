namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class PickersViewModel : BaseViewModel
{
	public List<Destination> Destinations { get; } =
	[
		new("Lisbon", "Portugal"),
		new("Kyoto", "Japan"),
		new("Reykjavík", "Iceland"),
		new("Istanbul", "Türkiye")
	];

	[ObservableProperty, NotifyPropertyChangedFor(nameof(BookingSummary))]
	public partial Destination? SelectedDestination { get; set; }

	[ObservableProperty, NotifyPropertyChangedFor(nameof(BookingSummary))]
	public partial string? RoomSize { get; set; }

	[ObservableProperty, NotifyPropertyChangedFor(nameof(BookingSummary))]
	public partial DateTime? ArrivalDate { get; set; } = DateTime.Today.AddDays(7);

	[ObservableProperty, NotifyPropertyChangedFor(nameof(BookingSummary))]
	public partial TimeSpan? WakeUpTime { get; set; }

	public string BookingSummary => string.Format(
		CultureInfo.CurrentCulture,
		"{0} room in {1}. Arrival: {2:yyyy-MM-dd}. Wake-up call: {3:HH:mm}.",
		RoomSize,
		SelectedDestination?.City ?? "a city you haven't chosen",
		ArrivalDate,
		WakeUpTime is TimeSpan wakeUpTime ? TimeOnly.FromTimeSpan(wakeUpTime) : null);
}