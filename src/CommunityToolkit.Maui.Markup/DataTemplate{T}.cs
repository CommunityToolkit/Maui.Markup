using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>A <see cref="DataTemplate"/> that creates a new <typeparamref name="TTemplateContent"/> each time, like <c>{DataTemplate local:MainPage}</c> in XAML.</summary>
/// <remarks>In <see cref="ShellContent.ContentTemplate"/>, <typeparamref name="TTemplateContent"/> can have constructor parameters, which come from the app's registered services. Everywhere else it needs a public constructor without parameters; if it has none, use a lambda instead.</remarks>
/// <typeparam name="TTemplateContent">The type to create: a <see cref="Page"/> for Shell, a <see cref="View"/> for a list.</typeparam>
public sealed class DataTemplate<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TTemplateContent> : DataTemplate
	where TTemplateContent : BindableObject
{
	/// <summary>Creates a template for <typeparamref name="TTemplateContent"/>.</summary>
	public DataTemplate() : base(typeof(TTemplateContent))
	{
	}
}