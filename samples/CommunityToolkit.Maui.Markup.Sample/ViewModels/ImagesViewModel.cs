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

	public byte[] GradientBitmap { get; private set; } = CreateBitmap(gradients[0]);

	[ObservableProperty]
	public partial int LikeCount { get; private set; }

	[ObservableProperty]
	public partial bool IsAnimationPlaying { get; set; }

	public void ShowNextGradient()
	{
		gradientIndex = (gradientIndex + 1) % gradients.Length;
		GradientBitmap = CreateBitmap(gradients[gradientIndex]);
	}

	[RelayCommand]
	void Like() => LikeCount++;

	static byte[] CreateBitmap((Color Start, Color End) gradient)
	{
		// The smallest image format that both Android and iOS read: a header and the pixels, without compression
		const int width = 240, height = 80, headerLength = 54, bytesPerPixel = 3;
		const int pixelsLength = width * height * bytesPerPixel;

		using var stream = new MemoryStream(headerLength + pixelsLength);
		using var writer = new BinaryWriter(stream);

		writer.Write("BM"u8);
		writer.Write(headerLength + pixelsLength);
		writer.Write(0);
		writer.Write(headerLength);
		writer.Write(40);
		writer.Write(width);
		writer.Write(height);
		writer.Write((short)1);
		writer.Write((short)(bytesPerPixel * 8));
		writer.Write(0);
		writer.Write(pixelsLength);
		writer.Write(new byte[16]);

		for (var row = 0; row < height; row++)
		{
			for (var column = 0; column < width; column++)
			{
				var progress = column / (float)(width - 1);

				writer.Write(Blend(gradient.Start.Blue, gradient.End.Blue, progress));
				writer.Write(Blend(gradient.Start.Green, gradient.End.Green, progress));
				writer.Write(Blend(gradient.Start.Red, gradient.End.Red, progress));
			}
		}

		writer.Flush();
		return stream.ToArray();

		static byte Blend(float start, float end, float progress) => (byte)((start + ((end - start) * progress)) * byte.MaxValue);
	}
}