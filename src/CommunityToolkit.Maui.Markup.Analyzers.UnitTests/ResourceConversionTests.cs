using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Compares MCTM021 with what .NET MAUI and Markup do when the app runs.</summary>
[TestFixture, NonParallelizable]
public class ResourceConversionTests
{
	const string implicitOperatorsSwitch = "Microsoft.Maui.RuntimeFeature.IsImplicitCastOperatorsUsageViaReflectionSupported";

	static readonly Type[] commonTypes = [typeof(Color), typeof(Brush), typeof(SolidColorBrush), typeof(Style), typeof(double), typeof(int), typeof(float), typeof(Thickness), typeof(string), typeof(DataTemplate), typeof(ControlTemplate)];

	CSharpCompilation compilation = null!;
	ResourceConversion conversion = null!;
	Application? originalApplication;

	[OneTimeSetUp]
	public async Task CreateCompilation()
	{
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		originalApplication = Application.Current;

		var references = await TestReferenceAssemblies.Current.ResolveAsync(LanguageNames.CSharp, CancellationToken.None);
		Type[] typesForAssemblies = [typeof(Application), typeof(Microsoft.Maui.Controls.Xaml.Extensions), typeof(IView), typeof(Color), typeof(Microsoft.Maui.Devices.DeviceInfo), typeof(CommunityToolkit.Maui.Markup.TypedBindingExtensions)];
		compilation = CSharpCompilation.Create("Oracle", references: references.AddRange(typesForAssemblies.Select(static type => MetadataReference.CreateFromFile(type.Assembly.Location))));

		Assert.That(MarkupSymbols.TryCreate(compilation, out var symbols), Is.True);
		conversion = new ResourceConversion(compilation, symbols!);
	}

	[OneTimeTearDown]
	public void RestoreApplication() => Application.Current = originalApplication;

	[Test]
	public void CanSetProperty_EveryValueAndPropertyTypeThatMauiConverts_IsTrue()
	{
		// Arrange
		var values = CreateValues();
		var properties = FindOnePropertyPerType();
		var disagreements = new SortedSet<string>(StringComparer.Ordinal);
		var accepted = new SortedSet<string>(StringComparer.Ordinal);
		var comparisons = 0;

		// Act
		foreach (var isImplicitOperatorSupported in new[] { true, false })
		{
			foreach (var value in values)
			{
				foreach (var property in properties)
				{
					comparisons++;
					if (IsConvertedByMaui(property, value, isImplicitOperatorSupported)
						&& !conversion.CanSetProperty(GetSymbol(value.GetType()), GetSymbol(property.ReturnType)))
					{
						if (FindAcceptedDifference(value, property.ReturnType, isImplicitOperatorSupported) is string reason)
						{
							accepted.Add(reason);
						}
						else
						{
							disagreements.Add($"{value.GetType()} -> {property.ReturnType} (implicit operators: {isImplicitOperatorSupported})");
						}
					}
				}
			}
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(comparisons, Is.GreaterThan(15_000));
			Assert.That(disagreements, Is.Empty, string.Join(Environment.NewLine, disagreements));
			Assert.That(accepted, Has.Count.EqualTo(3), "Each accepted difference must still exist");
		}
	}

	[Test]
	public void CanSetProperty_CommonPairThatMauiDoesNotConvert_IsFalse()
	{
		// Arrange
		var values = CreateValues().Where(static value => commonTypes.Contains(value.GetType())).ToList();
		var properties = FindOnePropertyPerType().Where(static property => commonTypes.Contains(property.ReturnType)).ToList();
		var missed = new List<string>();
		var rejected = 0;

		// Act
		foreach (var value in values)
		{
			foreach (var property in properties)
			{
				if (!IsConvertedByMaui(property, value, true) && !IsConvertedByMaui(property, value, false))
				{
					rejected++;
					if (conversion.CanSetProperty(GetSymbol(value.GetType()), GetSymbol(property.ReturnType)))
					{
						missed.Add($"{value.GetType().Name} -> {property.ReturnType.Name}");
					}
				}
			}
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(rejected, Is.GreaterThan(50));
			Assert.That(missed, Is.Empty, string.Join(Environment.NewLine, missed));
		}
	}

	[Test]
	public void CanRead_EveryResourceThatStaticResourceOfTReturns_IsTrue()
	{
		// Arrange
		var values = CreateValues();
		var requestedTypes = commonTypes
			.Concat([typeof(object), typeof(long), typeof(decimal), typeof(double?), typeof(int?), typeof(Thickness?), typeof(View), typeof(VisualElement), typeof(IView), typeof(IShape), typeof(ImageSource), typeof(System.Windows.Input.ICommand), typeof(System.Collections.IEnumerable), typeof(IComparable), typeof(Style<Label>), typeof(Shape), typeof(Geometry), typeof(Keyboard), typeof(IItemsLayout)])
			.Distinct()
			.ToList();
		var disagreements = new List<string>();
		var throwing = 0;

		// Act
		foreach (var value in values)
		{
			foreach (var requestedType in requestedTypes.Append(value.GetType()).Where(static type => type.IsPublic))
			{
				var isReturned = IsReturnedByStaticResource(value, requestedType);
				throwing += isReturned ? 0 : 1;

				if (isReturned && !conversion.CanRead(GetSymbol(value.GetType()), GetSymbol(requestedType)))
				{
					disagreements.Add($"{value.GetType()} -> {requestedType}");
				}
			}
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(throwing, Is.GreaterThan(1_000));
			Assert.That(disagreements, Is.Empty, string.Join(Environment.NewLine, disagreements));
		}
	}

	[Test]
	public void CanRead_CommonPairThatStaticResourceOfTRejects_IsFalse()
	{
		// Arrange
		var values = CreateValues().Where(static value => commonTypes.Contains(value.GetType())).ToList();
		var missed = new List<string>();
		var rejected = 0;

		// Act
		foreach (var value in values)
		{
			foreach (var requestedType in commonTypes)
			{
				if (!IsReturnedByStaticResource(value, requestedType))
				{
					rejected++;
					if (conversion.CanRead(GetSymbol(value.GetType()), GetSymbol(requestedType)))
					{
						missed.Add($"{value.GetType().Name} -> {requestedType.Name}");
					}
				}
			}
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(rejected, Is.GreaterThan(50));
			Assert.That(missed, Is.Empty, string.Join(Environment.NewLine, missed));
		}
	}

	[Test]
	public void FindPropertyType_EveryBindablePropertyOfMaui_FindsItsTypeOrAWiderOne()
	{
		// Arrange
		var fields = typeof(Label).Assembly.GetExportedTypes()
			.Where(static type => !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty) && field.Name.EndsWith("Property", StringComparison.Ordinal))
			.ToList();
		var narrower = new List<string>();
		var wider = new List<string>();
		var notFound = new List<string>();

		// Act
		foreach (var field in fields)
		{
			var name = $"{field.DeclaringType!.Name}.{field.Name}";
			var declared = GetSymbol(((BindableProperty)field.GetValue(null)!).ReturnType);
			var found = StaticResourceTypeAnalyzer.Rule.FindPropertyType(GetNamedSymbol(field.DeclaringType), field.Name[..^"Property".Length]);

			if (found is null)
			{
				notFound.Add(name);
			}
			else if (!SymbolEqualityComparer.Default.Equals(found, declared))
			{
				(compilation.ClassifyConversion(declared, found).IsImplicit ? wider : narrower).Add($"{name}: {found.ToDisplayString()}");
			}
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fields, Has.Count.GreaterThan(900));
			Assert.That(narrower, Is.Empty, string.Join(Environment.NewLine, narrower));
			Assert.That(wider, Is.EquivalentTo(new[]
			{
				"Shell.ItemsProperty: System.Collections.Generic.IList<Microsoft.Maui.Controls.ShellItem>",
				"ShellItem.ItemsProperty: System.Collections.Generic.IList<Microsoft.Maui.Controls.ShellSection>",
				"ShellSection.ItemsProperty: System.Collections.Generic.IList<Microsoft.Maui.Controls.ShellContent>",
				"ToolTipProperties.TextProperty: object",
				"Window.TitleBarProperty: Microsoft.Maui.ITitleBar?"
			}), string.Join(Environment.NewLine, wider));
			Assert.That(notFound, Is.EquivalentTo(new[]
			{
				"Page.ModalPopoverRectProperty",
				"Page.ModalPopoverSourceViewProperty",
				"ProgressBar.ProgressBarPulsingStatusProperty",
				"VisualElement.IsFocusAllowedProperty"
			}), string.Join(Environment.NewLine, notFound));
		}
	}

	// What MCTM021 reports although .NET MAUI converts it, in one of its two modes. No app means to do either
	static string? FindAcceptedDifference(object value, Type propertyType, bool isImplicitOperatorSupported)
	{
		// LayoutOptions' type converter says that it converts to every type
		if (value is LayoutOptions && !isImplicitOperatorSupported)
		{
			return nameof(LayoutOptions);
		}

		// So do the converters of the FlexLayout enums
		if (value is Enum && value.GetType().Namespace is "Microsoft.Maui.Layouts" && !isImplicitOperatorSupported)
		{
			return nameof(Microsoft.Maui.Layouts);
		}

		// Reflection passes an enum or a char to an operator that takes a number, which C# doesn't
		Type[] structsMadeFromNumbers = [typeof(CornerRadius), typeof(GridLength), typeof(FlexBasis), typeof(float?), typeof(Thickness)];
		return value is Enum && structsMadeFromNumbers.Contains(propertyType) && isImplicitOperatorSupported
			? nameof(Enum)
			: null;
	}

	static bool IsConvertedByMaui(BindableProperty property, object value, bool isImplicitOperatorSupported)
	{
		var tryConvert = typeof(BindableProperty).GetMethod("TryConvert", BindingFlags.Instance | BindingFlags.NonPublic)
			?? throw new InvalidOperationException("BindableProperty.TryConvert no longer exists");
		var wasSet = AppContext.TryGetSwitch(implicitOperatorsSwitch, out var previous);
		AppContext.SetSwitch(implicitOperatorsSwitch, isImplicitOperatorSupported);

		try
		{
			return (bool)tryConvert.Invoke(property, [value])!;
		}
		catch (TargetInvocationException)
		{
			// It tried to convert, so the app gets an exception instead of the silent failure that MCTM021 is about
			return true;
		}
		finally
		{
			AppContext.SetSwitch(implicitOperatorsSwitch, !wasSet || previous);
		}
	}

	static bool IsReturnedByStaticResource(object value, Type requestedType)
	{
		var application = new Application();
		application.Resources.Add("Value", value);
		Application.Current = application;

		var staticResource = typeof(CommunityToolkit.Maui.Markup.MarkupValues).GetMethod(nameof(CommunityToolkit.Maui.Markup.MarkupValues.StaticResource))!.MakeGenericMethod(requestedType);

		try
		{
			staticResource.Invoke(null, ["Value"]);
			return true;
		}
		catch (TargetInvocationException exception) when (exception.InnerException is InvalidCastException)
		{
			return false;
		}
	}

	static List<BindableProperty> FindOnePropertyPerType()
		=> typeof(Label).Assembly.GetExportedTypes()
			.Where(static type => !type.ContainsGenericParameters)
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty))
			.Select(static field => (BindableProperty)field.GetValue(null)!)
			.DistinctBy(static property => property.ReturnType)
			.OrderBy(static property => property.ReturnType.ToString(), StringComparer.Ordinal)
			.ToList();

	// Every type of .NET MAUI that can be created, and the types of .NET that it converts
	static List<object> CreateValues()
	{
		var values = CreateChosenValues();
		var chosenTypes = values.Select(static value => value.GetType()).ToHashSet();
		Type[] mauiTypes = [typeof(Application), typeof(Microsoft.Maui.Controls.Xaml.Extensions), typeof(IView), typeof(Color)];

		foreach (var type in mauiTypes.Select(static type => type.Assembly).Distinct().SelectMany(static assembly => assembly.GetExportedTypes()))
		{
			if (!type.IsAbstract && !type.ContainsGenericParameters && !chosenTypes.Contains(type) && TryCreate(type, out var value))
			{
				values.Add(value);
			}
		}

		return values;
	}

	static bool TryCreate(Type type, [NotNullWhen(true)] out object? value)
	{
		try
		{
			value = type.IsEnum
				? Enum.GetValues(type).Cast<object>().FirstOrDefault()
				: type.IsValueType || type.GetConstructor(Type.EmptyTypes) is not null ? Activator.CreateInstance(type) : null;
		}
		catch (Exception)
		{
			value = null;
		}

		return value is not null;
	}

	static List<object> CreateChosenValues() =>
	[
		new DateOnly(2026, 1, 1), new TimeOnly(9, 0), (sbyte)1, (ushort)1, 1u, 1ul,
		"text", "14", true, (byte)1, (short)1, 1, 1L, 1f, 1d, 1m, 'c', TimeSpan.FromSeconds(1), new DateTime(2026, 1, 1), new Uri("https://example.com"),
		Colors.Red, new SolidColorBrush(Colors.Red), new LinearGradientBrush(), new RadialGradientBrush(), new Thickness(1), new CornerRadius(1), new GridLength(1), new Size(1, 1), new Point(1, 1), new Rect(0, 0, 1, 1),
		new Shadow(), new RoundRectangle(), new Ellipse(), new PathGeometry(), new TranslateTransform(), new Style(typeof(Label)), new DataTemplate(), new ControlTemplate(), new Label(), new Grid(), new Image(), new Span(),
		new FontImageSource(), new FileImageSource { File = "a.png" }, new UriImageSource { Uri = new Uri("https://example.com") }, LayoutOptions.Center, TextAlignment.Center, FontAttributes.Bold, Aspect.Fill, LineBreakMode.WordWrap,
		Keyboard.Email, Easing.Linear, new Command(static () => { }), new FormattedString(), new ColumnDefinitionCollection(), new RowDefinitionCollection(), new LinearItemsLayout(ItemsLayoutOrientation.Vertical), new Binding("Name"),
		new List<string>(), new[] { "a" }, new DoubleCollection(), new CommunityToolkit.Maui.Markup.Style<Label>(),
		new OnPlatform<double> { Default = 2 }, new OnPlatform<Color> { Default = Colors.Red }, new OnPlatform<string> { Default = "a" }, new OnPlatform<Thickness> { Default = new Thickness(1) }, new OnIdiom<double> { Default = 2 }
	];

	ITypeSymbol GetSymbol(Type type)
	{
		if (type.IsArray)
		{
			return compilation.CreateArrayTypeSymbol(GetSymbol(type.GetElementType()!));
		}

		if (type.IsGenericType)
		{
			return GetNamedSymbol(type.GetGenericTypeDefinition()).Construct([.. type.GetGenericArguments().Select(GetSymbol)]);
		}

		return GetNamedSymbol(type);
	}

	INamedTypeSymbol GetNamedSymbol(Type type)
		=> compilation.GetTypeByMetadataName(type.FullName!)
			?? compilation.SourceModule.ReferencedAssemblySymbols.Select(assembly => assembly.GetTypeByMetadataName(type.FullName!)).OfType<INamedTypeSymbol>().FirstOrDefault()
			?? throw new InvalidOperationException($"{type} isn't in the compilation");
}
