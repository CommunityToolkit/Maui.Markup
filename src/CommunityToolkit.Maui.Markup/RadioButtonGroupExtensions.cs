namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for the <see cref="RadioButtonGroup"/> of a layout.</summary>
public static partial class RadioButtonGroupExtensions
{
	/// <summary>Makes the radio buttons of a layout one group by setting <see cref="RadioButtonGroup.GroupNameProperty"/>.</summary>
	/// <remarks>
	/// Every <see cref="RadioButton"/> inside the layout joins the group, nested ones too, whether it is added before or after this call.
	/// A radio button that already has a different <see cref="RadioButton.GroupName"/> keeps it. Give each group a layout of its own, because .NET MAUI can mix up the selected values of two groups in one layout.
	/// Give each group on a page its own name too: radio buttons with the same group name uncheck each other, also when they are in different layouts.
	/// Set the name before <see cref="RadioButtonGroupSelectedValue{TLayout}(TLayout, object?)"/>, and before you add a radio button that is already checked, because a checked button that is already in the layout when the name is set doesn't update the selected value.
	/// Give every radio button in the group a <see cref="RadioButton.Value"/>.
	/// </remarks>
	/// <typeparam name="TLayout">The type of the <paramref name="layout"/>.</typeparam>
	/// <param name="layout">The layout that holds the radio buttons.</param>
	/// <param name="groupName">The name of the group, different from the other groups on the page, or <see langword="null"/> to remove the name from the layout and from the radio buttons that got it from the layout.</param>
	/// <returns>The same <paramref name="layout"/>.</returns>
	public static TLayout RadioButtonGroupName<TLayout>(this TLayout layout, string? groupName)
		where TLayout : BindableObject, Microsoft.Maui.ILayout
	{
		RadioButtonGroup.SetGroupName(layout, groupName);
		return layout;
	}

	/// <summary>Checks the radio button of a layout's group that has this value by setting <see cref="RadioButtonGroup.SelectedValueProperty"/>.</summary>
	/// <remarks>
	/// Set the group name first, with <see cref="RadioButtonGroupName{TLayout}(TLayout, string)"/>. Without a group name, the selected value doesn't follow what the user picks.
	/// Setting the name doesn't copy the value of a radio button that is already checked, so set the selected value here instead.
	/// For a two-way binding, use <c>.Bind(RadioButtonGroup.SelectedValueProperty, getter, setter)</c>.
	/// </remarks>
	/// <typeparam name="TLayout">The type of the <paramref name="layout"/>.</typeparam>
	/// <param name="layout">The layout that holds the radio buttons.</param>
	/// <param name="selectedValue">The <see cref="RadioButton.Value"/> of the radio button to check, or <see langword="null"/> to uncheck the checked one.</param>
	/// <returns>The same <paramref name="layout"/>.</returns>
	public static TLayout RadioButtonGroupSelectedValue<TLayout>(this TLayout layout, object? selectedValue)
		where TLayout : BindableObject, Microsoft.Maui.ILayout
	{
		RadioButtonGroup.SetSelectedValue(layout, selectedValue);
		return layout;
	}
}