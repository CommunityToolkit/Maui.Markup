using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup;

/// <summary>The <c>source</c> of a typed binding: the object that the lambda reads, and writes for BindTwoWay or a setter, or a <see cref="RelativeBindingSource"/> that finds it from the bound view.</summary>
/// <remarks>Pass either one directly, without naming this type: <c>source: viewModel</c>, or <c>source: Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. An object of another type does not compile.</remarks>
/// <typeparam name="TBindingContext">The type of the lambda's parameter.</typeparam>
public union BindingSource<TBindingContext>(TBindingContext?, RelativeBindingSource) where TBindingContext : class?
{
	/// <summary>Don't use this constructor: a source without an object reads the BindingContext, which <c>source: new()</c> doesn't say.</summary>
	// Stays when the other obsolete members are removed: without it, source: new() compiles again and reads the BindingContext
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Write the type of the object to bind to: source: new MyViewModel(). To read the BindingContext, leave source out.", error: true)]
	public BindingSource() : this((TBindingContext?)null)
	{
	}
}