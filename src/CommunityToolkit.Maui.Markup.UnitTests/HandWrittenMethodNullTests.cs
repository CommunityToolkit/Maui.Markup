using System.CodeDom.Compiler;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// MCTM018 makes null an error for a parameter that isn't nullable, so a forgotten `?` on a hand-written method stops working code from building.
// Bind and On<Event> methods are left out: their other arguments can't be made up by reflection.
class HandWrittenMethodNullTests : BaseMarkupTestFixture
{
	// These methods take no null, although a call with it doesn't throw, so each needs a reason
	static readonly Dictionary<string, string> methodsThatIgnoreNull = new(StringComparer.Ordinal)
	{
		["MenuFlyoutItemExtensions.KeyboardAccelerator"] = ".NET MAUI leaves out a shortcut without a key",
		["ShellContentExtensions.ShellContentQueryParameter"] = ".NET MAUI ignores a parameter without a name"
	};

	static IEnumerable<TestCaseData> NonNullParameters => GetNonNullParameters().Select(static parameter => new TestCaseData(parameter).SetArgDisplayNames(
		$"{GetMethodName(parameter)}({string.Join(", ", ((MethodInfo)parameter.Member).GetParameters().Skip(1).Select(static other => other.ParameterType.Name))})", parameter.Name!));

	// A test case source that finds nothing passes without running a test
	[Test]
	public void NonNullParameters_AreFound()
	{
		// Act
		var methodNames = GetNonNullParameters().Select(GetMethodName).ToList();

		// Assert
		Assert.That(methodNames, Is.SupersetOf(methodsThatIgnoreNull.Keys).And.Count.GreaterThan(methodsThatIgnoreNull.Count));
	}

	[TestCaseSource(nameof(NonNullParameters))]
	public void HandWrittenMethod_NullForANonNullParameter_ThrowsOrHasAReason(ParameterInfo parameter)
	{
		// Arrange
		var method = (MethodInfo)parameter.Member;
		var ignoresNull = methodsThatIgnoreNull.ContainsKey(GetMethodName(parameter));

		var receiver = CreateReceiver(method);
		var callable = MakeCallableFor(method, receiver);
		object?[] arguments = [receiver, .. callable.GetParameters().Skip(1).Select(CreateArgument)];

		// Without this, a call that throws for another reason passes
		Assert.That(() => callable.Invoke(null, [.. arguments]), Throws.Nothing);

		arguments[0] = CreateReceiver(method);
		arguments[parameter.Position] = null;

		// Act & Assert
		Assert.That(() => callable.Invoke(null, arguments), ignoresNull ? Throws.Nothing : Throws.TypeOf<TargetInvocationException>());
	}

	static List<ParameterInfo> GetNonNullParameters()
	{
		var nullability = new NullabilityInfoContext();

		return
		[
			.. typeof(VisualElementExtensions).Assembly.GetExportedTypes()
				.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
				.Where(static method => method.IsDefined(typeof(ExtensionAttribute))
					&& !method.IsDefined(typeof(GeneratedCodeAttribute))
					&& !method.Name.StartsWith("Bind", StringComparison.Ordinal)
					&& !method.Name.StartsWith("On", StringComparison.Ordinal))
				.SelectMany(static method => method.GetParameters().Skip(1))
				.Where(parameter => !parameter.ParameterType.IsValueType
					&& !parameter.ParameterType.IsGenericParameter
					&& !parameter.ParameterType.IsByRef
					&& nullability.Create(parameter).WriteState is NullabilityState.NotNull)
		];
	}

	static string GetMethodName(ParameterInfo parameter) => $"{parameter.Member.DeclaringType!.Name}.{parameter.Member.Name}";

	// The first one that satisfies the constraints of the method
	static object CreateReceiver(MethodInfo method)
	{
		var receiverType = method.GetParameters()[0].ParameterType;
		Type[] constraints = receiverType.IsGenericParameter ? receiverType.GetGenericParameterConstraints() : [receiverType];

		object[] receivers =
		[
			// StaticResource throws for a key that doesn't exist
			new Label { Resources = new ResourceDictionary { { "text", "value" } } }, new Grid(), new Button(), new Image(), new ImageButton(), new Picker(), new IndicatorView(), new CarouselView(), new CollectionView(),
			new GraphicsView(), new HybridWebView(), new Border(), new Path(), new Polygon(), new Polyline(), new LinearGradientBrush(), new GradientStop(), new SolidColorBrush(),
			new Window(), new TabbedPage(), new FlyoutPage(), new MenuBarItem(), new MenuFlyoutItem(), new Shell(), new TabBar(), new Tab(), new ShellContent(), new DataTemplate(), new ResourceDictionary()
		];

		return receivers.FirstOrDefault(receiver => constraints.All(constraint => constraint.IsInstanceOfType(receiver)))
			?? throw new NotSupportedException($"Add a receiver for {method.DeclaringType!.Name}.{method.Name} to CreateReceiver");
	}

	static MethodInfo MakeCallableFor(MethodInfo method, object receiver) => method.IsGenericMethodDefinition
		? method.MakeGenericMethod([.. method.GetGenericArguments().Select(argument => argument == method.GetParameters()[0].ParameterType ? receiver.GetType() : argument.GetGenericParameterConstraints().Contains(typeof(Page)) ? typeof(ContentPage) : typeof(string))])
		: method;

	static object? CreateArgument(ParameterInfo parameter) => parameter switch
	{
		{ HasDefaultValue: true } => parameter.DefaultValue,
		{ ParameterType.IsByRef: true } => null,
		{ Name: "widths" or "heights" } => "*",
		{ Name: "pathMarkup" } => "M0,0 L1,1",
		{ ParameterType: var type } when type == typeof(string) || type == typeof(object) || type.IsGenericParameter => "text",
		{ ParameterType: var type } when type == typeof(double) => 0.5,
		{ ParameterType.IsEnum: true } => Enum.GetValues(parameter.ParameterType).GetValue(0),
		{ ParameterType: var type } when type == typeof(Color) => Colors.Red,
		{ ParameterType: var type } when type == typeof(Uri) => new Uri("https://example.com/"),
		{ ParameterType: var type } when type == typeof(DataTemplate) => new DataTemplate(),
		{ ParameterType: var type } when type == typeof(BindableProperty) => Label.TextProperty,
		{ ParameterType: var type } when type == typeof(CarouselView) => new CarouselView(),
		{ ParameterType: var type } when type == typeof(IndicatorView) => new IndicatorView(),
		{ ParameterType: var type } when type == typeof(LinearItemsLayout) || type == typeof(IItemsLayout) => new LinearItemsLayout(ItemsLayoutOrientation.Vertical),
		{ ParameterType: var type } when type == typeof(ColumnDefinitionCollection) => new ColumnDefinitionCollection(),
		{ ParameterType: var type } when type == typeof(RowDefinitionCollection) => new RowDefinitionCollection(),
		{ ParameterType: var type } when type == typeof(Button.ButtonContentLayout) => new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Top, 4),
		{ ParameterType: var type } when type == typeof(double[]) => new[] { 1.0 },
		{ ParameterType: var type } when type == typeof(Point[]) => new[] { new Point(1, 1) },
		{ ParameterType: var type } when type == typeof(ShellItem) => (ShellItem)new ContentPage(),
		{ ParameterType: var type } when type == typeof(ShellSection) => new Tab(),
		{ ParameterType: var type } when type == typeof(ShellContent) => new ShellContent(),
		// A FlyoutPage's flyout needs a title
		{ ParameterType: var type } when type == typeof(Page) => new ContentPage { Title = "Title" },
		{ ParameterType: var type } when type.IsSubclassOf(typeof(Delegate)) => CreateEmptyDelegate(type),
		_ => throw new NotSupportedException($"Add a value for {parameter.ParameterType} to CreateArgument")
	};

	static Delegate CreateEmptyDelegate(Type type)
	{
		var invoke = type.GetMethod(nameof(Action.Invoke))!;

		return Expression.Lambda(type, Expression.Default(invoke.ReturnType), invoke.GetParameters().Select(static parameter => Expression.Parameter(parameter.ParameterType))).Compile();
	}
}