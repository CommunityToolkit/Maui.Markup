using System.Collections.Concurrent;

namespace CommunityToolkit.Maui.Markup.UnitTests.Base;

/// <summary>A view model that lives as long as the test run.</summary>
abstract class KeptAliveViewModel
{
	// .NET MAUI holds an inherited BindingContext weakly, and most tests keep only the label of a page.
	static readonly ConcurrentBag<KeptAliveViewModel> createdViewModels = [];

	protected KeptAliveViewModel() => createdViewModels.Add(this);
}
