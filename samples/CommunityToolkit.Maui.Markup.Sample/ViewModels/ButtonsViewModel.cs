namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class ButtonsViewModel : BaseViewModel
{
	[ObservableProperty]
	public partial string LastPressedDescription { get; private set; } = "Nothing pressed yet";

	[RelayCommand]
	void Press(string buttonName) => LastPressedDescription = $"Last pressed: {buttonName}";
}