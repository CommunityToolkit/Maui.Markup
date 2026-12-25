using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class HyperlinkExtensionsTests : BaseMarkupTestFixture<Label>
{
	static readonly Uri url = new("https://example.com/terms");

	readonly LauncherStub launcher = new();
	ILauncher? defaultLauncher;

	[SetUp]
	public override void Setup()
	{
		base.Setup();
		defaultLauncher = HyperlinkExtensions.Launcher;
		HyperlinkExtensions.Launcher = launcher;
		launcher.OpenedUrls.Clear();
		launcher.Open = static () => Task.FromResult(true);
	}

	[TearDown]
	public override void TearDown()
	{
		HyperlinkExtensions.Launcher = defaultLauncher ?? throw new InvalidOperationException("Setup didn't run");
		base.TearDown();
	}

	[Test]
	public void Hyperlink_Label_UnderlinesItAndAddsOneTapGesture()
	{
		// Act
		Bindable.Hyperlink(url);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(Bindable.TextDecorations, Is.EqualTo(TextDecorations.Underline));
			Assert.That(Bindable.GestureRecognizers, Has.Count.EqualTo(1).And.All.InstanceOf<TapGestureRecognizer>());
			Assert.That(launcher.OpenedUrls, Is.Empty);
		}
	}

	[Test]
	public void Hyperlink_WithStrikethrough_KeepsIt()
	{
		// Arrange
		Bindable.TextDecorations = TextDecorations.Strikethrough;

		// Act
		Bindable.Hyperlink(url);

		// Assert
		Assert.That(Bindable.TextDecorations, Is.EqualTo(TextDecorations.Underline | TextDecorations.Strikethrough));
	}

	[Test]
	public void Tapped_Label_OpensTheUrlAndTracesNothing()
	{
		// Arrange
		Bindable.Hyperlink(url);
		using var recorder = new TraceRecorder();

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(launcher.OpenedUrls, Has.Count.EqualTo(1).And.All.SameAs(url));
			Assert.That(recorder.Events, Is.Empty);
		}
	}

	[Test]
	public void Hyperlink_CalledAgain_OpensOnlyTheNewUrlAndKeepsTheAppsGesture()
	{
		// Arrange
		var newUrl = new Uri("https://example.com/new");
		var appGesture = new TapGestureRecognizer();
		Bindable.GestureRecognizers.Add(appGesture);

		// Act
		Bindable.Hyperlink(url).Hyperlink(newUrl);
		foreach (var gestureRecognizer in Bindable.GestureRecognizers.OfType<TapGestureRecognizer>().ToArray())
		{
			gestureRecognizer.SendTapped(Bindable);
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(launcher.OpenedUrls, Is.EqualTo(new[] { newUrl }));
			Assert.That(Bindable.GestureRecognizers, Has.Count.EqualTo(2).And.Contain(appGesture));
		}
	}

	[Test]
	public void Hyperlink_SpanCalledAgain_OpensOnlyTheNewUrl()
	{
		// Arrange
		var newUrl = new Uri("https://example.com/new");
		var span = new Span().Hyperlink(url);

		// Act
		span.Hyperlink(newUrl);
		foreach (var gestureRecognizer in span.GestureRecognizers.OfType<TapGestureRecognizer>().ToArray())
		{
			gestureRecognizer.SendTapped(Bindable);
		}

		// Assert
		Assert.That(launcher.OpenedUrls, Is.EqualTo(new[] { newUrl }));
	}

	[Test]
	public void Tapped_Span_OpensTheUrl()
	{
		// Arrange
		var span = new Span().Hyperlink(url);

		// Act
		Tap(span.GestureRecognizers);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(span.TextDecorations, Is.EqualTo(TextDecorations.Underline));
			Assert.That(launcher.OpenedUrls, Has.Count.EqualTo(1).And.All.SameAs(url));
		}
	}

	[Test]
	public void Tapped_LauncherThrows_TracesTheError()
	{
		// Arrange
		launcher.Open = static () => Task.FromException<bool>(new InvalidOperationException("No handler"));
		Bindable.Hyperlink(url);
		using var recorder = new TraceRecorder();

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		Assert.That(recorder.Events, Has.Count.EqualTo(1).And.All.Matches<(TraceEventType Type, string Message)>(
			static traced => traced.Type is TraceEventType.Error && traced.Message.Contains("No handler", StringComparison.Ordinal)));
	}

	[Test]
	public void Tapped_NoAppOpensTheUrl_TracesAWarning()
	{
		// Arrange
		launcher.Open = static () => Task.FromResult(false);
		Bindable.Hyperlink(url);
		using var recorder = new TraceRecorder();

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		Assert.That(recorder.Events, Has.Count.EqualTo(1).And.All.Matches<(TraceEventType Type, string Message)>(
			static traced => traced.Type is TraceEventType.Warning && traced.Message.Contains(url.ToString(), StringComparison.Ordinal)));
	}

	[TestCase("https://example.com/invoice.pdf?sig=secret#secret", "https://example.com/invoice.pdf")]
	[TestCase("myapp://open/item?token=secret", "myapp://open/item")]
	[TestCase("mailto:help@example.com?subject=secret", "mailto:help@example.com")]
	[TestCase("https://example.com/signin#access_token=secret", "https://example.com/signin")]
	[TestCase("terms", "terms")]
	public void Tapped_UrlWithAQueryOrFragment_TracesTheUrlWithoutIt(string address, string tracedAddress)
	{
		// Arrange
		launcher.Open = static () => Task.FromResult(false);
		Bindable.Hyperlink(new Uri(address, UriKind.RelativeOrAbsolute));
		using var recorder = new TraceRecorder();

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		Assert.That(recorder.Events.Single().Message, Does.EndWith($" {tracedAddress}"));
	}

	[Test]
	public void Tapped_LauncherThrowsForAUrlWithAQuery_TracesTheUrlWithoutIt()
	{
		// Arrange
		launcher.Open = static () => Task.FromException<bool>(new InvalidOperationException("No handler"));
		Bindable.Hyperlink(new Uri("https://example.com/invoice.pdf?sig=secret"));
		using var recorder = new TraceRecorder();

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		Assert.That(recorder.Events.Single().Message, Does.Contain(" https://example.com/invoice.pdf failed").And.Not.Contain("secret"));
	}

	[Test]
	public void Hyperlink_NullUrl_ThrowsAndChangesNothing()
	{
		// Arrange
		Uri? missingUrl = null;

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
#pragma warning disable CS8604 // The method must reject a null that the compiler only warns about
			Assert.That(() => Bindable.Hyperlink(missingUrl), Throws.ArgumentNullException);
#pragma warning restore CS8604
			Assert.That(Bindable.TextDecorations, Is.EqualTo(TextDecorations.None));
			Assert.That(Bindable.GestureRecognizers, Is.Empty);
		}
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void Tapped_UppercaseHostInATurkicCulture_OpensTheSameUrl(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
		var uppercaseUrl = new Uri("https://INFO.example/");
		Bindable.Hyperlink(uppercaseUrl);

		// Act
		Tap(Bindable.GestureRecognizers);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(launcher.OpenedUrls, Has.Count.EqualTo(1).And.All.SameAs(uppercaseUrl));
			Assert.That(launcher.OpenedUrls[0].Host, Is.EqualTo("info.example"));
		}
	}

	[Test]
	public void Launcher_NotReplaced_IsMauisDefault()
	{
		// Act & Assert
		Assert.That(defaultLauncher, Is.SameAs(Microsoft.Maui.ApplicationModel.Launcher.Default));
	}

	void Tap(IList<IGestureRecognizer> gestureRecognizers) => ((TapGestureRecognizer)gestureRecognizers[0]).SendTapped(Bindable);

	sealed class LauncherStub : ILauncher
	{
		public List<Uri> OpenedUrls { get; } = [];

		public Func<Task<bool>> Open { get; set; } = static () => Task.FromResult(true);

		public Task<bool> OpenAsync(Uri uri)
		{
			OpenedUrls.Add(uri);
			return Open();
		}

		public Task<bool> CanOpenAsync(Uri uri) => throw new NotSupportedException();

		public Task<bool> OpenAsync(OpenFileRequest request) => throw new NotSupportedException();

		public Task<bool> TryOpenAsync(Uri uri) => throw new NotSupportedException();
	}

	sealed class TraceRecorder : TraceListener
	{
		readonly List<(TraceEventType Type, string Message)> events = [];

		public TraceRecorder() => Trace.Listeners.Add(this);

		public IReadOnlyList<(TraceEventType Type, string Message)> Events => events;

		public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message) => events.Add((eventType, message ?? string.Empty));

		public override void Write(string? message)
		{
		}

		public override void WriteLine(string? message)
		{
		}

		protected override void Dispose(bool disposing)
		{
			Trace.Listeners.Remove(this);
			base.Dispose(disposing);
		}
	}
}