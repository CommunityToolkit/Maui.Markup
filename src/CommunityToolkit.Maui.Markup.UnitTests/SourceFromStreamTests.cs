using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SourceFromStreamTests : BaseMarkupTestFixture
{
	static readonly byte[] imageBytes = [1, 2, 3, 4];

	// Each returns the source that a call to SourceFromStream sets
	static IEnumerable<TestCaseData> Overloads =>
	[
		CreateOverload("Image, sync", static openStream => new Image().SourceFromStream(openStream).Source),
		CreateOverload("Image, async", static openStream => new Image().SourceFromStream(_ => Task.FromResult(openStream())).Source),
		CreateOverload("ImageButton, sync", static openStream => new ImageButton().SourceFromStream(openStream).Source),
		CreateOverload("ImageButton, async", static openStream => new ImageButton().SourceFromStream(_ => Task.FromResult(openStream())).Source)
	];

	static IEnumerable<TestCaseData> AsyncOverloads =>
	[
		new TestCaseData(new Func<Func<CancellationToken, Task<Stream>>, VisualElement>(static openStreamAsync => new Image().SourceFromStream(openStreamAsync))).SetArgDisplayNames(nameof(Image)),
		new TestCaseData(new Func<Func<CancellationToken, Task<Stream>>, VisualElement>(static openStreamAsync => new ImageButton().SourceFromStream(openStreamAsync))).SetArgDisplayNames(nameof(ImageButton))
	];

	[TestCaseSource(nameof(Overloads))]
	public async Task SourceFromStream_Load_ReturnsBytesOfOpenedStream(Func<Func<Stream>, ImageSource?> setSourceFromStream)
	{
		// Arrange
		var source = setSourceFromStream(static () => new MemoryStream(imageBytes));

		// Act
		var loadedBytes = await ReadAndDisposeAsync(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(source, Is.InstanceOf<StreamImageSource>());
			Assert.That(loadedBytes, Is.EqualTo(imageBytes));
		}
	}

	[TestCaseSource(nameof(Overloads))]
	public async Task SourceFromStream_LoadedTwice_OpensNewStreamEachTime(Func<Func<Stream>, ImageSource?> setSourceFromStream)
	{
		// Arrange
		var streamCount = 0;
		var source = setSourceFromStream(() =>
		{
			streamCount++;
			return new MemoryStream(imageBytes);
		});

		// Act
		await ReadAndDisposeAsync(source);
		var secondBytes = await ReadAndDisposeAsync(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(streamCount, Is.EqualTo(2));
			Assert.That(secondBytes, Is.EqualTo(imageBytes));
		}
	}

	[TestCaseSource(nameof(AsyncOverloads))]
	public void SourceFromStream_LoadCanceled_CancelsTokenOfAsyncFunction(Func<Func<CancellationToken, Task<Stream>>, VisualElement> createWithSourceFromStream)
	{
		// Arrange
		var token = CancellationToken.None;
		var control = createWithSourceFromStream(async cancellationToken =>
		{
			token = cancellationToken;
			await Task.Delay(Timeout.Infinite, cancellationToken);
			return new MemoryStream(imageBytes);
		});
		using var loadCancellationSource = new CancellationTokenSource();
		var loadTask = ((IStreamImageSource)((IImageElement)control).Source).GetStreamAsync(loadCancellationSource.Token);

		// Act
		loadCancellationSource.Cancel();

		// Assert
		// Not in one scope: without the cancellation, awaiting the load would hang the test run
		Assert.That(token.IsCancellationRequested, Is.True);
		Assert.That(async () => await loadTask, Throws.InstanceOf<OperationCanceledException>());
	}

	[TestCaseSource(nameof(AsyncOverloads))]
	public void SourceFromStream_SourceReplacedWhileLoading_CancelsTokenOfAsyncFunction(Func<Func<CancellationToken, Task<Stream>>, VisualElement> createWithSourceFromStream)
	{
		// Arrange
		var token = CancellationToken.None;
		var control = createWithSourceFromStream(async cancellationToken =>
		{
			token = cancellationToken;
			await Task.Delay(Timeout.Infinite, cancellationToken);
			return new MemoryStream(imageBytes);
		});
		var loadTask = ((IStreamImageSource)((IImageElement)control).Source).GetStreamAsync(CancellationToken.None);

		// Act
		((BindableObject)control).SetValue(Image.SourceProperty, null);

		// Assert
		// Not in one scope: without the cancellation, awaiting the load would hang the test run
		Assert.That(token.IsCancellationRequested, Is.True);
		Assert.That(async () => await loadTask, Throws.InstanceOf<OperationCanceledException>());
	}

	[Test]
	public void SourceFromStream_NullFunction_ThrowsArgumentNullException()
	{
		// Arrange
		var image = new Image();
		var imageButton = new ImageButton();

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => image.SourceFromStream((Func<Stream?>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("openStream"));
			Assert.That(() => image.SourceFromStream((Func<CancellationToken, Task<Stream>>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("openStreamAsync"));
			Assert.That(() => imageButton.SourceFromStream((Func<Stream?>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("openStream"));
			Assert.That(() => imageButton.SourceFromStream((Func<CancellationToken, Task<Stream>>)null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("openStreamAsync"));
		}
	}

	[Test]
	public void SupportDerivedFromImage()
	{
		// Arrange
		var image = new DerivedImage();

		// Act
		DerivedImage returned = image
			.SourceFromStream(static () => new MemoryStream(imageBytes))
			.SourceFromStream(static _ => Task.FromResult<Stream>(new MemoryStream(imageBytes)));

		// Assert
		Assert.That(returned, Is.SameAs(image));
	}

	[Test]
	public void SupportDerivedFromImageButton()
	{
		// Arrange
		var imageButton = new DerivedImageButton();

		// Act
		DerivedImageButton returned = imageButton
			.SourceFromStream(static () => new MemoryStream(imageBytes))
			.SourceFromStream(static _ => Task.FromResult<Stream>(new MemoryStream(imageBytes)));

		// Assert
		Assert.That(returned, Is.SameAs(imageButton));
	}

	static TestCaseData CreateOverload(string name, Func<Func<Stream>, ImageSource?> setSourceFromStream) => new TestCaseData(setSourceFromStream).SetArgDisplayNames(name);

	// MAUI disposes the stream after a load on Android and Windows
	static async Task<byte[]> ReadAndDisposeAsync(ImageSource? source)
	{
		if (source is not IStreamImageSource streamImageSource)
		{
			throw new InvalidOperationException($"{source} isn't read from a stream");
		}

		await using var stream = await streamImageSource.GetStreamAsync(CancellationToken.None);
		using var bytes = new MemoryStream();
		await stream.CopyToAsync(bytes);

		return bytes.ToArray();
	}

	sealed class DerivedImage : Image;

	sealed class DerivedImageButton : ImageButton;
}