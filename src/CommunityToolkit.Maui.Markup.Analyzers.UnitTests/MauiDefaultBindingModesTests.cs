using System.Collections;
using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class MauiDefaultBindingModesTests
{
	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	[TestCase(BindingMode.OneTime)]
	public void FieldsThatDefaultToTheMode_EveryBindablePropertyOfMauiAssemblies_ListsExactlyThoseAnAppCanBind(BindingMode mode)
	{
		// Arrange
		var fields = GetBindablePropertyFields();
		var table = mode switch
		{
			BindingMode.TwoWay => MauiDefaultBindingModes.TwoWayFields,
			BindingMode.OneTime => MauiDefaultBindingModes.OneTimeFields,
			_ => MauiDefaultBindingModes.OneWayToSourceFields
		};

		// Act
		var expected = fields
			.Where(field => GetValue(field) is { IsReadOnly: false } property && property.DefaultBindingMode == mode)
			.Select(static field => GetKey(field))
			.Order(StringComparer.Ordinal)
			.ToList();

		// Assert
		Assert.That(table.Order(StringComparer.Ordinal), Is.EqualTo(expected), () => mode + Environment.NewLine + string.Join(Environment.NewLine, expected));
	}

	// The analyzer takes this from the property's setter, so the read-only properties need no table.
	[Test]
	public void PropertiesThatOnlyMauiCanSet_EveryBindablePropertyOfMauiAssemblies_AreOneWayToSourceByDefault()
	{
		// Arrange
		var properties = GetBindablePropertyFields()
			.Where(static field => field.DeclaringType!.GetMember(field.Name[..^"Property".Length], BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is [PropertyInfo { SetMethod: null or { IsPublic: false } }])
			.ToList();

		// Act
		var otherModes = properties
			.Where(static field => GetValue(field).DefaultBindingMode is not BindingMode.OneWayToSource)
			.Select(static field => GetKey(field));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(properties.Select(static field => field.Name), Does.Contain(nameof(VisualElement.WidthProperty)));
			Assert.That(otherModes, Is.Empty);
		});
	}

	[Test]
	public void TwoWayFields_AttachedPropertyDeclaredWithAnInterfaceOfTheMauiAssembly_IsListed()
	{
		// Arrange
		const string field = "Microsoft.Maui.Controls.RadioButtonGroup.SelectedValueProperty";

		// Act
		var declaringAssembly = RadioButtonGroup.SelectedValueProperty.DeclaringType.Assembly.GetName().Name;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(declaringAssembly, Is.EqualTo("Microsoft.Maui"));
			Assert.That(MauiDefaultBindingModes.TwoWayFields, Does.Contain(field));
		});
	}

	[Test]
	public void DefaultProperties_EveryBuiltInDefaultProperty_NamesItsField()
	{
		// Arrange
		var table = (IDictionary)typeof(DefaultBindableProperties)
			.GetNestedType("BuiltInDefaultProperties", BindingFlags.NonPublic)!
			.GetField("ByType", BindingFlags.Static | BindingFlags.NonPublic)!
			.GetValue(null)!;
		var expected = table.Keys.Cast<Type>().ToDictionary(static type => type.FullName!, type => ((Func<BindableProperty>)table[type]!)(), StringComparer.Ordinal);

		// Act
		var listed = MauiDefaultBindingModes.DefaultProperties.ToDictionary(static entry => entry.Key, static entry => GetProperty(entry.Value), StringComparer.Ordinal);

		// Assert
		Assert.That(listed, Is.EquivalentTo(expected));
	}

	[Test]
	public void OneWayFieldsThatTheUserChanges_EveryEntry_ExistsAndIsOneWayByDefault()
	{
		// Arrange
		var entries = MauiDefaultBindingModes.OneWayFieldsThatTheUserChanges;

		// Act
		var others = entries.Where(static key => GetProperty(key) is not { IsReadOnly: false, DefaultBindingMode: BindingMode.OneWay });

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entries, Has.Count.EqualTo(16));
			Assert.That(others, Is.Empty);
		});
	}

	[Test]
	public void IndexFields_EveryEntry_ExistsAndIsATwoWayInt()
	{
		// Arrange
		var entries = MauiDefaultBindingModes.IndexFields;

		// Act
		var others = entries.Where(static key => GetProperty(key) is not { IsReadOnly: false, DefaultBindingMode: BindingMode.TwoWay } property || property.ReturnType != typeof(int));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entries, Has.Count.EqualTo(3));
			Assert.That(others, Is.Empty);
		});
	}

	// This proves only that a change in the control is written back. Whether the user or the platform changes the property is checked by hand when an entry is added.
	[TestCaseSource(nameof(GetOneWayFieldsThatTheUserChanges))]
	public void BindTwoWay_OneWayFieldThatTheUserChanges_WritesTheSource(string key)
	{
		// Arrange
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		var property = GetProperty(key);
		var typeName = key[..key.LastIndexOf('.')];
		var type = typeof(Entry).Assembly.GetType(typeName, true)!;
		var control = (BindableObject)Activator.CreateInstance(type == typeof(InputView) ? typeof(Entry) : type)!;
		if (control is InputView inputView)
		{
			inputView.Text = "a longer text";
		}
		else if (control is FlyoutPage flyoutPage)
		{
			flyoutPage.Flyout = new ContentPage { Title = "Flyout" };
			flyoutPage.Detail = new ContentPage();
		}

		// Act
		var (written, expected) = property.ReturnType switch
		{
			Type returnType when returnType == typeof(int) => WriteThroughBindTwoWay(control, property, 3),
			Type returnType when returnType == typeof(bool) => WriteThroughBindTwoWay(control, property, true),
			Type returnType when returnType == typeof(double) => WriteThroughBindTwoWay(control, property, 42d),
			Type returnType when returnType == typeof(string) => WriteThroughBindTwoWay(control, property, "agent"),
			_ => WriteThroughBindTwoWay<IList<object>>(control, property, ["selected"])
		};

		// Assert
		Assert.That(written, Is.EqualTo(expected));
	}

	[Test]
	public void MauiMajorVersion_ReferencedMaui_IsTheOneTheListsWereCheckedAgainst()
	{
		// Arrange
		var assembly = typeof(Entry).Assembly;

		// Act
		var version = assembly.GetName().Version!;

		// Assert
		Assert.That(version.Major, Is.EqualTo(MauiDefaultBindingModes.MauiMajorVersion), "Check every list in MauiDefaultBindingModes against this .NET MAUI, then raise MauiMajorVersion");
	}

	static (object? Written, object? Expected) WriteThroughBindTwoWay<T>(BindableObject control, BindableProperty property, T value)
	{
		var source = new Holder<T>();
		control.BindTwoWay(property, static (Holder<T> holder) => holder.Value, source: source);
		control.SetValue(property, value);

		return (source.Value, value);
	}

	sealed class Holder<T>
	{
		public T? Value { get; set; }
	}

	static IEnumerable<string> GetOneWayFieldsThatTheUserChanges() => MauiDefaultBindingModes.OneWayFieldsThatTheUserChanges.Order(StringComparer.Ordinal);

	static BindableProperty GetProperty(string key)
	{
		var type = typeof(Entry).Assembly.GetType(key[..key.LastIndexOf('.')], true)!;

		return (BindableProperty)type.GetField(key[(key.LastIndexOf('.') + 1)..], BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
	}

	static IEnumerable<FieldInfo> GetBindablePropertyFields()
		=> GetMauiAssemblies()
			.SelectMany(static assembly => assembly.GetExportedTypes())
			// Its type arguments can't be named by an app, and its properties aren't ones an app binds.
			.Where(static type => type.Namespace is not "Microsoft.Maui.Controls.Internals")
			.SelectMany(static type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(static field => field.FieldType == typeof(BindableProperty));

	// A generic class's field, such as MultiPage<T>.SelectedItemProperty, can only be read through a constructed type.
	static BindableProperty GetValue(FieldInfo field)
	{
		var type = field.DeclaringType!;
		if (type.ContainsGenericParameters)
		{
			var arguments = type.GetGenericArguments().Select(static argument => argument.GetGenericParameterConstraints().FirstOrDefault() ?? typeof(object));
			field = type.MakeGenericType([.. arguments]).GetField(field.Name)!;
		}

		return (BindableProperty)field.GetValue(null)!;
	}

	// As the analyzer names it: Namespace.Type<T>.Field
	static string GetKey(FieldInfo field)
	{
		var type = field.DeclaringType!;
		var typeName = type.IsGenericTypeDefinition
			? $"{type.FullName![..type.FullName!.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(static argument => argument.Name))}>"
			: type.FullName;

		return $"{typeName}.{field.Name}";
	}

	static IEnumerable<Assembly> GetMauiAssemblies()
	{
		var assemblies = new Dictionary<string, Assembly>(StringComparer.Ordinal);
		var remaining = new Queue<Assembly>([typeof(TypedBindingExtensions).Assembly]);
		while (remaining.TryDequeue(out var assembly))
		{
			foreach (var reference in assembly.GetReferencedAssemblies())
			{
				if (reference.Name is string name
					&& (name is "Microsoft.Maui" || name.StartsWith("Microsoft.Maui.", StringComparison.Ordinal))
					&& !assemblies.ContainsKey(name))
				{
					var loaded = Assembly.Load(reference);
					assemblies.Add(name, loaded);
					remaining.Enqueue(loaded);
				}
			}
		}

		return assemblies.Values;
	}
}