using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Only generated code implements this interface. Use <see cref="RebuildOnHotReloadAttribute"/> instead</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable IDE1006 // The underscores mark it as not for app code, so it doesn't start with I
public interface __IRebuildOnHotReload
#pragma warning restore IDE1006
{
	/// <summary>Sets <c>Content</c> again. A page whose <c>OnAppearing</c> uses none of its views ignores both parameters</summary>
	/// <param name="shouldRunOnDisappearing">Whether <c>OnDisappearing</c> runs first</param>
	/// <param name="shouldRunOnAppearing">Whether <c>OnAppearing</c> runs afterwards</param>
	void __RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing);
}