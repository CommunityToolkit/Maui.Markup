using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Only generated code uses this class. It assigns a get-only property such as <c>Label Header { get; }</c> when a page gets its UI again, because C# allows that only in the constructor</summary>
/// <typeparam name="T">The type of the property. The generated code names it, so that <c>Header = new()</c> still compiles</typeparam>
[EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable IDE1006 // The underscores mark it as not for app code
public sealed class __GetOnlyProperty<T>
#pragma warning restore IDE1006
{
	readonly object instance;
	readonly FieldInfo backingField;

	/// <summary>Finds the field in which the compiler keeps the value of the property</summary>
	/// <param name="instance">The page or view</param>
	/// <param name="type">The class that declares the property</param>
	/// <param name="name">The name of the property</param>
	public __GetOnlyProperty(object instance, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicFields)] Type type, string name)
	{
		this.instance = instance;

		// .NET finds no field that Hot Reload added to a generic class
		backingField = type.GetField($"<{name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
			?? throw new MissingFieldException($"Restart the app to use the new get-only property '{name}' of '{type}'");
	}

	/// <summary>The value of the property</summary>
	public T Value
	{
		get => (T)backingField.GetValue(instance)!;
		set => backingField.SetValue(instance, value);
	}
}