using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

/// <summary>A <see cref="DataTemplateSelector"/> for a list with several kinds of rows. The first case that matches an item gives its template, and <c>Default</c> gives the template of every other item.</summary>
/// <remarks>Add all cases before you give the selector to a list.
/// The list chooses a template when it creates or reuses a row, not when a property of the item changes. For a value that changes, bind inside one template.
/// To choose with one function, which can also get the control that shows the item, use <see cref="FuncDataTemplateSelector{TItem}"/>.</remarks>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <example>
/// <code>
/// new CollectionView()
///     .ItemTemplate(new TemplateSelector&lt;ChatMessage&gt;()
///         .Case&lt;UserMessage&gt;(() => new UserBubble())
///         .When(static message => message.IsSystem, () => new SystemBubble())
///         .Default(() => new AssistantBubble()));
/// </code>
/// </example>
public sealed class TemplateSelector<TItem> : DataTemplateSelector
{
	readonly List<(Func<object?, bool> IsMatch, DataTemplate Template)> cases = [];
	DataTemplate? defaultTemplate;

	/// <summary>Uses <paramref name="template"/> for items of type <typeparamref name="TDerived"/>.</summary>
	/// <typeparam name="TDerived">The type of the items.</typeparam>
	/// <param name="template">The template for these items.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="template"/> is <see langword="null"/>.</exception>
	public TemplateSelector<TItem> Case<TDerived>(DataTemplate template) where TDerived : TItem =>
		AddCase(static item => item is TDerived, template);

	/// <summary>Uses a template that creates its view with <paramref name="loadTemplate"/> for items of type <typeparamref name="TDerived"/>.</summary>
	/// <typeparam name="TDerived">The type of the items.</typeparam>
	/// <param name="loadTemplate">Creates a new <see cref="View"/> for a row.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="loadTemplate"/> is <see langword="null"/>.</exception>
	[OverloadResolutionPriority(-1)]
	public TemplateSelector<TItem> Case<TDerived>(Func<object> loadTemplate) where TDerived : TItem =>
		Case<TDerived>(new DataTemplate(loadTemplate));

	/// <summary>Uses <paramref name="template"/> for items that <paramref name="isMatch"/> returns <see langword="true"/> for.</summary>
	/// <param name="isMatch">Tells whether an item uses this template.</param>
	/// <param name="template">The template for these items.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <remarks>A <see langword="null"/> item never reaches <paramref name="isMatch"/>: it gets the template of <c>Default</c>.</remarks>
	/// <exception cref="ArgumentNullException"><paramref name="isMatch"/> or <paramref name="template"/> is <see langword="null"/>.</exception>
	public TemplateSelector<TItem> When(Func<TItem, bool> isMatch, DataTemplate template)
	{
		ArgumentNullException.ThrowIfNull(isMatch);
		return AddCase(item => item is TItem typedItem && isMatch(typedItem), template);
	}

	/// <summary>Uses a template that creates its view with <paramref name="loadTemplate"/> for items that <paramref name="isMatch"/> returns <see langword="true"/> for.</summary>
	/// <param name="isMatch">Tells whether an item uses this template.</param>
	/// <param name="loadTemplate">Creates a new <see cref="View"/> for a row.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <remarks>A <see langword="null"/> item never reaches <paramref name="isMatch"/>: it gets the template of <c>Default</c>.</remarks>
	/// <exception cref="ArgumentNullException"><paramref name="isMatch"/> or <paramref name="loadTemplate"/> is <see langword="null"/>.</exception>
	[OverloadResolutionPriority(-1)]
	public TemplateSelector<TItem> When(Func<TItem, bool> isMatch, Func<object> loadTemplate) =>
		When(isMatch, new DataTemplate(loadTemplate));

	/// <summary>Uses <paramref name="template"/> for every item that no case matches, wherever this call is in the chain. A second call replaces the first.</summary>
	/// <param name="template">The template for these items.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="template"/> is <see langword="null"/>.</exception>
	public TemplateSelector<TItem> Default(DataTemplate template)
	{
		ArgumentNullException.ThrowIfNull(template);
		defaultTemplate = template;
		return this;
	}

	/// <summary>Uses a template that creates its view with <paramref name="loadTemplate"/> for every item that no case matches, wherever this call is in the chain. A second call replaces the first.</summary>
	/// <param name="loadTemplate">Creates a new <see cref="View"/> for a row.</param>
	/// <returns>The same selector, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="loadTemplate"/> is <see langword="null"/>.</exception>
	[OverloadResolutionPriority(-1)]
	public TemplateSelector<TItem> Default(Func<object> loadTemplate) => Default(new DataTemplate(loadTemplate));

	/// <inheritdoc/>
	/// <exception cref="InvalidOperationException">No case matches the item, and the selector has no default.</exception>
	protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
	{
		foreach (var (isMatch, template) in cases)
		{
			if (isMatch(item))
			{
				return template;
			}
		}

		return defaultTemplate
			?? throw new InvalidOperationException($"No case of TemplateSelector<{typeof(TItem)}> matches an item of type {item?.GetType().ToString() ?? "null"}. Add a Case or When for it, or a Default.");
	}

	TemplateSelector<TItem> AddCase(Func<object?, bool> isMatch, DataTemplate template)
	{
		ArgumentNullException.ThrowIfNull(template);
		cases.Add((isMatch, template));
		return this;
	}
}