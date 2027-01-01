using System.Text.RegularExpressions;
using CommunityToolkit.Maui.Markup.Analyzers;
using Microsoft.CodeAnalysis.Testing;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

static class TestSources
{
	public const string Models =
		/* language=C#-test */
		//lang=csharp
		"""

		public class PersonViewModel
		{
			public string Name { get; set; } = string.Empty;
			public System.Windows.Input.ICommand? SaveCommand { get; set; }
			public System.Collections.ObjectModel.ObservableCollection<StoryModel> Stories { get; } = [];
			public System.Collections.Generic.List<StoryGroup> Groups { get; } = [];
			public HeaderInfo Header { get; set; } = new();
			public Address Address { get; } = new();
			public StoryModel? Selected { get; set; }
		}

		public class CompanyViewModel
		{
			public string Name { get; set; } = string.Empty;
			public decimal Revenue { get; set; }
			public System.Windows.Input.ICommand? SaveCommand { get; set; }
			public System.Collections.ObjectModel.ObservableCollection<CommentModel> Comments { get; } = [];
		}

		public class Address
		{
			public string Street { get; set; } = string.Empty;
		}

		public class HeaderInfo
		{
			public string Text { get; set; } = string.Empty;
		}

		public class ViewModelBase
		{
			public string Name { get; set; } = string.Empty;
		}

		public class DerivedViewModel : ViewModelBase
		{
		}

		public class EmployeeViewModel : PersonViewModel
		{
		}

		public interface INamed
		{
			string Name { get; }
		}

		public sealed class SealedPersonViewModel
		{
			public string Name { get; set; } = string.Empty;
		}

		public class StoryModel
		{
			public string Title { get; set; } = string.Empty;
		}

		public class CommentModel
		{
			public string Title { get; set; } = string.Empty;
			public string Text { get; set; } = string.Empty;
		}

		public class StoryGroup : System.Collections.Generic.List<StoryModel>
		{
			public string Title { get; set; } = string.Empty;
		}
		""";

	const string usings =
		"""
		#nullable enable
		using System;
		using System.Collections;
		using System.Collections.Generic;
		using System.Linq;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		namespace Sample;

		""";

	public static string CreateSource(string code) => usings + code + Models;

	/// <summary>Another file of the same project: <see cref="CreateSource"/> already declares the models.</summary>
	public static string CreateOtherSource(string code) => usings + code;

	public static string RemoveMarkers(string source)
		=> Regex.Replace(source, @"\{\|#\d+:|\|\}", string.Empty);

	public static string AdviseAncestorBindingContext(string getterType) => $"Relative.AncestorBindingContext<{getterType}>()";

	public static DiagnosticResult CreateExpectedDiagnostic(string getterType, string bindingContextType, string origin, string method = "Bind getter", string sourceParameterName = "source")
		=> Diagnostic().WithLocation(0).WithLocation(1).WithArguments(method, getterType, bindingContextType, origin, sourceParameterName, AdviseAncestorBindingContext(getterType));
}