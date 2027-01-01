using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.ObjectInitializerVerifier;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class ObjectInitializerCodeFixTests
{
	[Test]
	public async Task Fix_OneLineInitializer_WritesCallsOnOneLine()
	{
		// Arrange
		const string before = """
			class V
			{
				View Create() => [|new FlexLayout|] { Direction = FlexDirection.Column, Children = { [|new Label|] { Text = "Hi" }, new Button() } };
			}
			""";
		const string after = """
			class V
			{
				View Create() => new FlexLayout().Direction(FlexDirection.Column).Children(new Label().Text("Hi"), new Button());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ManyLineInitializer_WritesOneCallPerLine()
	{
		// Arrange
		const string before = """
			class V : ContentPage
			{
				public V()
				{
					Content = [|new FlexLayout|]
					{
						Direction = FlexDirection.Column,
						Children = { [|new Label|] { Text = "Hi" }, new Button() }
					};
				}
			}
			""";
		const string after = """
			class V : ContentPage
			{
				public V()
				{
					Content = new FlexLayout()
						.Direction(FlexDirection.Column)
						.Children(new Label().Text("Hi"), new Button());
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_EntryInitializer_UsesTheInputMethods()
	{
		// Arrange
		const string before = """
			class V : ContentPage
			{
				public V(System.Windows.Input.ICommand command)
				{
					Content = [|new Entry|]
					{
						Placeholder = "Email",
						Keyboard = Keyboard.Email,
						IsSpellCheckEnabled = false,
						IsPassword = true,
						MaxLength = 64,
						ReturnType = ReturnType.Go,
						ReturnCommand = command,
						ReturnCommandParameter = 1,
						ClearButtonVisibility = ClearButtonVisibility.WhileEditing
					};
				}
			}
			""";
		const string after = """
			class V : ContentPage
			{
				public V(System.Windows.Input.ICommand command)
				{
					Content = new Entry()
						.Placeholder("Email")
						.Keyboard(Keyboard.Email)
						.IsSpellCheckEnabled(false)
						.IsPassword(true)
						.MaxLength(64)
						.ReturnType(ReturnType.Go)
						.ReturnCommand(command)
						.ReturnCommandParameter(1)
						.ClearButtonVisibility(ClearButtonVisibility.WhileEditing);
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ToggleRangeAndProgressControls_CallsTheirMethodsInTheSameOrder()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Switch|] { IsToggled = true, OnColor = Colors.Green, OffColor = Colors.Gray, ThumbColor = Colors.White };
				View B(System.Windows.Input.ICommand accept) => [|new CheckBox|] { Color = Colors.Orange, Command = accept, CommandParameter = "terms", IsChecked = true };
				View C(System.Windows.Input.ICommand accept) => [|new CheckBox|] { IsChecked = true, Command = accept };
				View D() => [|new Slider|] { Minimum = 0, Maximum = 100, MinimumTrackColor = Colors.Orange, ThumbColor = Colors.White };
				View E() => [|new Stepper|] { Minimum = 1, Maximum = 10, Increment = 1, Value = 1 };
				View F() => [|new RadioButton|] { Content = "Standard", Value = 1, IsChecked = true };
				View G() => [|new ProgressBar|] { ProgressColor = Colors.Green, Progress = 0.25 };
				View H() => [|new ActivityIndicator|] { Color = Colors.Orange, IsRunning = true };
			}
			""";
		const string after = """
			class V
			{
				View A() => new Switch().IsToggled(true).OnColor(Colors.Green).OffColor(Colors.Gray).ThumbColor(Colors.White);
				View B(System.Windows.Input.ICommand accept) => new CheckBox().Color(Colors.Orange).Command(accept).CommandParameter("terms").IsChecked(true);
				View C(System.Windows.Input.ICommand accept) => new CheckBox().IsChecked(true).Command(accept);
				View D() => new Slider().Minimum(0).Maximum(100).MinimumTrackColor(Colors.Orange).ThumbColor(Colors.White);
				View E() => new Stepper().Minimum(1).Maximum(10).Increment(1).Value(1);
				View F() => new RadioButton().Content("Standard").Value(1).IsChecked(true);
				View G() => new ProgressBar().ProgressColor(Colors.Green).Progress(0.25);
				View H() => new ActivityIndicator().Color(Colors.Orange).IsRunning(true);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ViewInContentAndAPropertyThatStays_MovesTheView()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new RadioButton|] { Visual = VisualMarker.Default, Content = [|new Label|] { Text = "Cat" }, Value = 1 };
				View B(bool isWide) => [|new Border|] { Visual = VisualMarker.Default, Content = isWide ? new Grid() : new Label() };
			}
			""";
		const string after = """
			class V
			{
				View A() => new RadioButton { Visual = VisualMarker.Default }.Content(new Label().Text("Cat")).Value(1);
				View B(bool isWide) => new Border { Visual = VisualMarker.Default }.Content(isWide ? new Grid() : new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_RangeSetsMaximumAgain_KeepsBothCalls()
	{
		// Arrange
		const string before = """
			class V
			{
				View Create() => [|new Slider|] { Maximum = 100 }.Range(0, 200);
			}
			""";
		const string after = """
			class V
			{
				View Create() => new Slider().Maximum(100).Range(0, 200);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CallsFollowInitializer_LinesThemUpWithNewCalls()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|]
				{
					Text = "a",
					FontSize = 24,
				}.Row(1)
				.Column(2);

				View B() => [|new Entry|]
				{
					Placeholder = "x"
				}
				.Row(0).Margins(
					left: 1,
					top: 2)
				.Column(1);

				View C() => [|new Entry|] { Placeholder = "x", HeightRequest = 40 }.Row(1);

				View D() => [|new Entry|]
				{
					Placeholder = "x"
				}
					.Row(0)
					.Margins(
						left: 1,
						top: 2);
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label()
					.Text("a")
					.FontSize(24)
					.Row(1)
					.Column(2);

				View B() => new Entry()
					.Placeholder("x")
					.Row(0).Margins(
						left: 1,
						top: 2)
					.Column(1);

				View C() => new Entry().Placeholder("x").Height(40).Row(1);

				View D() => new Entry()
					.Placeholder("x")
					.Row(0)
					.Margins(
						left: 1,
						top: 2);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ConvertedRenamedAndKnownValues_CallsMatchingMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(bool on, Brush brush) => [|new Label|] { Margin = 4, Background = on ? Colors.Red : brush, HeightRequest = 24, WidthRequest = 3, MinimumHeightRequest = 1, MinimumWidthRequest = 2, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.End, FontAttributes = FontAttributes.Bold };
				View B() => [|new Image|] { Source = "a.png", Aspect = Aspect.AspectFill, Opacity = 1 };
				View C() => [|new Label|] { Margin = new(10), Padding = new Thickness(1, 2) };
				View D() => [|new Label|] { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, FontAttributes = FontAttributes.Italic };
				View E() => [|new Label|] { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
				View F() => [|new Label|] { HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.Fill };
			}
			""";
		const string after = """
			class V
			{
				View A(bool on, Brush brush) => new Label().Margin(4).Background(on ? Colors.Red : brush).Height(24).Width(3).MinHeight(1).MinWidth(2).CenterHorizontal().Bottom().Bold();
				View B() => new Image().Source("a.png").Aspect(Aspect.AspectFill).Opacity(1);
				View C() => new Label().Margin(new(10)).Padding(new Thickness(1, 2));
				View D() => new Label().Start().Top().Italic();
				View E() => new Label().End().CenterVertical();
				View F() => new Label().FillHorizontal().FillVertical();
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_RoundedBorder_UsesTheMarkupMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View Create() => [|new Border|]
				{
					StrokeShape = [|new RoundRectangle|] { CornerRadius = new CornerRadius(12) },
					Stroke = Colors.Gray,
					StrokeThickness = 1,
					Content = [|new Label|] { Text = "Hello" }
				};
			}
			""";
		const string after = """
			class V
			{
				View Create() => new Border()
					.StrokeShape(new RoundRectangle().CornerRadius(new CornerRadius(12)))
					.Stroke(Colors.Gray)
					.StrokeThickness(1)
					.Content(new Label().Text("Hello"));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_PropertiesWithAShorthand_UseTheirOwnMethod()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(IShape shape) => [|new Border|] { StrokeShape = shape };
				View B(Geometry geometry) => [|new Microsoft.Maui.Controls.Shapes.Path|] { Data = geometry };
				View C(IDrawable drawable) => [|new GraphicsView|] { Drawable = drawable };
				View D(Geometry geometry) => [|new Image|] { Clip = geometry };
			}
			""";
		const string after = """
			class V
			{
				View A(IShape shape) => new Border().StrokeShape(shape);
				View B(Geometry geometry) => new Microsoft.Maui.Controls.Shapes.Path().Data(geometry);
				View C(IDrawable drawable) => new GraphicsView().Drawable(drawable);
				View D(Geometry geometry) => new Image().Clip(geometry);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ButtonWithIconBorderAndCommand_CallsButtonMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View Create(System.Windows.Input.ICommand saveCommand, object item) => [|new Button|]
				{
					Text = "Save",
					CornerRadius = 8,
					BorderWidth = 2,
					BorderColor = Colors.Red,
					ImageSource = "save.png",
					ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 8),
					LineBreakMode = LineBreakMode.TailTruncation,
					Command = saveCommand,
					CommandParameter = item
				};
			}
			""";
		const string after = """
			class V
			{
				View Create(System.Windows.Input.ICommand saveCommand, object item) => new Button()
					.Text("Save")
					.CornerRadius(8)
					.BorderWidth(2)
					.BorderColor(Colors.Red)
					.ImageSource("save.png")
					.ContentLayout(new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 8))
					.LineBreakMode(LineBreakMode.TailTruncation)
					.Command(saveCommand)
					.CommandParameter(item);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_SwipeItemTextColor_CallsTextColor()
	{
		// Arrange
		const string before = """
			class V { object A() => [|new SwipeItem|] { TextColor = Colors.Red }; }
			""";
		const string after = """
			class V { object A() => new SwipeItem().TextColor(Colors.Red); }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_FirstMembersHaveNoMethod_KeepsThemInInitializer()
	{
		// Arrange
		const string before = """
			class V : ContentPage
			{
				public V()
				{
					Content = [|new Grid|]
					{
						Visual = VisualMarker.Default,

						Frame = CreateContext(
							(Row.Title, 20),
							(Row.Body, Star)),

						Padding = 12,
						Children =
						{
							[|new Label|]
							{
								Text = "Title",
								FontSize = 24, // big
							}.Row(Row.Title),

							// the body
							[|new Label|]
							{
								Text = "Body"
							}
							.Row(Row.Body),
						}
					};
				}

				static Microsoft.Maui.Graphics.Rect CreateContext(params (Row Name, GridLength Height)[] rows) => default;
				enum Row { Title, Body }
			}
			""";
		const string after = """
			class V : ContentPage
			{
				public V()
				{
					Content = new Grid
					{
						Visual = VisualMarker.Default,

						Frame = CreateContext(
							(Row.Title, 20),
							(Row.Body, Star))
					}
					.Padding(12)
					.Children(
						new Label()
							.Text("Title")
							.FontSize(24) // big
							.Row(Row.Title),

						// the body
						new Label()
							.Text("Body")
							.Row(Row.Body));
				}

				static Microsoft.Maui.Graphics.Rect CreateContext(params (Row Name, GridLength Height)[] rows) => default;
				enum Row { Title, Body }
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TargetTypedNew_WritesTypeName()
	{
		// Arrange
		const string before = """
			class V
			{
				readonly Label label = [|new()|] { Text = "a" };
				static Border Card(View content) => [|new()|] { Padding = 8, Content = content };
				static Grid CreateGrid() => [|new()|]
				{
					Visual = VisualMarker.Default,

					Children =
					{
						new Label()
					}
				};

				View Local()
				{
					Label? chunk = [|new()|] { Text = "a", TextColor = Colors.Red };
					System.Collections.Generic.List<Label> labels = [[|new()|] { Text = "b" }];
					return chunk;
				}
			}
			""";
		const string after = """
			class V
			{
				readonly Label label = new Label().Text("a");
				static Border Card(View content) => new Border().Padding(8).Content(content);
				static Grid CreateGrid() => new Grid()
				{
					Visual = VisualMarker.Default
				}
				.Children(
					new Label());

				View Local()
				{
					Label? chunk = new Label().Text("a").TextColor(Colors.Red);
					System.Collections.Generic.List<Label> labels = [new Label().Text("b")];
					return chunk;
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ListsAndTemplates_UsesTheMethodNamedAfterEachProperty()
	{
		// Arrange
		const string before = """
			class V
			{
				readonly IndicatorView dots = new();
				View A() => [|new CollectionView|]
				{
					ItemsLayout = [|new LinearItemsLayout|](ItemsLayoutOrientation.Vertical) { ItemSpacing = 4 },
					IsGrouped = true,
					// One row
					ItemTemplate = new DataTemplate(() =>
					{
						var row = new Grid();
						return row;
					}),
					GroupHeaderTemplate = new DataTemplate(CreateHeader),
					HeaderTemplate = new DataTemplate(typeof(Label)),
					FooterTemplate = new(() => new Label()),
					EmptyView = "Nobody"
				};
				View B() => [|new ContentView|] { ControlTemplate = new ControlTemplate(() => new ContentPresenter()) };
				View C() => [|new CarouselView|] { IndicatorView = dots, ItemsLayout = new(ItemsLayoutOrientation.Horizontal), Loop = false };
				View D() => [|new ContentView|] { ControlTemplate = new ControlTemplate(createTemplate: () => new ContentPresenter()) };
				static object CreateHeader() => new Label();
			}
			""";
		const string after = """
			class V
			{
				readonly IndicatorView dots = new();
				View A() => new CollectionView()
					.ItemsLayout(new LinearItemsLayout(ItemsLayoutOrientation.Vertical).ItemSpacing(4))
					.IsGrouped(true)
					// One row
					.ItemTemplate(() =>
					{
						var row = new Grid();
						return row;
					})
					.GroupHeaderTemplate(new DataTemplate(CreateHeader))
					.HeaderTemplate(new DataTemplate(typeof(Label)))
					.FooterTemplate(() => new Label())
					.EmptyView("Nobody");
				View B() => new ContentView().ControlTemplate(() => new ContentPresenter());
				View C() => new CarouselView().IndicatorView(dots).ItemsLayout(new(ItemsLayoutOrientation.Horizontal)).Loop(false);
				View D() => new ContentView().ControlTemplate(new ControlTemplate(createTemplate: () => new ContentPresenter()));
				static object CreateHeader() => new Label();
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	// ItemTemplateSelector takes a function, so a selector object still goes to ItemTemplate
	[Test]
	public async Task Fix_SelectorAsItemTemplate_CallsItemTemplate()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(DataTemplateSelector selector) => [|new CollectionView|] { ItemTemplate = selector };
				View B() => [|new CollectionView|] { ItemTemplate = new FuncDataTemplateSelector<string>(text => new DataTemplate()) };
			}
			""";
		const string after = """
			class V
			{
				View A(DataTemplateSelector selector) => new CollectionView().ItemTemplate(selector);
				View B() => new CollectionView().ItemTemplate(new FuncDataTemplateSelector<string>(text => new DataTemplate()));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TemplateWithSetAndBind_PassesTheWholeTemplate()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new CollectionView|]
				{
					ItemTemplate = new DataTemplate(() => new Label()).Set(VisualElement.HeightRequestProperty, 40d).Bind(Label.TextProperty, new Binding(".")),
					HeaderTemplate = new DataTemplate(typeof(Label)).Set(Label.TextProperty, "Header")
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new CollectionView()
					.ItemTemplate(new DataTemplate(() => new Label()).Set(VisualElement.HeightRequestProperty, 40d).Bind(Label.TextProperty, new Binding(".")))
					.HeaderTemplate(new DataTemplate(typeof(Label)).Set(Label.TextProperty, "Header"));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ObjectInAnyPosition_ConvertsIt()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Stepper|](1, 100, 5, 1) { Margin = 3 };
				View B(bool isAdmin, View x) => isAdmin ? [|new ScrollView|] { Content = x } : [|new Label|] { Text = "user" };
				View T() => [|new CollectionView|]
				{
					ItemTemplate = new DataTemplate(() => [|new Label|]
					{
						Text = "x",
						FontSize = 5
					})
				};
				View D() => new Entry().Behaviors(new Digits()).Assign(out Entry _);
				void E(ContentPage page) { page.Content = [|new Label|] { Text = "a" }; Take([|new Label|] { Text = "b" }); }
				void Take(View view) { }
				class Digits : Behavior<Entry>;
			}
			""";
		const string after = """
			class V
			{
				View A() => new Stepper(1, 100, 5, 1).Margin(3);
				View B(bool isAdmin, View x) => isAdmin ? new ScrollView().Content(x) : new Label().Text("user");
				View T() => new CollectionView()
					.ItemTemplate(() => new Label()
						.Text("x")
						.FontSize(5));
				View D() => new Entry().Behaviors(new Digits()).Assign(out Entry _);
				void E(ContentPage page) { page.Content = new Label().Text("a"); Take(new Label().Text("b")); }
				void Take(View view) { }
				class Digits : Behavior<Entry>;
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TabbedPageChildren_CallsChildren()
	{
		// Arrange
		const string before = """
			class V
			{
				TabbedPage Create(Page inbox, Page settings) => [|new TabbedPage|] { Children = { inbox, settings } };
			}
			""";
		const string after = """
			class V
			{
				TabbedPage Create(Page inbox, Page settings) => new TabbedPage().Children(inbox, settings);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_PageInitializers_CallsPageMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				Page Create(Page tabs)
				{
					var inboxPage = [|new ContentPage|] { Title = "Inbox" };
					var inbox = [|new NavigationPage|](inboxPage)
					{
						Title = "Inbox",
						IconImageSource = "inbox.png",
						BarBackgroundColor = Colors.Purple,
						BarTextColor = Colors.White
					};
					var colors = [|new TabbedPage|]
					{
						BarBackgroundColor = Colors.White,
						BarTextColor = Colors.Black,
						SelectedTabColor = Colors.Orange,
						UnselectedTabColor = Colors.Gray
					};
					return [|new FlyoutPage|]
					{
						FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover,
						IsGestureEnabled = false,
						Flyout = [|new ContentPage|] { Title = "Menu" },
						Detail = tabs
					};
				}
			}
			""";
		const string after = """
			class V
			{
				Page Create(Page tabs)
				{
					var inboxPage = new ContentPage().Title("Inbox");
					var inbox = new NavigationPage(inboxPage)
						.Title("Inbox")
						.IconImageSource("inbox.png")
						.BarBackgroundColor(Colors.Purple)
						.BarTextColor(Colors.White);
					var colors = new TabbedPage()
						.BarBackgroundColor(Colors.White)
						.BarTextColor(Colors.Black)
						.SelectedTabColor(Colors.Orange)
						.UnselectedTabColor(Colors.Gray);
					return new FlyoutPage()
						.FlyoutLayoutBehavior(FlyoutLayoutBehavior.Popover)
						.IsGestureEnabled(false)
						.Flyout(new ContentPage().Title("Menu"))
						.Detail(tabs);
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_LayoutWithElements_CallsChildren()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(View body) => [|new VerticalStackLayout|] { [|new Label|] { Text = "a" }, body };
				View B(View body) => [|new Grid|]
				{
					[|new Label|] { Text = "a" },
					body
				}.Row(1);
			}
			""";
		const string after = """
			class V
			{
				View A(View body) => new VerticalStackLayout().Children(new Label().Text("a"), body);
				View B(View body) => new Grid().Children(
					new Label().Text("a"),
					body).Row(1);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NullStylesAndLists_PassesThemToMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Border|] { Content = null, Background = Colors.Red };
				View B(Style style) => [|new Label|] { Style = style };
				View C(Style<Label> style) => [|new Label|] { Style = style };
				View D() => [|new Entry|] { Behaviors = { new Digits(), new Digits() }, Text = null };
				View E() => [|new Grid|] { SafeAreaEdges = SafeAreaEdges.None };
				Page F(View v) => [|new ContentPage|] { Padding = 10, Content = v };
				class Digits : Behavior<Entry>;
			}
			""";
		const string after = """
			class V
			{
				View A() => new Border().Content(null).Background(Colors.Red);
				View B(Style style) => new Label().Style(style);
				View C(Style<Label> style) => new Label().Style(style);
				View D() => new Entry().Behaviors(new Digits(), new Digits()).Text(null);
				View E() => new Grid().SafeAreaEdges(SafeAreaEdges.None);
				Page F(View v) => new ContentPage().Padding(10).Content(v);
				class Digits : Behavior<Entry>;
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NestedInitializers_ConvertsEveryLevel()
	{
		// Arrange
		const string before = """
			class V : ContentPage
			{
				public V()
				{
					Content = [|new ScrollView|]
					{
						Orientation = ScrollOrientation.Vertical,
						Content = [|new Border|]
						{
							Padding = 5,
							Content = [|new VerticalStackLayout|]
							{
								Spacing = 12,
								Children =
								{
									[|new Label|]
									{
										Text = "a",
									},
									[|new Card|]
									{
										Elevation = 1,
										Content = [|new Grid|]
										{
											Visual = VisualMarker.Default,
											Children =
											{
												[|new Label|] { Text = "b" }
													.Row(1),
											},
										}.Row(1),
									},
								}
							}
						}
					};
				}
			}
			class Card : Border { public double Elevation { get; set; } }
			""";
		const string after = """
			class V : ContentPage
			{
				public V()
				{
					Content = new ScrollView()
						.Orientation(ScrollOrientation.Vertical)
						.Content(new Border()
							.Padding(5)
							.Content(new VerticalStackLayout()
								.Spacing(12)
								.Children(
									new Label()
										.Text("a"),
									new Card
									{
										Elevation = 1
									}
									.Content(new Grid
									{
										Visual = VisualMarker.Default
									}
									.Children(
										new Label().Text("b")
											.Row(1))
									.Row(1)))));
				}
			}
			class Card : Border { public double Elevation { get; set; } }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentsInInitializer_KeepsEveryComment()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Entry|] // the entry
				{
					// shown when empty
					Placeholder = "x", // short
					/* why */ Text = "a",

					// blank line above
					HeightRequest = /* px */ 4 // last
				}
				.Row(0);

				View B() => [|new Entry|]
				{
					Placeholder = "x",
					Text = "a", // last
					// Margin = 3
				};

				View C() => [|new Entry|] { Placeholder = "x" /* end */ };

				View E() => [|new Entry|] { Placeholder = "x" /* hint */, HeightRequest = 4 };

				View F() => [|new Entry|]
				{
					/// the hint
					Placeholder = "x",
					HeightRequest = 4
				};

				View D() => [|new Grid|]
				{
					Visual = VisualMarker.Default, // stays
					// moves
					Padding = 4, // also moves
					Children =
					{
						// first
						new Label(), // after first
						new Label() // after last
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Entry() // the entry
					// shown when empty
					.Placeholder("x") // short
					/* why */ .Text("a")

					// blank line above
					.Height(/* px */ 4) // last
					.Row(0);

				View B() => new Entry()
					.Placeholder("x")
					// last
					// Margin = 3
					.Text("a");

				View C() => new Entry() /* end */ .Placeholder("x");

				View E() => new Entry().Placeholder("x") /* hint */ .Height(4);

				View F() => new Entry()
					/// the hint
					.Placeholder("x")
					.Height(4);

				View D() => new Grid
				{
					Visual = VisualMarker.Default // stays
				}
				// moves
				.Padding(4) // also moves
				.Children(
					// first
					new Label(), // after first
					new Label() // after last
				);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_MultiLineStrings_KeepsTheirText()
	{
		// Arrange
		const string before = """"
			class V
			{
				View A() => [|new Grid|]
				{
					Visual = VisualMarker.Default,
					Children =
					{
						[|new Label|]
						{
							Text = """
								one
									two
								""",
							FontSize = 1
						},
						[|new Label|]
						{
							Text = @"one
				two"
						}
					}
				};
			}
			"""";
		const string after = """"
			class V
			{
				View A() => new Grid
				{
					Visual = VisualMarker.Default
				}
				.Children(
					new Label()
						.Text("""
								one
									two
								""")
						.FontSize(1),
					new Label()
						.Text(@"one
				two"));
			}
			"""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OutVariablesAndAwait_KeepsOrderOfValues()
	{
		// Arrange
		const string before = """
			class V
			{
				async Task<View> A() => [|new Grid|] { Padding = await P(), Children = { await L(), [|new Label|] { Text = await T() } } };
				View C() => [|new Grid|] { Children = { new Entry().Assign(out Entry entry), new Button().Text(entry.Text).Invoke(b => b.Clicked += (_, _) => entry.IsEnabled = !entry.IsEnabled) } };
				View B() => [|new Grid|] { Children = { [|new Label|] { Text = "a" }.Assign(out Label first), new Entry().Bind(Entry.TextProperty, source: first, getter: static (Label l) => l.Text) } };
				View D() => [|new Grid|] { Children = { [|new Label|] { Text = "a" }.Assign(out var first), new Entry().Bind(Entry.TextProperty, source: first, getter: static (Label l) => l.Text) } };
				Task<double> P() => Task.FromResult(1d);
				Task<Label> L() => Task.FromResult(new Label());
				Task<string> T() => Task.FromResult("");
			}
			""";
		const string after = """
			class V
			{
				async Task<View> A() => new Grid().Padding(await P()).Children(await L(), new Label().Text(await T()));
				View C() => new Grid().Children(new Entry().Assign(out Entry entry), new Button().Text(entry.Text).Invoke(b => b.Clicked += (_, _) => entry.IsEnabled = !entry.IsEnabled));
				View B() => new Grid().Children(new Label().Text("a").Assign(out Label first), new Entry().Bind(Entry.TextProperty, source: first, getter: static (Label l) => l.Text));
				View D() => new Grid().Children(new Label().Text("a").Assign(out var first), new Entry().Bind(Entry.TextProperty, source: first, getter: static (Label l) => l.Text));
				Task<double> P() => Task.FromResult(1d);
				Task<Label> L() => Task.FromResult(new Label());
				Task<string> T() => Task.FromResult("");
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_RequiredInitAndHiddenProperties_KeepsThemInInitializer()
	{
		// Arrange
		const string before = """
			class Card : Border
			{
				public required string Title { get; set; }
				public string Footer { get; init; } = "";
				public new Brush? Stroke { get; set; }
			}
			class V
			{
				View A(View v) => [|new Card|] { Title = "t", Footer = "f", Stroke = null, Padding = 4, Content = v };
				Card B(View v) => [|new Card|] { Title = "t", Content = v };
			}
			""";
		const string after = """
			class Card : Border
			{
				public required string Title { get; set; }
				public string Footer { get; init; } = "";
				public new Brush? Stroke { get; set; }
			}
			class V
			{
				View A(View v) => new Card { Title = "t", Footer = "f", Stroke = null }.Padding(4).Content(v);
				Card B(View v) => new Card { Title = "t" }.Content(v);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ArgumentOfAnotherPlatformFollows_ConvertsArgumentBeforeIt()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => new Grid().Children(
					[|new Label|] { Text = "a" }
			#if WINDOWS
					, new Label { Text = "b" }
			#endif
					);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, before.Replace("[|new Label|] { Text = \"a\" }", "new Label().Text(\"a\")", StringComparison.Ordinal));
	}

	[Test]
	public async Task Fix_DirectiveInInitializer_ConvertsOnlyObjectsInsideAndBesideIt()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => new VerticalStackLayout
				{
					Spacing = 1,
					Children =
					{
						new Label
						{
			#if WINDOWS
							Margin = 3,
			#endif
							Text = "a"
						},
			#if WINDOWS
						new Label { Text = "windows" },
			#else
						[|new Label|] { Text = "other" },
			#endif
						[|new Border|] { Content = [|new Label|] { Text = "b" } }
					}
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new VerticalStackLayout
				{
					Spacing = 1,
					Children =
					{
						new Label
						{
			#if WINDOWS
							Margin = 3,
			#endif
							Text = "a"
						},
			#if WINDOWS
						new Label { Text = "windows" },
			#else
						new Label().Text("other"),
			#endif
						new Border().Content(new Label().Text("b"))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TargetTypedNewNameIsAmbiguous_WritesQualifiedTypeName()
	{
		// Arrange
		const string before = """
			class V
			{
				Microsoft.Maui.Controls.Label A() => [|new()|] { Text = "a" };
				class Label;
			}
			""";
		const string after = """
			class V
			{
				Microsoft.Maui.Controls.Label A() => new Microsoft.Maui.Controls.Label().Text("a");
				class Label;
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OtherBraceStyles_WritesSameChainLayout()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|] {
					Text = "a",
					FontSize = 5
				}.Row(1);

				View B() => new VerticalStackLayout().Children(
					[|new Entry|]
						{
							Placeholder = "x"
						}
						.Row(1),
					[|new Label|] { Text = "a",
						FontSize = 5 });

				View C() => [|new RefreshView|]
				{
					Content = [|new Label|]
					{
						Text = "a",

					}.Row(1)
					 .Column(2)

				}.Row(3)
				 .Column(4);
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label()
					.Text("a")
					.FontSize(5)
					.Row(1);

				View B() => new VerticalStackLayout().Children(
					new Entry()
						.Placeholder("x")
						.Row(1),
					new Label().Text("a")
						.FontSize(5));

				View C() => new RefreshView()
					.Content(new Label()
						.Text("a")
						.Row(1)
						.Column(2))
					.Row(3)
					.Column(4);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_GenericControlAndParentheses_KeepsMeaning()
	{
		// Arrange
		const string before = """
			class Box<T> : ContentView;
			class V
			{
				Box<string?> A() => [|new()|] { Content = new Label() };
				View B() => ([|new Label|] { Text = "a" }).Row(1);
				string C() => [|new Label|] { Text = "a" }.Text;
				void D() { [|new Label|] { Text = "a" }.Row(1); }
			}
			""";
		const string after = """
			class Box<T> : ContentView;
			class V
			{
				Box<string?> A() => new Box<string?>().Content(new Label());
				View B() => (new Label().Text("a")).Row(1);
				string C() => new Label().Text("a").Text;
				void D() { new Label().Text("a").Row(1); }
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ValueOnItsOwnLine_KeepsItOnItsOwnLine()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|]
				{
					Text =
						"a long text",
					FontSize = 5
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label()
					.Text(
						"a long text")
					.FontSize(5);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ObjectInsideExpression_ConvertsIt()
	{
		// Arrange
		const string before = """
			class V(View body) : ContentView
			{
				View A(int kind) => kind switch { 0 => [|new Label|] { Text = "a" }, _ => (View)[|new Entry|] { Text = "b" } };
				View? B() => [|new Label|] { Text = "a" } as View;
				View C() => [|new Label|] { Text = "a" }!;
				View[] D() => [[|new Label|] { Text = "a" }, body];
				View E() => [|new Border|] { Content = [|new Label|]
				{
					Text = "a"
				} };
			}
			class Derived() : V([|new Label|] { Text = "a" });
			""";
		const string after = """
			class V(View body) : ContentView
			{
				View A(int kind) => kind switch { 0 => new Label().Text("a"), _ => (View)new Entry().Text("b") };
				View? B() => new Label().Text("a") as View;
				View C() => new Label().Text("a")!;
				View[] D() => [new Label().Text("a"), body];
				View E() => new Border().Content(new Label()
					.Text("a"));
			}
			class Derived() : V(new Label().Text("a"));
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_SeveralMembersOnOneLineAndFirstStay_PutsBraceAndCallsOnOwnLines()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Grid|]
				{
					Visual = VisualMarker.Default, Frame = default, Padding = 4, Margin = 3,
					Opacity = 1,
					Children = { new Label() }
				}
				.Row(1);

				View B() => [|new Grid|]
				{
					Visual = VisualMarker.Default, /* inside */ Padding = 4, // both
					Children = { new Label() }
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Grid
				{
					Visual = VisualMarker.Default, Frame = default
				}
				.Padding(4).Margin(3)
				.Opacity(1)
				.Children(new Label())
				.Row(1);

				View B() => new Grid
				{
					Visual = VisualMarker.Default
				}
				/* inside */ .Padding(4) // both
				.Children(new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ClosingBraceOnLineOfLastMember_LinesItUpWithOpeningBrace()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Grid|] { Visual = VisualMarker.Default,
					Children = { new Label() } };

				View B() => [|new Grid|]
				{
					Visual = VisualMarker.Default,
					Children = { new Label() } };

				View C(View v) => [|new Card|] { Elevation = 1,
					Padding = 4,
					Content = v };
			}
			class Card : Border { public double Elevation { get; set; } }
			""";
		const string after = """
			class V
			{
				View A() => new Grid { Visual = VisualMarker.Default
				}
				.Children(new Label());

				View B() => new Grid
				{
					Visual = VisualMarker.Default
				}
				.Children(new Label());

				View C(View v) => new Card { Elevation = 1
				}
				.Padding(4)
				.Content(v);
			}
			class Card : Border { public double Elevation { get; set; } }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_PropertyNamedWithKeyword_KeepsTheAtSign()
	{
		// Arrange
		const string before = """
			class Card : ContentView { public string? @class { get; set; } }
			class V { View A() => [|new Card|] { @class = "a" }; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard @class<TCard>(this TCard card, string? value) where TCard : Card { card.@class = value; return card; }
				}
			}
			""";
		var after = before.Replace("[|new Card|] { @class = \"a\" }", "new Card().@class(\"a\")", StringComparison.Ordinal);

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentAfterLastKeptMember_KeepsItBeforeFirstCall()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(View v) => [|new Card|] { Elevation = 8, /*Margin = 1,*/ Padding = 4, Content = v };
				View B(View v) => [|new Card|] { Elevation = 8 /* thick */, Content = v /* body */ };
			}
			class Card : Border { public double Elevation { get; set; } }
			""";
		const string after = """
			class V
			{
				View A(View v) => new Card { Elevation = 8 } /*Margin = 1,*/ .Padding(4).Content(v);
				View B(View v) => new Card { Elevation = 8 /* thick */ } /* body */ .Content(v);
			}
			class Card : Border { public double Elevation { get; set; } }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_IndentedBraces_PutsCallsWhereBracesWere()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new RefreshView|]
					{
						Content = [|new VerticalStackLayout|]
							{
								Spacing = 4,
								Children =
									{
										new Label(),
										new Button()
									}
							}
					}
					.Row(1);

				View B(View body) => [|new Grid|]
					{
						// first
						body,
						[|new Border|]
							{
								Content = new Label()
							}
					};
			}
			""";
		const string after = """
			class V
			{
				View A() => new RefreshView()
					.Content(new VerticalStackLayout()
						.Spacing(4)
						.Children(
							new Label(),
							new Button()))
					.Row(1);

				View B(View body) => new Grid().Children(
					// first
					body,
					new Border()
						.Content(new Label()));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ChildBranchesHaveTwoTypes_CallsChildren()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(bool isAdmin) => [|new Grid|] { Padding = 4, Children = { isAdmin ? [|new Label|] { Text = "a" } : [|new Entry|] { Text = "b" } } };
				View B(int kind) => [|new Grid|] { Children = { kind switch { 0 => [|new Label|] { Text = "a" }, _ => new Entry() }, new Button() } };
				View C(bool isAdmin) => [|new Entry|] { Behaviors = { isAdmin ? new One() : new Two() } };
				class One : Behavior<Entry>;
				class Two : Behavior<Entry>;
			}
			""";
		const string after = """
			class V
			{
				View A(bool isAdmin) => new Grid().Padding(4).Children(isAdmin ? new Label().Text("a") : new Entry().Text("b"));
				View B(int kind) => new Grid().Children(kind switch { 0 => new Label().Text("a"), _ => new Entry() }, new Button());
				View C(bool isAdmin) => new Entry().Behaviors(isAdmin ? new One() : new Two());
				class One : Behavior<Entry>;
				class Two : Behavior<Entry>;
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	// Start() isn't the property's method here, so the call names the property
	[TestCase("public void Start() { }")]
	[TestCase("public event EventHandler? Start;")]
	[TestCase("public Action? Start { get; set; }")]
	[TestCase("public Func<int>? Start;")]
	public async Task Fix_MemberNamedLikeTheValueMethod_CallsThePropertyMethod(string member)
	{
		// Arrange
		var before = $$"""
			class Recorder : GraphicsView { {{member}} }
			class V { object A() => [|new Recorder|] { HorizontalOptions = LayoutOptions.Start }; }
			""";
		var after = $$"""
			class Recorder : GraphicsView { {{member}} }
			class V { object A() => new Recorder().HorizontalOptions(LayoutOptions.Start); }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	// Start() would set LayoutOptions.Start, and the app's Start is LayoutOptions.End
	[Test]
	public async Task Fix_AppConstantNamedLikeMauis_PassesTheConstant()
	{
		// Arrange
		const string before = """
			static class Theme { public static readonly LayoutOptions Start = LayoutOptions.End; }
			class V { object A() => [|new Label|] { HorizontalOptions = Theme.Start }; }
			""";
		const string after = """
			static class Theme { public static readonly LayoutOptions Start = LayoutOptions.End; }
			class V { object A() => new Label().HorizontalOptions(Theme.Start); }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_MethodsForEveryElement_Compiles()
	{
		// Arrange
		const string before = """
			class Digits : Behavior<Border>;

			class V
			{
				View A() => [|new Border|] { Shadow = [|new Shadow|] { Radius = 8 }, MaximumWidthRequest = 480, HorizontalOptions = LayoutOptions.Center };
				View B() => [|new Border|] { Shadow = {|CS8625:null|}, Behaviors = { new Digits() } };
			}
			""";
		const string after = """
			class Digits : Behavior<Border>;

			class V
			{
				View A() => new Border().Shadow(new Shadow().Radius(8)).MaxWidth(480).CenterHorizontal();
				View B() => new Border().Shadow(null).Behaviors(new Digits());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ChildReadsNothingFromParent_CallsChildren()
	{
		// Arrange
		const string before = """
			class V : ContentPage
			{
				class ViewModel { public bool IsEnabled { get; set; } }
				View A(ViewModel vm) => [|new Grid|] { Children = { new Label().Assign(out Label first), [|new Button|] { IsEnabled = vm.IsEnabled }.Invoke(b => b.IsEnabled = first.IsVisible), new Label().Invoke(l => l.Text = l.IsEnabled.ToString()) } };
				View B() => [|new Grid|] { Children = { new Label().Assign(out Label first), [|new Button|] { BindingContext = this.BindingContext }, new Button().Invoke(b => b.Clicked += (_, _) => first.IsEnabled = !first.IsEnabled) } };
			}
			""";
		const string after = """
			class V : ContentPage
			{
				class ViewModel { public bool IsEnabled { get; set; } }
				View A(ViewModel vm) => new Grid().Children(new Label().Assign(out Label first), new Button().IsEnabled(vm.IsEnabled).Invoke(b => b.IsEnabled = first.IsVisible), new Label().Invoke(l => l.Text = l.IsEnabled.ToString()));
				View B() => new Grid().Children(new Label().Assign(out Label first), new Button().BindingContext(this.BindingContext), new Button().Invoke(b => b.Clicked += (_, _) => first.IsEnabled = !first.IsEnabled));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_AppControlHasGeneratedMethods_CallsThem()
	{
		// Arrange
		const string before = """
			class V { object A() => [|new Card|] { Heading = "a", Content = new Label() }; }
			class Card : ContentView { public string? Heading { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Heading<TCard>(this TCard card, string? heading) where TCard : Card { card.Heading = heading; return card; }
				}
			}
			""";
		const string after = """
			class V { object A() => new Card().Heading("a").Content(new Label()); }
			class Card : ContentView { public string? Heading { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Heading<TCard>(this TCard card, string? heading) where TCard : Card { card.Heading = heading; return card; }
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TemplateOfAppControl_PassesItsLambda()
	{
		// Arrange
		const string before = """
			class V { object A() => [|new CardList|] { CardTemplate = new DataTemplate(() => new Label()) }; }
			class CardList : ContentView { public DataTemplate? CardTemplate { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class CardList_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCardList CardTemplate<TCardList>(this TCardList cardList, DataTemplate? cardTemplate) where TCardList : CardList { cardList.CardTemplate = cardTemplate; return cardList; }
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					[System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
					public static TCardList CardTemplate<TCardList>(this TCardList cardList, System.Func<object> loadTemplate) where TCardList : CardList { cardList.CardTemplate = new DataTemplate(loadTemplate); return cardList; }
				}
			}
			""";
		var after = before.Replace("[|new CardList|] { CardTemplate = new DataTemplate(() => new Label()) }", "new CardList().CardTemplate(() => new Label())", StringComparison.Ordinal);

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ImageSourceWhenMarkupHasStreamMethods_CallsSource()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Image|] { Source = "a.png" };
				View B() => [|new ImageButton|] { Source = "b.png" };
				object C() => [|new Card|] { Source = "c" };
			}
			class Card : ContentView { public string? Source { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Source<TCard>(this TCard card, string? source) where TCard : Card { card.Source = source; return card; }
				}
			}
			""";
		const string after = """
			class V
			{
				View A() => new Image().Source("a.png");
				View B() => new ImageButton().Source("b.png");
				object C() => new Card().Source("c");
			}
			class Card : ContentView { public string? Source { get; set; } }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Source<TCard>(this TCard card, string? source) where TCard : Card { card.Source = source; return card; }
				}
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_ImageSources_CallsTheirMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(string url) => [|new Image|]
				{
					Aspect = Aspect.AspectFill,
					Source = [|new UriImageSource|] { Uri = new Uri(url), CachingEnabled = false }
				};
				View B() => [|new ImageButton|]
				{
					Source = [|new FontImageSource|] { Glyph = "i", FontFamily = "Icons", Size = 24, Color = Colors.Red }
				};
			}
			""";
		const string after = """
			class V
			{
				View A(string url) => new Image()
					.Aspect(Aspect.AspectFill)
					.Source(new UriImageSource().Uri(new Uri(url)).CachingEnabled(false));
				View B() => new ImageButton()
					.Source(new FontImageSource().Glyph("i").FontFamily("Icons").Size(24).Color(Colors.Red));
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TextPropertiesOfALabelAndASpan_CallsTheirMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|] { Text = "a", MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation, TextDecorations = TextDecorations.Underline, TextTransform = TextTransform.Uppercase };
				Span B(Style style) => [|new Span|] { Text = "a", TextColor = Colors.Red, TextDecorations = TextDecorations.Underline, Style = style };
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label().Text("a").MaxLines(2).LineBreakMode(LineBreakMode.TailTruncation).TextDecorations(TextDecorations.Underline).Uppercase();
				Span B(Style style) => new Span().Text("a").TextColor(Colors.Red).TextDecorations(TextDecorations.Underline).Style(style);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TextTransformConstants_CallsUppercaseAndLowercase()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Button|] { Text = "a", TextTransform = TextTransform.Uppercase };
				View B() => [|new Entry|] { Text = "a", TextTransform = TextTransform.Lowercase };
				View C(TextTransform transform) => [|new Label|] { Text = "a", TextTransform = transform };
			}
			""";
		const string after = """
			class V
			{
				View A() => new Button().Text("a").Uppercase();
				View B() => new Entry().Text("a").Lowercase();
				View C(TextTransform transform) => new Label().Text("a").TextTransform(transform);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_TextAlignmentValues_CallsTextAlignmentMethods()
	{
		// Arrange
		const string before = """
			class Caption : Label;
			class V
			{
				View A() => [|new Label|] { HorizontalTextAlignment = TextAlignment.Start, VerticalTextAlignment = TextAlignment.Start };
				View B() => [|new Label|] { Text = "Welcome", FontSize = 24, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
				View C() => [|new Caption|] { HorizontalTextAlignment = TextAlignment.End, VerticalTextAlignment = TextAlignment.End };
				View D() => [|new Caption|] { HorizontalTextAlignment = TextAlignment.Justify };
				View E(TextAlignment alignment) => [|new Label|] { HorizontalTextAlignment = alignment };
				View F() => [|new Label|] { VerticalTextAlignment = TextAlignment.Justify };
			}
			""";
		const string after = """
			class Caption : Label;
			class V
			{
				View A() => new Label().TextStart().TextTop();
				View B() => new Label().Text("Welcome").FontSize(24).TextCenterHorizontal().TextCenterVertical();
				View C() => new Caption().TextEnd().TextBottom();
				View D() => new Caption().TextJustify();
				View E(TextAlignment alignment) => new Label().HorizontalTextAlignment(alignment);
				View F() => new Label().VerticalTextAlignment(TextAlignment.Justify);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_NamespaceInsideMarkupNamespace_CallsChildren()
	{
		// Arrange
		const string before =
			"""
			namespace CommunityToolkit.Maui.Markup.Sample
			{
				class V { View A() => [|new Grid|] { HorizontalOptions = LayoutOptions.Center, Children = { new Label() } }; }
			}
			""";
		const string after =
			"""
			namespace CommunityToolkit.Maui.Markup.Sample
			{
				class V { View A() => new Grid().CenterHorizontal().Children(new Label()); }
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}


	[Test]
	public async Task Fix_CommentBeforeValueWithOwnMethod_KeepsItInsideParentheses()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|]
				{
					HorizontalOptions = // in the middle
						LayoutOptions.Center,
					FontSize = 12
				};

				View B() => [|new Label|]
				{
					Text = "a",
					HorizontalOptions =
						// in the middle
						LayoutOptions.Center
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label()
					.CenterHorizontal(// in the middle
						)
					.FontSize(12);

				View B() => new Label()
					.Text("a")
					.CenterHorizontal(
						// in the middle
						);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentBehindBraceOfElements_WritesItOnce()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Grid|] { // two views
					new Label(),
					new Label()
				};

				View B() => [|new Grid|]
				{ // two views
					new Label(),
					new Label()
				};

				View C() => [|new Grid|] { /* two */ new Label(), new Label() };
			}
			""";
		const string after = """
			class V
			{
				View A() => new Grid().Children(  // two views
					new Label(),
					new Label());

				View B() => new Grid().Children(
				 // two views
					new Label(),
					new Label());

				View C() => new Grid().Children(/* two */ new Label(), new Label());
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentedOutLastMember_LeavesNoBlankLine()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|]
				{
					Text = "a",
					FontSize = 12,
					// TextColor = Colors.Red
				};

				View B() => [|new Label|]
				{
					Text = "a",
					FontSize = 12, // big

					// TextColor = Colors.Red
				};
			}
			""";
		const string after = """
			class V
			{
				View A() => new Label()
					.Text("a")
					// TextColor = Colors.Red
					.FontSize(12);

				View B() => new Label()
					.Text("a")
					// big

					// TextColor = Colors.Red
					.FontSize(12);
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}


	[Test]
	public async Task Fix_RequiredPropertyWithGeneratedMethod_KeepsItInInitializer()
	{
		// Arrange
		const string before = """
			class Card : ContentView { public required string Title { get; set; } }
			class V { View A(View v) => [|new Card|] { Title = "t", Content = v }; object B() => new Card { Title = "t" }; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Title<TCard>(this TCard card, string title) where TCard : Card { card.Title = title; return card; }
				}
			}
			""";
		var after = before.Replace("[|new Card|] { Title = \"t\", Content = v }", "new Card { Title = \"t\" }.Content(v)", StringComparison.Ordinal);

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_FloatPropertyWithDoubleMethod_WritesCall()
	{
		// Arrange
		const string before = """
			class Card : ContentView { public float Glow { get; set; } }
			class V { View A() => [|new Card|] { Glow = 1 }; View B(float glow) => [|new Card|] { Glow = glow }; View C() => [|new Card|] { Glow = 0.5f }; }
			namespace CommunityToolkit.Maui.Markup
			{
				static class Card_MarkupExtensions
				{
					[System.CodeDom.Compiler.GeneratedCode("CommunityToolkit.Maui.Markup.SourceGenerators", "1.0")]
					public static TCard Glow<TCard>(this TCard card, double glow) where TCard : Card { card.Glow = (float)glow; return card; }
				}
			}
			""";
		var after = before.Replace("[|new Card|] { Glow = 1 }", "new Card().Glow(1)", StringComparison.Ordinal).Replace("[|new Card|] { Glow = glow }", "new Card().Glow(glow)", StringComparison.Ordinal).Replace("[|new Card|] { Glow = 0.5f }", "new Card().Glow(0.5f)", StringComparison.Ordinal);

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_LaterChildWritesEarlierChild_MovesBothToChildren()
	{
		// Arrange
		const string before = """
			class V { View A(Label title) => [|new Grid|] { Children = { title, new Button().Invoke(_ => title.IsEnabled = false) } }; }
			""";
		const string after = """
			class V { View A(Label title) => new Grid().Children(title, new Button().Invoke(_ => title.IsEnabled = false)); }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_CommentAfterBraceOfElements_KeepsIt()
	{
		// Arrange
		const string before = """
			class V
			{
				View A(View a) => [|new Grid|]
				{
					a
				} // end
				.Row(1);

				View B(View a) => [|new Grid|] { a } /* end */;
			}
			""";
		const string after = """
			class V
			{
				View A(View a) => new Grid().Children(
					a) // end
				.Row(1);

				View B(View a) => new Grid().Children(a) /* end */;
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_EmptyParenthesesBeforeInitializer_WritesCalls()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new Label|]() { Text = "a" };
				View B() => [|new Label|]()
				{
					Text = "a",
					FontSize = 3
				};
				View C(View v) => [|new Grid|]() { v };
				View D(View v) => [|new Card|]()
				{
					Elevation = 1,
					Content = v
				};
			}
			class Card : Border { public double Elevation { get; set; } }
			""";
		const string after = """
			class V
			{
				View A() => new Label().Text("a");
				View B() => new Label()
					.Text("a")
					.FontSize(3);
				View C(View v) => new Grid().Children(v);
				View D(View v) => new Card()
				{
					Elevation = 1
				}
				.Content(v);
			}
			class Card : Border { public double Elevation { get; set; } }
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}


	[Test]
	public async Task Fix_PickerInitializers_CallsPickerMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				record City(string Name);

				readonly List<City> cities = [];

				View A() => [|new Picker|] { Title = "City", TitleColor = Colors.Gray, ItemsSource = cities, ItemDisplayBinding = Binding.Create(static (City city) => city.Name) };

				View B() => [|new Picker|] { Title = "Size", SelectedIndex = 1, Items = { "Small", "Medium" } };

				View C() => [|new Picker|] { SelectedItem = "Medium", Items = { "Small", "Medium" } };
			}
			""";
		const string after = """
			class V
			{
				record City(string Name);

				readonly List<City> cities = [];

				View A() => new Picker().Title("City").TitleColor(Colors.Gray).ItemsSource(cities).ItemDisplayBinding(Binding.Create(static (City city) => city.Name));

				View B() => new Picker().Title("Size").SelectedIndex(1).Items("Small", "Medium");

				View C() => new Picker().SelectedItem("Medium").Items("Small", "Medium");
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_DateAndTimePickerInitializers_CallsMatchingMethods()
	{
		// Arrange
		const string before = """
			class V
			{
				View A() => [|new DatePicker|] { MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddYears(1), Date = DateTime.Today.AddDays(7), Format = "dddd, d MMMM" };

				View B() => [|new DatePicker|] { Date = new(2026, 1, 2) };

				View C() => [|new DatePicker|] { Date = null };

				View D() => [|new TimePicker|] { Time = new(7, 30, 0), Format = "HH:mm" };
			}
			""";
		const string after = """
			class V
			{
				View A() => new DatePicker().MinimumDate(DateTime.Today).MaximumDate(DateTime.Today.AddYears(1)).Date(DateTime.Today.AddDays(7)).Format("dddd, d MMMM");

				View B() => new DatePicker().Date(new(2026, 1, 2));

				View C() => new DatePicker().Date(null);

				View D() => new TimePicker().Time(new(7, 30, 0)).Format("HH:mm");
			}
			""";

		// Act & Assert
		await VerifyFixAsync(before, after);
	}

	[Test]
	public async Task Fix_OneResult_ConvertsInnerObjectsToo()
	{
		// Arrange
		const string header = "#nullable enable\nusing CommunityToolkit.Maui.Markup;\nusing Microsoft.Maui.Controls;\n";
		var test = new CSharpCodeFixVerifier<ObjectInitializerAnalyzer, ObjectInitializerCodeFixProvider>.Test
		{
			TestCode = header + "class V { View A() => [|new Border|] { Content = [|new Label|] { Text = \"a\" } }; }",
			FixedCode = header + "class V { View A() => new Border().Content(new Label().Text(\"a\")); }",
			MarkupOptions = Microsoft.CodeAnalysis.Testing.MarkupOptions.UseFirstDescriptor,
			NumberOfIncrementalIterations = 1,
			NumberOfFixAllIterations = 1
		};

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}
}