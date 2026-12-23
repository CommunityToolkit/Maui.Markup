using CommunityToolkit.Maui.Markup;

// Every public event of .NET MAUI's bindable types becomes On<Event> methods. A row below adds what the generator can't read from the event's declaration.

[assembly: MarkupEvents]

// MAUI reads what the handler set as soon as the handler returns
[assembly: MarkupEvent(typeof(WebView), nameof(WebView.Navigating), HasAsyncMethods = false,
	Remarks = "To stop the navigation, set <see cref=\"global::Microsoft.Maui.Controls.WebNavigatingEventArgs.Cancel\"/> before the handler returns. The handler can't be async, because .NET MAUI reads the value as soon as it returns.")]
[assembly: MarkupEvent(typeof(HybridWebView), nameof(HybridWebView.WebViewInitializing), HasAsyncMethods = false,
	Remarks = "Change the settings in <see cref=\"global::Microsoft.Maui.Controls.WebViewInitializingEventArgs.PlatformArgs\"/> before the handler returns. The handler can't be async, because .NET MAUI creates the web view as soon as it returns.")]
[assembly: MarkupEvent(typeof(HybridWebView), nameof(HybridWebView.WebResourceRequested), HasAsyncMethods = false,
	Remarks = "To answer the request, set <see cref=\"global::Microsoft.Maui.Controls.WebViewWebResourceRequestedEventArgs.Handled\"/> and call <c>SetResponse</c> before the handler returns. The handler can't be async, but <c>SetResponse</c> takes a <see cref=\"global::System.Threading.Tasks.Task{TResult}\"/> for content that is still loading. On Android, .NET MAUI raises the event on a background thread.")]
[assembly: MarkupEvent(typeof(Window), nameof(Window.ModalPopping), HasAsyncMethods = false,
	Remarks = "To keep the modal page open, set <see cref=\"global::Microsoft.Maui.Controls.ModalPoppingEventArgs.Cancel\"/> before the handler returns. The handler can't be async, because .NET MAUI reads the value as soon as it returns.")]
[assembly: MarkupEvent(typeof(Application), nameof(Application.ModalPopping), HasAsyncMethods = false,
	Remarks = "To keep the modal page open, set <see cref=\"global::Microsoft.Maui.Controls.ModalPoppingEventArgs.Cancel\"/> before the handler returns. The handler can't be async, because .NET MAUI reads the value as soon as it returns.")]
[assembly: MarkupEvent(typeof(Window), nameof(Window.Backgrounding), HasAsyncMethods = false,
	Remarks = "Add what the app must restore to <see cref=\"global::Microsoft.Maui.Controls.BackgroundingEventArgs.State\"/> before the handler returns. The handler can't be async, because .NET MAUI saves the state as soon as it returns.")]

// The async methods are in ShellExtensions.cs, because they make the navigation wait
[assembly: MarkupEvent(typeof(Shell), nameof(Shell.Navigating), HasAsyncMethods = false,
	Remarks = "To stop the navigation, call <see cref=\"global::Microsoft.Maui.Controls.ShellNavigatingEventArgs.Cancel\"/> before the handler returns. A handler that returns a <see cref=\"global::System.Threading.Tasks.Task\"/> can also call it after an <see langword=\"await\"/>.")]

[assembly: MarkupEvent(typeof(Application), nameof(Application.RequestedThemeChanged), IsWeak = true,
	Remarks = "As with <c>+=</c>, .NET MAUI keeps the handler only while the object that it belongs to is in memory. Pass a method of the application, a page or a service. A lambda that uses a local variable or a parameter of the method around it stops running after a garbage collection.")]

[assembly: MarkupEvent(typeof(HybridWebView), nameof(HybridWebView.RawMessageReceived),
	Remarks = "On Android, .NET MAUI raises the event on a background thread. Use the control's <see cref=\"global::Microsoft.Maui.Controls.BindableObject.Dispatcher\"/> to change the UI.")]
[assembly: MarkupEvent(typeof(Element), nameof(Element.HandlerChanged),
	Remarks = "The event is also raised when the handler is removed, so <see cref=\"global::Microsoft.Maui.Controls.Element.Handler\"/> can be <see langword=\"null\"/>.")]
[assembly: MarkupEvent(typeof(Slider), nameof(Slider.ValueChanged),
	Remarks = "The event is also raised when a new <see cref=\"global::Microsoft.Maui.Controls.Slider.Minimum\"/> or <see cref=\"global::Microsoft.Maui.Controls.Slider.Maximum\"/> moves the value.")]
[assembly: MarkupEvent(typeof(Stepper), nameof(Stepper.ValueChanged),
	Remarks = "The event is also raised when a new <see cref=\"global::Microsoft.Maui.Controls.Stepper.Minimum\"/> or <see cref=\"global::Microsoft.Maui.Controls.Stepper.Maximum\"/> moves the value.")]
[assembly: MarkupEvent(typeof(VisualElement), nameof(VisualElement.Loaded),
	Remarks = "The event is raised each time the element is added to a window. When it is already in one, the handler also runs right away.")]