using System.Reflection;
using System.Reflection.Metadata;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class RebuildOnHotReloadTests : BaseTestFixture
{
	[Test]
	public void EveryPageAndViewInAWindow_IsRebuiltOnce()
	{
		// Arrange
		var view = new RebuildableView();
		var titleBarView = new RebuildableView();
		var rootPage = new RebuildablePage { Content = new VerticalStackLayout { Children = { view } } };
		var pushedPage = new RebuildablePage();
		var modalPage = new RebuildablePage();
		var navigationPage = new NavigationPage(rootPage);
		var window = OpenWindow(navigationPage);
		window.TitleBar = new TitleBar { Content = titleBarView };
		navigationPage.Navigation.PushAsync(pushedPage, false);
		window.Navigation.PushModalAsync(modalPage, false);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(rootPage.BuildCount, Is.EqualTo(1), "root page");
			Assert.That(view.BuildCount, Is.EqualTo(1), "nested view");
			Assert.That(titleBarView.BuildCount, Is.EqualTo(1), "title bar view");
			Assert.That(pushedPage.BuildCount, Is.EqualTo(1), "pushed page");
			Assert.That(modalPage.BuildCount, Is.EqualTo(1), "modal page");
		});
	}

	[Test]
	public void ChildThatBuildReplaces_IsNotRebuilt_AndItsReplacementIsNotBuiltAgain()
	{
		// Arrange
		var oldChild = new RebuildableView();
		var newChild = new RebuildableView();
		var page = new RebuildablePage { Content = oldChild };
		page.OnBuild = () => page.Content = newChild;
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(oldChild.BuildCount, Is.Zero, "old child");
			Assert.That(newChild.BuildCount, Is.Zero, "new child");
		});
	}

	[Test]
	public void ChildThatBuildUsesAgain_IsRebuiltOnce()
	{
		// Arrange
		var child = new RebuildableView();
		var page = new RebuildablePage { Content = new Grid { Children = { child } } };
		page.OnBuild = () =>
		{
			((Grid)page.Content).Children.Clear();
			page.Content = new Grid { Children = { child } };
		};
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(child.BuildCount, Is.EqualTo(1));
	}

	[Test]
	public void PageThatWasClosedDuringTheEdit_IsRebuiltBeforeItAppearsAgain()
	{
		// Arrange
		var buildCountWhenAppearing = 0;
		var page = new RebuildablePage();
		page.Appearing += (_, _) => buildCountWhenAppearing = page.BuildCount;
		var window = OpenWindow(new ContentPage());
		window.Page = page;
		ApplyHotReload();
		window.Page = new ContentPage();
		ApplyHotReload();
		var buildCountWhileClosed = page.BuildCount;

		// Act
		window.Page = page;
		((IPageController)page).SendAppearing();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(buildCountWhileClosed, Is.EqualTo(1));
			Assert.That(page.BuildCount, Is.EqualTo(2));
			Assert.That(buildCountWhenAppearing, Is.EqualTo(2));
		});
	}

	[Test]
	public void PageCreatedAfterTheEdit_IsNotRebuilt()
	{
		// Arrange
		var window = OpenWindow(new ContentPage());
		ApplyHotReload();
		var page = new RebuildablePage();

		// Act
		window.Page = page;

		// Assert
		Assert.That(page.BuildCount, Is.Zero);
	}

	static Window OpenWindow(Page page)
	{
		var window = new Window(page);
		var application = Application.Current ?? throw new InvalidOperationException("The fixture creates the application");
		application.OpenWindow(window);
		return window;
	}

	// Finds and calls the handler the same way as .NET does
	static void ApplyHotReload(params Type[] types)
	{
		var handlerType = typeof(IRebuildOnHotReload).Assembly.GetCustomAttribute<MetadataUpdateHandlerAttribute>()?.HandlerType;
		var updateApplication = handlerType?.GetMethod("UpdateApplication", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public, [typeof(Type[])]);
		Assume.That(updateApplication, Is.Not.Null);
		updateApplication?.Invoke(null, [types]);
	}

	sealed class RebuildablePage : ContentPage, IRebuildOnHotReload
	{
		public Action OnBuild { get; set; } = static () => { };

		public int BuildCount { get; private set; }

		public void Build()
		{
			BuildCount++;
			OnBuild();
		}
	}

	sealed class RebuildableView : ContentView, IRebuildOnHotReload
	{
		public int BuildCount { get; private set; }

		public void Build() => BuildCount++;
	}
}
