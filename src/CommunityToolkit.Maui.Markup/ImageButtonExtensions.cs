namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ImageButton"/>.</summary>
public static partial class ImageButtonExtensions
{
	/// <summary>Sets <see cref="ImageButton.Source"/> to an image that is read from a stream.</summary>
	/// <typeparam name="TImageButton">The type of the <paramref name="imageButton"/>.</typeparam>
	/// <param name="imageButton">The <see cref="ImageButton"/> to change.</param>
	/// <param name="openStream">Opens a new stream with the image data, each time the image loads.</param>
	/// <returns>The same <paramref name="imageButton"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStream"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStream"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>() => new MemoryStream(bytes)</c>. A stream that was opened before the call works only once. If <paramref name="openStream"/> returns <see langword="null"/> or throws, no image is shown and your app gets no exception.</para>
	/// <para>On Windows, the stream must be able to seek: .NET MAUI 11.0.20 and earlier show no image for one that can't, such as a <c>GZipStream</c>.</para>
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
	/// <param name="openStreamAsync">Opens a new stream with the image data, each time the image loads. Its <see cref="CancellationToken"/> is canceled when the load is no longer needed, for example when <see cref="ImageButton.Source"/> changes before the load finishes.</param>
	/// <returns>The same <paramref name="imageButton"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStreamAsync"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStreamAsync"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>_ => FileSystem.OpenAppPackageFileAsync("photo.png")</c>. A stream that was opened before the call works only once. If <paramref name="openStreamAsync"/> throws, no image is shown and your app gets no exception.</para>
	/// <para>On Windows, the stream must be able to seek: .NET MAUI 11.0.20 and earlier show no image for one that can't, such as the stream of <c>HttpClient.GetStreamAsync</c>. For a download, use <c>async token => new MemoryStream(await httpClient.GetByteArrayAsync(url, token))</c>.</para>
	/// <para><paramref name="openStreamAsync"/> normally runs on the UI thread, also after an <c>await</c>. Put slow work, such as resizing a picture, into <c>Task.Run</c>, or use the overload without a <see cref="CancellationToken"/>: it runs on a background thread.</para>
	/// </remarks>
	public static TImageButton SourceFromStream<TImageButton>(this TImageButton imageButton, Func<CancellationToken, Task<Stream>> openStreamAsync) where TImageButton : ImageButton
	{
		ArgumentNullException.ThrowIfNull(openStreamAsync);

		imageButton.Source = ImageSource.FromStream(openStreamAsync);
		return imageButton;
	}
}