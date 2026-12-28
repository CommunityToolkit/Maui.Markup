namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="Shadow"/>.</summary>
public static partial class ShadowExtensions
{
	/// <summary>Sets <see cref="Shadow.Offset"/>, how far the shadow is moved from the element that has it.</summary>
	/// <typeparam name="TShadow">The type of the <paramref name="shadow"/>.</typeparam>
	/// <param name="shadow">The shadow to change.</param>
	/// <param name="x">The distance to the right. A negative value moves the shadow to the left.</param>
	/// <param name="y">The distance down. A negative value moves the shadow up.</param>
	/// <returns>The same <paramref name="shadow"/>, so calls chain.</returns>
	public static TShadow Offset<TShadow>(this TShadow shadow, double x, double y) where TShadow : Shadow
	{
		shadow.Offset = new Point(x, y);
		return shadow;
	}
}