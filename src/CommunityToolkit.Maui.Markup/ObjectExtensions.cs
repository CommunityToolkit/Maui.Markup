using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Unconstrained Objects
/// </summary>
public static class ObjectExtensions
{
	/// <summary>Assigns the object to a variable and returns the same object, so calls chain. C# infers the variable's type: <c>.Assign(out var label)</c>.</summary>
	/// <typeparam name="TAssignable">The type of the object.</typeparam>
	/// <param name="assignable">The object to assign.</param>
	/// <param name="variable">The variable that gets the object.</param>
	/// <returns>The same <paramref name="assignable"/>.</returns>
	public static TAssignable Assign<TAssignable>(this TAssignable assignable, out TAssignable variable)
	{
		variable = assignable;
		return assignable;
	}

	/// <summary>
	/// Assign <typeparamref name="TAssignable"/> to a variable
	/// </summary>
	/// <typeparam name="TAssignable"></typeparam>
	/// <typeparam name="TVariable"></typeparam>
	/// <param name="assignable"></param>
	/// <param name="variable"></param>
	/// <returns>TBindable</returns>
	// Without the priority, a call such as Assign(out Label label) is ambiguous between the two overloads
	[OverloadResolutionPriority(1)]
	public static TAssignable Assign<TAssignable, TVariable>(this TAssignable assignable, out TVariable variable)
		where TAssignable : TVariable
	{
		variable = assignable;
		return assignable;
	}

	/// <summary>
	/// Perform an action on <typeparamref name="TAssignable"/>
	/// </summary>
	/// <typeparam name="TAssignable"></typeparam>
	/// <param name="assignable"></param>
	/// <param name="action"></param>
	/// <returns>TBindable</returns>
	public static TAssignable Invoke<TAssignable>(this TAssignable assignable, Action<TAssignable> action)
	{
		ArgumentNullException.ThrowIfNull(action);

		action(assignable);
		return assignable;
	}
}