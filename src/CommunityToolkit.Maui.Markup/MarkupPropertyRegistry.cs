using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Used by generated code. Lets Markup's interface-based setters find a control's own property.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MarkupPropertyRegistry
{
	static PropertyLookup? latestLookup;

	/// <summary>Adds the function that finds the bindable properties of the controls that an assembly opts in with <see cref="GenerateMarkupExtensionsAttribute"/>.</summary>
	/// <param name="findProperty">
	/// Returns the bindable property that a type itself declares under a name, or <see langword="null"/> for every type and name that it doesn't know.
	/// Markup calls it on the thread of the setter that needs the property: first with the type of the control, then with each of its base types.
	/// Once it has returned a property for a type and name, it must keep returning that property, because Markup may remember it.
	/// </param>
	/// <exception cref="ArgumentNullException"><paramref name="findProperty"/> is <see langword="null"/>.</exception>
	// Runs while the app launches, so it only keeps the function
	public static void Register(Func<Type, string, BindableProperty?> findProperty)
	{
		ArgumentNullException.ThrowIfNull(findProperty);

		var lookup = new PropertyLookup(findProperty);
		do
		{
			lookup.Next = latestLookup;
		}
		while (Interlocked.CompareExchange(ref latestLookup, lookup, lookup.Next) != lookup.Next);
	}

	internal static BindableProperty? Find(BindableObject bindable, string propertyName)
	{
		// Every assembly is asked about a type before its base type, because a control's own property wins over one that it hides
		for (var type = bindable.GetType(); type is not null; type = type.BaseType)
		{
			for (var lookup = latestLookup; lookup is not null; lookup = lookup.Next)
			{
				if (lookup.FindProperty(type, propertyName) is BindableProperty property)
				{
					return property;
				}
			}
		}

		return null;
	}

	sealed class PropertyLookup(Func<Type, string, BindableProperty?> findProperty)
	{
		public Func<Type, string, BindableProperty?> FindProperty { get; } = findProperty;

		public PropertyLookup? Next { get; set; }
	}
}