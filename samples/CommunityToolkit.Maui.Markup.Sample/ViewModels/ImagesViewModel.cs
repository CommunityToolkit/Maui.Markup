namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class ImagesViewModel : BaseViewModel
{
	static readonly (Color Start, Color End)[] gradients =
	[
		(Colors.DarkOrange, Colors.DeepPink),
		(Colors.DodgerBlue, Colors.MediumSpringGreen),
		(Colors.BlueViolet, Colors.Gold)
	];

	int gradientIndex;

	public byte[] GradientBitmap { get; private set; } = GradientBitmapFactory.Create(gradients[0]);

	[ObservableProperty]
	public partial int LikeCount { get; private set; }

	[ObservableProperty]
	public partial bool IsAnimationPlaying { get; set; }

	public void ShowNextGradient()
	{
		gradientIndex = (gradientIndex + 1) % gradients.Length;
		GradientBitmap = GradientBitmapFactory.Create(gradients[gradientIndex]);
	}

	[RelayCommand]
	void Like() => LikeCount++;
}