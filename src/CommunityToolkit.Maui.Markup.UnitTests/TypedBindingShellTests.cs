using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class TypedBindingShellTests : BaseMarkupTestFixture
{
	[Test]
	public void Bind_ShellSettersOfPage_GetPageContext([Values] bool isBindingContextSetFirst)
	{
		// Arrange
		var searchHandler = new SearchHandler().Bind(SearchHandler.QueryProperty, static (PersonViewModel vm) => vm.Name, mode: BindingMode.OneWay);
		var backButtonBehavior = new BackButtonBehavior().Bind(BackButtonBehavior.TextOverrideProperty, static (PersonViewModel vm) => vm.Name);
		var titleView = new Label().Bind(Label.TextProperty, static (PersonViewModel vm) => vm.Name);
		var page = new ContentPage();

		// Act
		if (isBindingContextSetFirst)
		{
			page.BindingContext = new PersonViewModel();
		}

		page.ShellSearchHandler(searchHandler).ShellBackButtonBehavior(backButtonBehavior).ShellTitleView(titleView);

		if (!isBindingContextSetFirst)
		{
			page.BindingContext = new PersonViewModel();
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(searchHandler.Query, Is.EqualTo("Ada"));
			Assert.That(backButtonBehavior.TextOverride, Is.EqualTo("Ada"));
			Assert.That(titleView.Text, Is.EqualTo("Ada"));
		}
	}

	[Test]
	public void Bind_TitleViewForAnotherViewModel_ThrowsInvalidOperationException()
	{
		// Arrange
		var page = new ContentPage { BindingContext = new PersonViewModel() };
		var titleView = new Label().Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => page.ShellTitleView(titleView));
	}

	[Test]
	public void Bind_SearchHandlerAndBackButtonBehaviorForAnotherViewModel_LeaveThePropertyUnset()
	{
		// Arrange
		var page = new ContentPage { BindingContext = new PersonViewModel() };
		var searchHandler = new SearchHandler().Bind(SearchHandler.QueryProperty, static (CompanyViewModel vm) => vm.Name, mode: BindingMode.OneWay);
		var backButtonBehavior = new BackButtonBehavior().Bind(BackButtonBehavior.TextOverrideProperty, static (CompanyViewModel vm) => vm.Name);

		// Act
		page.ShellSearchHandler(searchHandler).ShellBackButtonBehavior(backButtonBehavior);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(searchHandler.Query, Is.Null);
			Assert.That(backButtonBehavior.TextOverride, Is.Null);
		}
	}

	sealed class PersonViewModel
	{
		public string Name { get; } = "Ada";
	}

	sealed class CompanyViewModel
	{
		public string Name { get; } = "Contoso";
	}
}