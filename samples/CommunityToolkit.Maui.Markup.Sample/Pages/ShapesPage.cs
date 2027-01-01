using Microsoft.Maui.Controls.Shapes;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

[RebuildOnHotReload]
sealed partial class ShapesPage : BaseContentPage<ShapesViewModel>
{
	// Stands out on a light and on a dark page, and white text is readable on it
	static readonly Color accentColor = Color.FromArgb("C3560E");

	static readonly double[] visitorsPerDay = [12, 18, 15, 24, 21, 32, 38];

	double progress = 0.6;

	public ShapesPage(ShapesViewModel shapesViewModel) : base(shapesViewModel, "Shapes")
	{
		Content = new ScrollView()
			.Content(new VerticalStackLayout()
				.Spacing(16)
				.Padding(16)
				.Children(
					new Label().Text("Borders, gradients, clips, shapes and a drawing in C# Markup. Move the slider at the bottom to change the drawing."),

					CreateHeading("Card with a gradient, a shadow and a round picture"),

					new Border { Shadow = new Shadow().Brush(Colors.Black).Offset(0, 4).Radius(8).Opacity(0.3) }
						.RoundRectangle(16)
						.StrokeThickness(0)
						.Background(Gradients.Horizontal(accentColor, Color.FromArgb("7A3208")))
						.Padding(16)
						.Content(new Grid()
							.ColumnDefinitions(Auto, Star)
							.ColumnSpacing(16)
							.Children(
								new Image()
									.Row(0).Column(0)
									.Source("dotnet_bot_avatar.png")
									.SemanticDescription("The .NET bot")
									.Size(72)
									.ClipToEllipse(),

								new Label()
									.Row(0).Column(1)
									.Text(".NET Bot\nBuilds user interfaces in C#")
									.TextColor(Colors.White)
									.CenterVertical())),

					CreateHeading("Divider"),

					new BoxView()
						.Color(accentColor)
						.CornerRadius(1)
						.Height(2),

					CreateHeading("Dashed border"),

					new Border()
						.RoundRectangle(12, 0, 0, 12)
						.Stroke(accentColor)
						.StrokeThickness(2)
						.StrokeDashArray(4, 2)
						.Padding(12)
						.Content(new Label().Text("Save 20% with the code MARKUP").TextCenterHorizontal()),

					CreateHeading("Icon from path markup"),

					new Path()
						.Data("M12,2 L15,9 L22,9.3 L16.5,14 L18.5,21 L12,17 L5.5,21 L7.5,14 L2,9.3 L9,9 Z")
						.Fill(accentColor)
						.Aspect(Stretch.Uniform)
						.Size(56)
						.CenterHorizontal()
						.SemanticDescription("Star"),

					CreateHeading("Line chart"),

					new Polyline()
						.Points([.. visitorsPerDay.Select(static (visitors, day) => new Point(day * 40, 80 - (visitors * 2)))])
						.Stroke(accentColor)
						.StrokeThickness(3)
						.StrokeLineJoin(PenLineJoin.Round)
						.CenterHorizontal()
						.SemanticDescription("Visitors per day, up from 12 to 38 in one week"),

					CreateHeading("Drawing that follows a slider"),

					new GraphicsView()
						.Drawable(DrawProgress)
						.Height(16)
						.AutomationIsInAccessibleTree(false)
						.Assign(out GraphicsView progressView),

					new Slider { Value = progress, MinimumTrackColor = accentColor, ThumbColor = accentColor }
						.SemanticDescription("Progress")
						.OnValueChanged((_, e) =>
						{
							progress = e.NewValue;
							progressView.Invalidate();
						})));
	}

	static Label CreateHeading(string text) => new Label().Text(text).Bold().SemanticHeadingLevel(SemanticHeadingLevel.Level2);

	void DrawProgress(ICanvas canvas, RectF dirtyRect)
	{
		canvas.FillColor = Colors.Gray.WithAlpha(0.3f);
		canvas.FillRoundedRectangle(dirtyRect, 8);

		canvas.FillColor = accentColor;
		canvas.FillRoundedRectangle(dirtyRect.X, dirtyRect.Y, dirtyRect.Width * (float)progress, dirtyRect.Height, 8);
	}
}