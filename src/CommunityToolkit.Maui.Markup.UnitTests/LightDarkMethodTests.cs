using System.CodeDom.Compiler;
using System.Reflection;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The (light, dark) methods that Markup's build generates, found in the DLL so that a new one is tested too
class LightDarkMethodTests : BaseMarkupTestFixture
{
	static readonly Type[] mauiTypes = [.. typeof(Element).Assembly.GetExportedTypes().Where(static type => type.IsSubclassOf(typeof(BindableObject)) && !type.ContainsGenericParameters && !IsObsolete(type))];

	static readonly MethodInfo[] markupMethods =
	[
		.. typeof(VisualElementExtensions).Assembly.GetExportedTypes()
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static method => method.IsDefined(typeof(ExtensionAttribute)))
	];

	static IEnumerable<TestCaseData> LightDarkMethods => markupMethods.Where(IsLightDarkMethod)
		.Select(static method => new TestCaseData(method).SetArgDisplayNames($"{GetDeclaringType(method).Name}.{method.Name}"));

	[Test]
	public void EveryColorAndBrushSetter_HasOneLightDarkMethod()
	{
		// Arrange
		var expected = mauiTypes.Where(static type => type.IsSubclassOf(typeof(Element)))
			.SelectMany(static type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
			.Where(static property => IsColorOrBrush(property.PropertyType) && property.SetMethod?.IsPublic is true && !IsObsolete(property) && FindBindableProperty(property.DeclaringType!, property.Name) is not null)
			.Where(static property => markupMethods.Any(method => method.Name == property.Name && method.GetParameters() is [_, ParameterInfo value] && value.ParameterType == property.PropertyType && CanExtend(method, property.DeclaringType!)))
			.Select(static property => $"{property.DeclaringType!.Name}.{property.Name}")
			.Concat(markupMethods.Where(IsAttachedColorOrBrushSetter).Select(static method => $"{GetDeclaringType(method).Name}.{method.Name}"));

		// Act
		var actual = markupMethods.Where(static method => IsLightDarkMethod(method) && !IsObsolete(method)).Select(static method => $"{GetDeclaringType(method).Name}.{method.Name}").ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EquivalentTo(expected));
			Assert.That(actual, Is.SupersetOf(new[] { "Label.TextColor", "InputView.PlaceholderColor", "VisualElement.Background", "Page.NavigationPageIconColor", "Shell.FlyoutBackgroundColor", "BaseShellItem.BadgeColor" }));
		}
	}

	// They take any BindableObject, and only an Element hears of a new theme
	[Test]
	public void AttachedColorAndBrushMethodsOfShell_HaveNoLightDarkMethod()
	{
		// Arrange
		var colorAndBrushMethods = markupMethods.Where(static method => method.DeclaringType == typeof(ShellExtensions) && GetDeclaringType(method) == typeof(BindableObject)
			&& method.GetParameters() is [_, ParameterInfo value] && IsColorOrBrush(value.ParameterType)).Select(static method => method.Name).ToList();

		// Act
		var lightDarkMethods = markupMethods.Where(method => IsLightDarkMethod(method) && colorAndBrushMethods.Contains(method.Name));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(colorAndBrushMethods, Is.SupersetOf(new[] { "ShellBackgroundColor", "ShellBackground", "ShellTitleColor" }));
			Assert.That(lightDarkMethods, Is.Empty);
		}
	}

	[TestCaseSource(nameof(LightDarkMethods))]
	public void EveryLightDarkMethod_FollowsTheTheme(MethodInfo generatedMethod)
	{
		// Arrange
		var element = CreateElement(generatedMethod);
		var method = generatedMethod.MakeGenericMethod(element.GetType());
		var property = GetBindableProperty(generatedMethod);
		var (light, dark) = CreateValues(generatedMethod);
		AddToWindow(element);
		SetTheme(AppTheme.Light);

		// Act
		var result = method.Invoke(null, [element, light, dark]);
		var valueInLight = element.GetValue(property);
		SetTheme(AppTheme.Dark);
		var valueInDark = element.GetValue(property);
		SetTheme(AppTheme.Unspecified);
		var valueInUnspecified = element.GetValue(property);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(method.ReturnType, Is.EqualTo(element.GetType()));
			Assert.That(result, Is.SameAs(element));
			Assert.That(valueInLight, Is.EqualTo(light));
			Assert.That(valueInDark, Is.EqualTo(dark));
			Assert.That(valueInUnspecified, Is.EqualTo(light));
		}
	}

	[TestCaseSource(nameof(LightDarkMethods))]
	public void EveryLightDarkMethod_NullForOneTheme_SetsNullInThatThemeOnly(MethodInfo method)
	{
		// Arrange
		var property = GetBindableProperty(method);
		var (light, dark) = CreateValues(method);

		// Act
		var withoutLight = GetValueInEachTheme(null, dark);
		var withoutDark = GetValueInEachTheme(light, null);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(withoutLight, Is.EqualTo((default(object), dark)));
			Assert.That(withoutDark, Is.EqualTo((light, default(object))));
		}

		(object? InLight, object? InDark) GetValueInEachTheme(object? light, object? dark)
		{
			var element = CreateElement(method);
			AddToWindow(element);
			SetTheme(AppTheme.Light);
			method.MakeGenericMethod(element.GetType()).Invoke(null, [element, light, dark]);
			var valueInLight = element.GetValue(property);
			SetTheme(AppTheme.Dark);

			return (valueInLight, element.GetValue(property));
		}
	}

	[Test]
	public void ThemeChangesBeforeTheLabelIsShown_ShowsTheNewThemesColor()
	{
		// Arrange
		SetTheme(AppTheme.Light);
		var label = new Label().TextColor(light: Colors.Black, dark: Colors.White);
		SetTheme(AppTheme.Dark);

		// Act
		AddToWindow(label);

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.White));
	}

	[Test]
	public void Background_TakesColorsAndBrushes()
	{
		// Arrange
		var gradient = new LinearGradientBrush();
		SetTheme(AppTheme.Light);

		// Act
		var label = new Label().Background(light: Colors.White, dark: gradient);
		var valueInLight = label.Background;
		AddToWindow(label);
		SetTheme(AppTheme.Dark);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(valueInLight, Is.EqualTo(new SolidColorBrush(Colors.White)));
			Assert.That(label.Background, Is.SameAs(gradient));
		}
	}

	[Test]
	public void OneColorAfterLightAndDark_KeepsTheOneColor()
	{
		// Arrange
		SetTheme(AppTheme.Light);
		var label = new Label();
		AddToWindow(label);

		// Act
		label.TextColor(light: Colors.Black, dark: Colors.White).TextColor(Colors.Red);
		SetTheme(AppTheme.Dark);

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
	}

	[Test]
	public async Task RemovedView_IsCollected()
	{
		// Arrange
		var page = new ContentPage();
		Application.Current!.Windows[0].Page = page;
		var label = ShowThemedLabelThenRemoveIt(page);

		// Act
		for (var i = 0; i < 5 && label.IsAlive; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			await Task.Delay(20);
		}

		// Assert
		Assert.That(label.IsAlive, Is.False);
		GC.KeepAlive(page);

		// In a method of its own, so that no local of the test keeps the label
		[MethodImpl(MethodImplOptions.NoInlining)]
		static WeakReference ShowThemedLabelThenRemoveIt(ContentPage page)
		{
			page.Content = new Label().TextColor(light: Colors.Black, dark: Colors.White);
			SetTheme(AppTheme.Dark);
			var label = new WeakReference(page.Content);
			page.Content = null;

			return label;
		}
	}

	[Test]
	public void SupportDerivedFromControls()
	{
		// Act
		DerivedFromLabel label = new DerivedFromLabel()
			.TextColor(light: Colors.Black, dark: Colors.White)
			.BackgroundColor(light: Colors.White, dark: Colors.Black)
			.Background(light: Brush.White, dark: Brush.Black);
		DerivedFromEntry entry = new DerivedFromEntry()
			.TextColor(light: Colors.Black, dark: Colors.White)
			.PlaceholderColor(light: Colors.DarkGray, dark: Colors.LightGray);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(label.TextColor, Is.EqualTo(Colors.Black));
			Assert.That(entry.PlaceholderColor, Is.EqualTo(Colors.DarkGray));
		}
	}

	static bool IsLightDarkMethod(MethodInfo method) => method.IsDefined(typeof(GeneratedCodeAttribute)) && method.GetParameters() is [_, { Name: "light" }, { Name: "dark" }];

	static void SetTheme(AppTheme theme) => Application.Current!.UserAppTheme = theme;

	// A theme change reaches only the elements in a window
	static void AddToWindow(Element element)
	{
		var page = new ContentPage();
		Application.Current!.Windows[0].Page = page;
		page.AddLogicalChild(element);
	}

	static Type GetDeclaringType(MethodInfo method) => method.GetGenericArguments().Single().GetGenericParameterConstraints().Single();

	// A method that is generated for an attached property isn't named after a property of the control
	static bool IsAttachedColorOrBrushSetter(MethodInfo method) => method.IsDefined(typeof(GeneratedCodeAttribute))
		&& !IsObsolete(method)
		&& method.GetParameters() is [_, ParameterInfo value] && IsColorOrBrush(value.ParameterType)
		&& GetDeclaringType(method) is Type receiverType && receiverType.IsAssignableTo(typeof(Element)) && receiverType.GetProperty(method.Name) is null;

	static BindableProperty GetBindableProperty(MethodInfo method) => FindBindableProperty(GetDeclaringType(method), method.Name)
		?? FindAttachedProperty(method)
		?? throw new InvalidOperationException($"{GetDeclaringType(method).Name} has no {method.Name}Property, so this test needs to be told which BindableProperty {method.Name}(light, dark) sets.");

	static BindableProperty? FindBindableProperty(Type type, string propertyName) =>
		type.GetField($"{propertyName}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)?.GetValue(null) as BindableProperty;

	static BindableProperty? FindAttachedProperty(MethodInfo method) => mauiTypes
		.Where(owner => $"{owner.Name}Extensions" == method.DeclaringType!.Name && method.Name.StartsWith(owner.Name, StringComparison.Ordinal))
		.Select(owner => FindBindableProperty(owner, method.Name[owner.Name.Length..]))
		.SingleOrDefault();

	// A control derived from the method's type where MAUI has one, to show that each method keeps the caller's type
	static Element CreateElement(MethodInfo method)
	{
		var declaringType = GetDeclaringType(method);
		var type = mauiTypes.Where(type => type.IsAssignableTo(declaringType) && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null)
			.OrderBy(type => type == declaringType)
			.First();

		return (Element)Activator.CreateInstance(type)!;
	}

	static (object Light, object Dark) CreateValues(MethodInfo method) => method.GetParameters()[1].ParameterType == typeof(Color)
		? (Colors.Red, Colors.Blue)
		: (new SolidColorBrush(Colors.Red), new SolidColorBrush(Colors.Blue));

	static bool CanExtend(MethodInfo method, Type type) => method.GetParameters()[0].ParameterType is { IsGenericParameter: true } receiver
		? receiver.GetGenericParameterConstraints().All(constraint => constraint.IsAssignableFrom(type))
		: method.GetParameters()[0].ParameterType.IsAssignableFrom(type);

	static bool IsColorOrBrush(Type type) => type == typeof(Color) || type == typeof(Brush);

	static bool IsObsolete(MemberInfo member) => member.IsDefined(typeof(ObsoleteAttribute));

	class DerivedFromLabel : Label;

	class DerivedFromEntry : Entry;
}