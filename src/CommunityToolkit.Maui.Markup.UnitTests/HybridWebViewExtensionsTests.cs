using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class HybridWebViewExtensionsTests : BaseMarkupTestFixture<HybridWebView>
{
	[Test]
	public void DefaultFile_SetsTheProperty()
	{
		// Act & Assert
		TestPropertiesSet(hybridWebView => hybridWebView.DefaultFile("app.html"), (HybridWebView.DefaultFileProperty, "app.html"));
	}

	[Test]
	public void HybridRoot_SetsTheProperty()
	{
		// Act & Assert
		TestPropertiesSet(hybridWebView => hybridWebView.HybridRoot("web"), (HybridWebView.HybridRootProperty, "web"));
	}

	[Test]
	public void SupportDerivedFromHybridWebView_KeepsTheTypeThroughTheChain()
	{
		// Act
		DerivedHybridWebView hybridWebView = new DerivedHybridWebView()
			.DefaultFile("app.html")
			.HybridRoot("web");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(hybridWebView.DefaultFile, Is.EqualTo("app.html"));
			Assert.That(hybridWebView.HybridRoot, Is.EqualTo("web"));
		}
	}

	[Test]
	public void DefaultFile_Null_ThrowsAndKeepsTheValue()
	{
		// Arrange
		Bindable.DefaultFile("app.html");

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => Bindable.DefaultFile(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("defaultFile"));
			Assert.That(Bindable.DefaultFile, Is.EqualTo("app.html"));
		}
	}

	[Test]
	public void HybridRoot_Null_ThrowsAndKeepsTheValue()
	{
		// Arrange
		Bindable.HybridRoot("web");

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(() => Bindable.HybridRoot(null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("hybridRoot"));
			Assert.That(Bindable.HybridRoot, Is.EqualTo("web"));
		}
	}

	sealed class DerivedHybridWebView : HybridWebView;
}