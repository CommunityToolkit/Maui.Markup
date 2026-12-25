namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ImageButton"/>.</summary>
public static partial class ImageButtonExtensions
{
	/// <summary>Sets <see cref="ImageButton.Source"/> to an image that is read from a stream.</summary>
	/// <typeparam name="TImageButton">The type of the <paramref name="imageButton"/>.</typeparam>
	/// <param name="imageButton">The <see cref="ImageButton"/> to change.</param>
	/// <param name="openStream">Opens a stream with the image data.</param>
	/// <returns>The same <paramref name="imageButton"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStream"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStream"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>() => new MemoryStream(bytes)</c>. A stream that was opened before the call works only once. If <paramref name="openStream"/> returns <see langword="null"/> or throws, no image is shown and your app gets no exception.</para>
	/// <para><paramref name="openStream"/> runs on a background thread, so it can't touch controls.</para>
	/// </remarks>
	public static TImageButton SourceFromStream<TImageButton>(this TImageButton imageButton, Func<Stream?> openStream) where TImageButton : ImageButton
	{
		ArgumentNullException.ThrowIfNull(openStream);

		imageButton.Source = ImageSource.FromStream(openStream);
		return imageButton;
	}

	/// <summary>Sets <see cref="ImageButton.Source"/> to an image that is read from a stream that is opened asynchronously.</summary>
	/// <typeparam name="TImageButton">The type of the <paramref name="imageButton"/>.</typeparam>
	/// <param name="imageButton">The <see cref="ImageButton"/> to change.</param>
	/// <param name="openStreamAsync">Opens a stream with the image data.</param>
	/// <returns>The same <paramref name="imageButton"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStreamAsync"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStreamAsync"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>_ => FileSystem.OpenAppPackageFileAsync("photo.png")</c>. A stream that was opened before the call works only once. If <paramref name="openStreamAsync"/> throws, no image is shown and your app gets no exception.</para>
	/// <para><paramref name="openStreamAsync"/> starts on the thread that loads the image, normally the UI thread, so don't do slow work in it before its first <c>await</c>. For slow work that has nothing to await, such as drawing a bitmap, use the overload without a <see cref="CancellationToken"/>: it runs on a background thread.</para>
	/// <para>The <see cref="CancellationToken"/> is canceled when the load is no longer needed, for example when <see cref="ImageButton.Source"/> changes before the load finishes.</para>
	/// </remarks>
	public static TImageButton SourceFromStream<TImageButton>(this TImageButton imageButton, Func<CancellationToken, Task<Stream>> openStreamAsync) where TImageButton : ImageButton
	{
		ArgumentNullException.ThrowIfNull(openStreamAsync);

		imageButton.Source = ImageSource.FromStream(openStreamAsync);
		return imageButton;
	}
}