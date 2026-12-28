namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension methods for <see cref="Image"/>, <see cref="ImageButton"/> and <see cref="Button"/>
/// </summary>
public static partial class ImageExtensions
{
	/// <summary>
	/// Sets the <see cref="IImageSourcePart.Source" /> property.
	/// </summary>
	/// <remarks>On a <see cref="Button"/>, this sets <see cref="Button.ImageSource"/>. Use <see cref="ButtonExtensions.ImageSource{TButton}(TButton, Microsoft.Maui.Controls.ImageSource)"/> there.</remarks>
	/// <typeparam name="TBindable">The <see cref="BindableObject"/> type implementing <see cref="IImageSourcePart"/>.</typeparam>
	/// <param name="bindable">The <see cref="BindableObject"/> on which to set the <see cref="IImageSourcePart.Source"/> property.</param>
	/// <param name="imageSource">The <see cref="Microsoft.Maui.Controls.ImageSource"/> value</param>
	/// <returns>The same <paramref name="bindable"/>, so calls chain.</returns>
	public static TBindable Source<TBindable>(this TBindable bindable, ImageSource? imageSource) where TBindable : BindableObject, IImageSourcePart
	{
		return SetSource(bindable, imageSource);
	}

	/// <summary>
	/// Sets the <see cref="Microsoft.Maui.IImage.Aspect" /> property.
	/// </summary>
	/// <typeparam name="TBindable">The <see cref="BindableObject"/> type implementing <see cref="Microsoft.Maui.IImage"/>.</typeparam>
	/// <param name="bindable">The <see cref="BindableObject"/> on which to set the <see cref="Microsoft.Maui.IImage.Aspect"/> property.</param>
	/// <param name="aspect">The <see cref="Microsoft.Maui.Aspect"/> value.</param>
	/// <returns></returns>
	public static TBindable Aspect<TBindable>(this TBindable bindable, Aspect aspect) where TBindable : BindableObject, Microsoft.Maui.IImage
	{
		return SetAspect(bindable, aspect);
	}

	/// <summary>
	/// Sets the <see cref="Microsoft.Maui.IImage.IsOpaque" /> property.
	/// </summary>
	/// <typeparam name="TBindable">The <see cref="BindableObject"/> type implementing <see cref="Microsoft.Maui.IImage"/>.</typeparam>
	/// <param name="bindable">The <see cref="BindableObject"/> on which to set the <see cref="Microsoft.Maui.IImage.IsOpaque"/> property.</param>
	/// <param name="isOpaque">The <see cref="bool"/> value.</param>
	/// <returns></returns>
	public static TBindable IsOpaque<TBindable>(this TBindable bindable, bool isOpaque) where TBindable : BindableObject, Microsoft.Maui.IImage
	{
		return SetIsOpaque(bindable, isOpaque);
	}

	/// <summary>Sets <see cref="Image.Source"/> to an image that is read from a stream.</summary>
	/// <typeparam name="TImage">The type of the <paramref name="image"/>.</typeparam>
	/// <param name="image">The <see cref="Image"/> to change.</param>
	/// <param name="openStream">Opens a new stream with the image data, each time the image loads.</param>
	/// <returns>The same <paramref name="image"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStream"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStream"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>() => new MemoryStream(bytes)</c>. A stream that was opened before the call works only once. If <paramref name="openStream"/> returns <see langword="null"/> or throws, no image is shown and your app gets no exception.</para>
	/// <para>On Windows, the stream must be able to seek: .NET MAUI 11.0.20 and earlier show no image for one that can't, such as a <c>GZipStream</c>.</para>
	/// <para><paramref name="openStream"/> runs on a background thread, so it can't touch controls.</para>
	/// </remarks>
	public static TImage SourceFromStream<TImage>(this TImage image, Func<Stream?> openStream) where TImage : Image
	{
		ArgumentNullException.ThrowIfNull(openStream);

		image.Source = ImageSource.FromStream(openStream);
		return image;
	}

	/// <summary>Sets <see cref="Image.Source"/> to an image that is read from a stream that is opened asynchronously.</summary>
	/// <typeparam name="TImage">The type of the <paramref name="image"/>.</typeparam>
	/// <param name="image">The <see cref="Image"/> to change.</param>
	/// <param name="openStreamAsync">Opens a new stream with the image data, each time the image loads. Its <see cref="CancellationToken"/> is canceled when the load is no longer needed, for example when <see cref="Image.Source"/> changes before the load finishes.</param>
	/// <returns>The same <paramref name="image"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="openStreamAsync"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// <para>.NET MAUI calls <paramref name="openStreamAsync"/> each time it loads the image, and it can close the stream afterwards. Open a new stream in each call, for example <c>_ => FileSystem.OpenAppPackageFileAsync("photo.png")</c>. A stream that was opened before the call works only once. If <paramref name="openStreamAsync"/> throws, no image is shown and your app gets no exception.</para>
	/// <para>On Windows, the stream must be able to seek: .NET MAUI 11.0.20 and earlier show no image for one that can't, such as the stream of <c>HttpClient.GetStreamAsync</c>. For a download, use <c>async token => new MemoryStream(await httpClient.GetByteArrayAsync(url, token))</c>.</para>
	/// <para><paramref name="openStreamAsync"/> normally runs on the UI thread, also after an <c>await</c>. Put slow work, such as resizing a picture, into <c>Task.Run</c>, or use the overload without a <see cref="CancellationToken"/>: it runs on a background thread.</para>
	/// </remarks>
	public static TImage SourceFromStream<TImage>(this TImage image, Func<CancellationToken, Task<Stream>> openStreamAsync) where TImage : Image
	{
		ArgumentNullException.ThrowIfNull(openStreamAsync);

		image.Source = ImageSource.FromStream(openStreamAsync);
		return image;
	}

	static TBindable SetSource<TBindable>(TBindable bindable, ImageSource? imageSource) where TBindable : BindableObject
	{
		bindable.SetValue(BindablePropertyHelpers.GetImageSourceProperty(bindable), imageSource);
		return bindable;
	}

	static TBindable SetAspect<TBindable>(TBindable bindable, Aspect aspect) where TBindable : BindableObject
	{
		bindable.SetValue(BindablePropertyHelpers.GetImageAspectProperty(bindable), aspect);
		return bindable;
	}

	static TBindable SetIsOpaque<TBindable>(TBindable bindable, bool isOpaque) where TBindable : BindableObject
	{
		bindable.SetValue(BindablePropertyHelpers.GetImageIsOpaqueProperty(bindable), isOpaque);
		return bindable;
	}
}