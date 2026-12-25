namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class TogglesAndRangesViewModel : BaseViewModel
{
	[ObservableProperty]
	public partial bool AreNotificationsEnabled { get; set; } = true;

	[ObservableProperty]
	public partial bool AreTermsAccepted { get; set; }

	[ObservableProperty]
	public partial string TermsChangeMessage { get; set; } = "Not accepted yet";

	[ObservableProperty]
	public partial double Volume { get; set; } = 40;

	[ObservableProperty]
	public partial double Quantity { get; set; } = 1;

	[ObservableProperty]
	public partial DeliverySpeed DeliverySpeed { get; set; } = DeliverySpeed.Standard;

	[ObservableProperty]
	public partial bool IsDownloading { get; set; }

	[ObservableProperty]
	public partial double DownloadProgress { get; set; }

	[RelayCommand]
	void ReportTermsChange(string documentName)
	{
		TermsChangeMessage = AreTermsAccepted ? $"{documentName}: accepted" : $"{documentName}: not accepted";
	}

	[RelayCommand]
	async Task Download(CancellationToken token)
	{
		IsDownloading = true;
		DownloadProgress = 0;

		try
		{
			for (var step = 1; step <= 10; step++)
			{
				await Task.Delay(TimeSpan.FromMilliseconds(500), token);
				DownloadProgress = step / 10.0;
			}
		}
		finally
		{
			IsDownloading = false;
		}
	}
}