using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The On<Event> methods that Markup's build generates, found in the DLL so that a new event is tested too
class EventMethodTests : BaseMarkupTestFixture
{
	// A method can't take an open generic type, and unlike MultiPage<Page>, no class derives from these with the type that their constraint names
	static readonly string[] eventsWithoutMethods = ["TableSectionBase.CollectionChanged", "TemplatedItemsList.CollectionChanged", "TemplatedItemsList.GroupedCollectionChanged"];

	static readonly string[] eventsWithoutAsyncMethods =
	[
		"Application.ModalPopping", "HybridWebView.WebResourceRequested", "HybridWebView.WebViewInitializing", "WebView.Navigating", "Window.Backgrounding", "Window.ModalPopping"
	];

	// One line per type. The tests read the events from .NET MAUI, so only this list shows which ones a .NET MAUI update adds or takes away.
	static readonly string[] eventsWithMethods =
	[
		"Application: ModalPopped, ModalPopping, ModalPushed, ModalPushing, PageAppearing, PageDisappearing, RequestedThemeChanged",
		"BaseShellItem: Appearing, Disappearing",
		"BindableObject: BindingContextChanged, PropertyChanged, PropertyChanging",
		"Button: Clicked, Pressed, Released",
		"CarouselView: CurrentItemChanged, PositionChanged",
		"Cell: Appearing, Disappearing, Tapped",
		"CheckBox: CheckedChanged",
		"ColumnDefinition: SizeChanged",
		"DatePicker: Closed, DateSelected, Opened",
		"Editor: Completed",
		"Element: ChildAdded, ChildRemoved, DescendantAdded, DescendantRemoved, HandlerChanged, HandlerChanging, ParentChanged, ParentChanging",
		"Entry: Completed",
		"FlyoutPage: IsPresentedChanged",
		"GeometryGroup: InvalidateGeometryRequested",
		"GradientBrush: InvalidateGradientBrushRequested",
		"GraphicsView: CancelInteraction, DragInteraction, EndHoverInteraction, EndInteraction, MoveHoverInteraction, StartHoverInteraction, StartInteraction",
		"HybridWebView: RawMessageReceived, WebResourceRequested, WebViewInitialized, WebViewInitializing",
		"ImageButton: Clicked, Pressed, Released",
		"InputView: TextChanged",
		"ItemsView: RemainingItemsThresholdReached, ScrollToRequested, Scrolled",
		"MenuItem: Clicked",
		"MultiPage: CurrentPageChanged, PagesChanged",
		"NavigationPage: Popped, PoppedToRoot, Pushed",
		"Page: Appearing, Disappearing, NavigatedFrom, NavigatedTo, NavigatingFrom",
		"Picker: Closed, Opened, SelectedIndexChanged",
		"RadioButton: CheckedChanged",
		"RefreshView: Refreshing",
		"ReorderableItemsView: ReorderCompleted",
		"RowDefinition: SizeChanged",
		"ScrollView: Scrolled",
		"SearchBar: SearchButtonPressed",
		"SearchHandler: Focused, Unfocused",
		"SelectableItemsView: SelectionChanged",
		"Shell: Navigated, Navigating",
		"Slider: DragCompleted, DragStarted, ValueChanged",
		"StateTriggerBase: IsActiveChanged",
		"Stepper: ValueChanged",
		"SwipeItem: Invoked",
		"SwipeItemView: Invoked",
		"SwipeItems: CollectionChanged",
		"SwipeView: SwipeChanging, SwipeEnded, SwipeStarted",
		"Switch: Toggled",
		"TimePicker: Closed, Opened, TimeSelected",
		"VisualElement: ChildrenReordered, Focused, Loaded, MeasureInvalidated, SizeChanged, Unfocused, Unloaded",
		"WebView: Navigated, Navigating, ProcessTerminated",
		"Window: Activated, Backgrounding, Created, Deactivated, Destroying, DisplayDensityChanged, ModalPopped, ModalPopping, ModalPushed, ModalPushing, PopCanceled, Resumed, SizeChanged, Stopped"
	];

	// What a handler can set or call on the args. .NET MAUI uses it in the events of eventsWithoutAsyncMethods and in Shell.Navigating, and ignores it in the others.
	static readonly string[] eventsWithArgsThatAHandlerCanChange =
	[
		"Application.ModalPopping (Cancel)",
		"HybridWebView.WebResourceRequested (Handled, PlatformArgs, SetResponse)",
		"HybridWebView.WebViewInitialized (PlatformArgs)",
		"HybridWebView.WebViewInitializing (PlatformArgs)",
		"ItemsView.Scrolled (CenterItemIndex, FirstVisibleItemIndex, HorizontalDelta, HorizontalOffset, LastVisibleItemIndex, VerticalDelta, VerticalOffset)",
		"Shell.Navigating (Cancel, GetDeferral)",
		"SwipeView.SwipeChanging (Offset, SwipeDirection)",
		"SwipeView.SwipeEnded (IsOpen, SwipeDirection)",
		"SwipeView.SwipeStarted (SwipeDirection)",
		"WebView.Navigating (Cancel)",
		"WebView.ProcessTerminated (PlatformArgs)",
		"Window.Backgrounding (State)",
		"Window.ModalPopping (Cancel)"
	];

	static IEnumerable<TestCaseData> EventMethods => GetEventMethods().Select(static method => new TestCaseData(method)
		.SetArgDisplayNames(method.DeclaringType!.Name, method.Name, string.Join(", ", GetHandlerType(method).GetGenericArguments().Select(static type => type.Name).Prepend(GetHandlerType(method).Name.Split('`')[0]))));

	[Test]
	public void EveryMauiEvent_HasItsMethods()
	{
		// Arrange
		var expected = GetMauiEvents().Where(static mauiEvent => !eventsWithoutMethods.Contains(GetEventName(mauiEvent)))
			.SelectMany(static mauiEvent => GetExpectedHandlers(mauiEvent).Select(handler => $"{GetEventName(mauiEvent)}: {handler}"));

		// Act
		var actual = GetEventMethods()
			// Methods kept by hand for an event that .NET MAUI made obsolete or hid, as AGENTS.md says
			.Where(static method => !method.IsDefined(typeof(ObsoleteAttribute)))
			.Select(static method => $"{GetEventName(GetEvent(method))}: {DescribeHandler(GetHandlerType(method))}").ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EquivalentTo(expected));

			// The number changes without a new event when the args of one get their first property
			Assert.That(actual, Has.Count.EqualTo(586));
		}
	}

	[Test]
	public void EventsWithMethods_AreTheListedOnes()
	{
		// Act
		var events = GetEventMethods().Select(GetEvent)
			.GroupBy(static mauiEvent => mauiEvent.DeclaringType!.Name.Split('`')[0], static mauiEvent => mauiEvent.Name)
			.Select(static type => $"{type.Key}: {string.Join(", ", type.Distinct().Order(StringComparer.Ordinal))}");

		// Assert
		Assert.That(events, Is.EquivalentTo(eventsWithMethods),
			"A new event: read what .NET MAUI does right after it raises it, and add a MarkupEvent row to MarkupEvents.cs if it needs one. A missing event: its methods are gone, and apps that call them stop compiling. AGENTS.md says how to keep them. Then update this list.");
	}

	[Test]
	public void EventsWithArgsThatAHandlerCanChange_AreReviewed()
	{
		// Act
		var events = GetMauiEvents().Select(static mauiEvent => (Name: GetEventName(mauiEvent), Members: GetMembersThatAHandlerCanChange(GetArgsType(mauiEvent))))
			.Where(static mauiEvent => mauiEvent.Members.Count > 0)
			.Select(static mauiEvent => $"{mauiEvent.Name} ({string.Join(", ", mauiEvent.Members)})");

		// Assert
		Assert.That(events, Is.EquivalentTo(eventsWithArgsThatAHandlerCanChange),
			"Read what .NET MAUI does right after it raises the new event. If it uses what the handler sets, add a MarkupEvent row with HasAsyncMethods = false to MarkupEvents.cs. Then add the event to this list.");
	}

	[TestCaseSource(nameof(EventMethods))]
	public void EveryEventMethod_RunsItsHandlerOnce(MethodInfo eventMethod)
	{
		// Arrange
		var element = CreateElement(GetEvent(eventMethod).DeclaringType!);
		var args = CreateArgs(GetEvent(eventMethod));
		var calls = new List<object?[]>();
		var method = Close(eventMethod, element.GetType());
		var handler = CreateHandler(method.GetParameters()[1].ParameterType, arguments => { calls.Add(arguments); return Task.CompletedTask; });
		var result = method.Invoke(null, [element, handler]);

		// Act
		RaiseEvent(element, GetEvent(eventMethod), args);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result, Is.SameAs(element));
			Assert.That(calls, Has.Count.EqualTo(1));
			Assert.That(calls.Single(), Is.EqualTo(GetHandlerType(eventMethod).GetMethod("Invoke")!.GetParameters().Length switch
			{
				0 => Array.Empty<object>(),
				1 => [args],
				_ => [element, args]
			}).Using<AppThemeChangedEventArgs>(static (first, second) => first.GetType() == second.GetType()));
		}
	}

	// .NET MAUI keeps some handlers only weakly, and Markup's wrapper must not disappear before the app's own handler does
	[Test]
	public void EveryEventMethod_AfterGarbageCollection_StillRunsItsHandler()
	{
		// Arrange
		var lostHandlers = new HashSet<MethodInfo>(GetEventMethods());
		var subscriptions = lostHandlers.Select(eventMethod =>
		{
			var element = GetEvent(eventMethod).DeclaringType == typeof(Application) ? new Application() : CreateElement(GetEvent(eventMethod).DeclaringType!);
			var method = Close(eventMethod, element.GetType());
			var handler = CreateHandler(method.GetParameters()[1].ParameterType, _ => { lostHandlers.Remove(eventMethod); return Task.CompletedTask; });
			method.Invoke(null, [element, handler]);

			return (Element: element, EventMethod: eventMethod, Handler: handler);
		}).ToList();

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Act
		foreach (var (element, eventMethod, _) in subscriptions)
		{
			RaiseEvent(element, GetEvent(eventMethod), CreateArgs(GetEvent(eventMethod)));
		}

		// Assert
		Assert.That(lostHandlers, Is.Empty);
		GC.KeepAlive(subscriptions);
	}

	// A page can add a theme handler and needs no way to remove it, because .NET MAUI doesn't keep the page for it
	[Test]
	public void OnRequestedThemeChanged_PageThatAddsItsMethod_IsCollected()
	{
		// Arrange
		var application = new Application();

		// Act
		var page = AddThemeHandler(application);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Assert
		Assert.That(page.IsAlive, Is.False);
		GC.KeepAlive(application);

		// In a method of its own, so that no local of the test keeps the page
		[MethodImpl(MethodImplOptions.NoInlining)]
		static WeakReference AddThemeHandler(Application application)
		{
			var page = new ThemedPage();
			application.OnRequestedThemeChanged(page.UpdateColors);

			return new(page);
		}
	}

	// A static method belongs to no object, so the application keeps it
	[Test]
	public void OnRequestedThemeChanged_SeveralHandlersOfOnePage_AllRunAfterGarbageCollection()
	{
		// Arrange
		var application = new Application();
		var page = new ThemedPage();
		ThemedPage.StaticHandlerTheme = AppTheme.Unspecified;
		AddThemeHandlers(application, page);

		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();

		// Act
		application.UserAppTheme = AppTheme.Dark;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(page.BackgroundColor, Is.EqualTo(Colors.Black));
			Assert.That(page.Title, Is.EqualTo("Dark"));
			Assert.That(ThemedPage.StaticHandlerTheme, Is.EqualTo(AppTheme.Dark));
		}

		// In a method of its own, so that no local of the test keeps the handlers
		[MethodImpl(MethodImplOptions.NoInlining)]
		static void AddThemeHandlers(Application application, ThemedPage page) => application
			.OnRequestedThemeChanged(page.UpdateColors)
			.OnRequestedThemeChanged(page.UpdateTitle)
			.OnRequestedThemeChanged(ThemedPage.HandleThemeInStaticMethod);
	}

	[Test]
	public void OnNavigating_SetsCancel_MauiCancelsTheNavigation()
	{
		// Arrange
		var webView = new WebView().OnNavigating(static e => e.Cancel = !e.Url.StartsWith("https://", StringComparison.Ordinal));

		// Act
		var isHttpCanceled = ((IWebView)webView).Navigating(WebNavigationEvent.NewPage, "http://example.com");
		var isHttpsCanceled = ((IWebView)webView).Navigating(WebNavigationEvent.NewPage, "https://example.com");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(isHttpCanceled, Is.True);
			Assert.That(isHttpsCanceled, Is.False);
		}
	}

	[Test]
	public async Task OnModalPopping_SetsCancel_ModalPageStaysOpen()
	{
		// Arrange
		var modalPage = new ContentPage();
		var window = new Window(new ContentPage()).OnModalPopping(static e => e.Cancel = true);
		await window.Navigation.PushModalAsync(modalPage);

		// Act
		await window.Navigation.PopModalAsync();

		// Assert
		Assert.That(window.Navigation.ModalStack, Is.EqualTo(new[] { modalPage }));
	}

	[Test]
	public async Task OnClicked_AsyncHandler_RunsToItsEnd()
	{
		// Arrange
		var saveSource = new TaskCompletionSource();
		var statusLabel = new Label();
		IButtonController button = new Button().OnClicked(async () =>
		{
			await saveSource.Task;
			statusLabel.Text = "Saved";
		});

		// Act
		button.SendClicked();
		var textWhileSaving = statusLabel.Text;
		saveSource.SetResult();
		await saveSource.Task;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textWhileSaving, Is.Null);
			Assert.That(statusLabel.Text, Is.EqualTo("Saved"));
		}
	}

	[Test]
	public void SupportDerivedFromButton()
	{
		// Arrange
		var derivedButton = new DerivedButton();
		DerivedButton? sender = null;

		// Act
		DerivedButton button = derivedButton
			.OnPressed(static () => { })
			.OnClicked((clickedButton, _) => sender = clickedButton)
			.OnPropertyChanged(static e => { })
			.OnLoaded(static () => Task.CompletedTask);
		((IButtonController)button).SendClicked();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(button, Is.SameAs(derivedButton));
			Assert.That(sender, Is.SameAs(derivedButton));
		}
	}

	// Each async method shares one of these three shapes, and an app's async void handler would post its exception the same way
	[Test]
	public void AsyncHandlers_ThatThrow_SurfaceOnTheContextThatRaisedTheEvent()
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var entry = new Entry()
			.OnTextChanged(static () => throw new InvalidOperationException("no parameters"))
			.OnTextChanged(static async e => { await Task.CompletedTask; throw new InvalidOperationException("args"); })
			.OnTextChanged(static async (sender, e) => { await Task.CompletedTask; throw new InvalidOperationException("sender and args"); });

		// Act
		entry.Text = "a";

		// Assert
		Assert.That(context.Exceptions.Select(static exception => exception.Message), Is.EqualTo(new[] { "no parameters", "args", "sender and args" }));
	}

	[TestCaseSource(nameof(EventMethods))]
	public void EveryEventMethod_NullHandler_ThrowsArgumentNullException(MethodInfo eventMethod)
	{
		// Arrange
		var element = CreateElement(GetEvent(eventMethod).DeclaringType!);

		// Act & Assert
		Assert.That(() => Close(eventMethod, element.GetType()).Invoke(null, [element, null]),
			Throws.InnerException.TypeOf<ArgumentNullException>().With.InnerException.Property(nameof(ArgumentNullException.ParamName)).EqualTo(eventMethod.GetParameters()[1].Name));
	}

	static IEnumerable<EventInfo> GetMauiEvents() => typeof(BindableObject).Assembly.GetExportedTypes()
		.Where(static type => type.IsAssignableTo(typeof(BindableObject)) && !type.IsAssignableTo(typeof(IGestureRecognizer)) && !type.IsDefined(typeof(ObsoleteAttribute), inherit: false))
		.SelectMany(static type => type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
		.Where(static mauiEvent => mauiEvent.EventHandlerType!.GetMethod("Invoke")!.GetParameters() is [{ ParameterType: Type senderType }, _] && senderType == typeof(object)
			&& !mauiEvent.IsDefined(typeof(ObsoleteAttribute))
			&& mauiEvent.GetCustomAttribute<EditorBrowsableAttribute>()?.State is not EditorBrowsableState.Never);

	// PlatformArgs has no members here, but on a device it holds platform objects whose settings a handler can change
	static List<string> GetMembersThatAHandlerCanChange(Type argsType) => argsType.IsAssignableTo(typeof(BindableObject)) ? [] :
	[
		.. argsType.GetProperties().Where(static property => property.SetMethod is { IsPublic: true } || property.Name is "PlatformArgs").Select(static property => property.Name)
			.Concat(argsType.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(static method => !method.IsSpecialName && method.DeclaringType != typeof(object)).Select(static method => method.Name))
			.Distinct()
			.Order(StringComparer.Ordinal)
	];

	static Delegate CreateHandler(Type handlerType, Func<object?[], Task> handle)
	{
		var invokeMethod = handlerType.GetMethod("Invoke")!;
		var parameters = invokeMethod.GetParameters().Select(static parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
		var call = Expression.Invoke(Expression.Constant(handle), Expression.NewArrayInit(typeof(object), parameters));

		return Expression.Lambda(handlerType, call, parameters).Compile();
	}

	static void RaiseEvent(BindableObject element, EventInfo eventInfo, object args)
	{
		if (eventInfo.Name is nameof(Application.RequestedThemeChanged))
		{
			((Application)element).UserAppTheme = AppTheme.Dark;
			return;
		}

		var fieldName = eventInfo.Name switch
		{
			nameof(VisualElement.Loaded) => "_loaded",
			nameof(VisualElement.Unloaded) => "_unloaded",
			_ => eventInfo.Name
		};
		var field = eventInfo.DeclaringType!.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)
			?? throw new NotSupportedException($"{GetEventName(eventInfo)} has no field with its handlers: raise it in {nameof(RaiseEvent)}");

		((Delegate?)field.GetValue(element))?.DynamicInvoke(element, args);
	}

	static object CreateArgs(EventInfo eventInfo)
	{
		var argsType = GetArgsType(eventInfo);

		return argsType == typeof(EventArgs) ? EventArgs.Empty : argsType == typeof(Page) ? new Page() : RuntimeHelpers.GetUninitializedObject(argsType);
	}

	static BindableObject CreateElement(Type declaringType) => declaringType.Name switch
	{
		nameof(BindableObject) or nameof(Element) or nameof(VisualElement) => new Label(),
		nameof(Application) => Application.Current!,
		nameof(BaseShellItem) => new ShellContent(),
		nameof(Cell) => new CustomCell(),
		nameof(GradientBrush) => new LinearGradientBrush(),
		nameof(InputView) => new Entry(),
		nameof(ItemsView) or nameof(SelectableItemsView) or nameof(ReorderableItemsView) => new CollectionView(),
		nameof(StateTriggerBase) => new StateTrigger(),
		"MultiPage`1" => new TabbedPage(),
		_ => (BindableObject)Activator.CreateInstance(declaringType)!
	};

	// The generated methods and Shell's hand-written async ones
	static List<MethodInfo> GetEventMethods() =>
	[
		.. typeof(VisualElementExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.Name.StartsWith("On", StringComparison.Ordinal)
				// .NET MAUI has no event for it, so SearchHandlerExtensionsTests covers it
				&& method.Name is not nameof(SearchHandlerExtensions.OnQueryChanged)
				&& method.GetGenericArguments().Length < 2
				&& method.GetParameters() is [_, ParameterInfo handler] && handler.ParameterType.IsSubclassOf(typeof(Delegate)))
	];

	static EventInfo GetEvent(MethodInfo eventMethod)
	{
		var receiverType = eventMethod.GetParameters()[0].ParameterType;
		var declaringType = receiverType.IsGenericParameter ? receiverType.GetGenericParameterConstraints().Single() : receiverType;

		return declaringType.GetEvent(eventMethod.Name["On".Length..], BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
	}

	static string GetEventName(EventInfo eventInfo) => $"{eventInfo.DeclaringType!.Name.Split('`')[0]}.{eventInfo.Name}";

	static Type GetHandlerType(MethodInfo eventMethod) => eventMethod.GetParameters()[1].ParameterType;

	static Type GetArgsType(EventInfo eventInfo) => eventInfo.EventHandlerType!.GetMethod("Invoke")!.GetParameters()[1].ParameterType;

	static MethodInfo Close(MethodInfo eventMethod, Type elementType) => eventMethod.IsGenericMethodDefinition ? eventMethod.MakeGenericMethod(elementType) : eventMethod;

	static string DescribeHandler(Type handlerType) => $"{handlerType.Name.Split('`')[0]}({string.Join(", ", handlerType.GetGenericArguments().Select(static type => type.IsGenericParameter || type == typeof(RowDefinition) || type == typeof(ColumnDefinition) ? "sender" : type.Name))})";

	static IEnumerable<string> GetExpectedHandlers(EventInfo eventInfo)
	{
		var args = GetArgsType(eventInfo);
		List<string> parameters = ["", $"sender, {args.Name}"];
		if (args.GetProperties(BindingFlags.Public | BindingFlags.Instance).Length > 0)
		{
			parameters.Add(args.Name);
		}

		return eventsWithoutAsyncMethods.Contains(GetEventName(eventInfo))
			? parameters.Select(static list => $"Action({list})")
			: parameters.SelectMany(static list => new[] { $"Action({list})", $"Func({(list.Length is 0 ? "" : list + ", ")}Task)" });
	}

	sealed class DerivedButton : Button;

	sealed class ThemedPage : ContentPage
	{
		public static AppTheme StaticHandlerTheme { get; set; }

		public static void HandleThemeInStaticMethod(AppThemeChangedEventArgs e) => StaticHandlerTheme = e.RequestedTheme;

		public void UpdateColors(AppThemeChangedEventArgs e) => BackgroundColor = e.RequestedTheme is AppTheme.Dark ? Colors.Black : Colors.White;

		public void UpdateTitle(AppThemeChangedEventArgs e) => Title = e.RequestedTheme.ToString();
	}

	sealed class CustomCell : Cell;
}