using System.Linq.Expressions;
using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class ExpressionPathHelpersTests : BaseTestFixture
{
	const string invalidGetterMessage = "Invalid getter. The `getter` parameter must point to a property path in the ViewModel and cannot add additional logic";
	const string emptyHandlersMessage = "Invalid handlers. The `handlers` parameter must include at least one member path segment.";
	const string invalidMemberNamesMessage = "Invalid handlers. The `handlers` parameter cannot contain null/empty member names.";
	const string nullPartGetterMessage = "Invalid handlers. Each handler must include the function that returns the object raising PropertyChanged for its member name.";

	[Test]
	public void ConvertExpressionToFuncThrowsArgumentNullExceptionForNullExpression()
	{
		Assert.Throws<ArgumentNullException>(() => ExpressionPathHelpers.ConvertExpressionToFunc<TestViewModel, double>(null!));
	}

	[Test]
	public void ConvertExpressionToFuncReturnsAFuncThatReadsTheProperty()
	{
		// Arrange
		var viewModel = new TestViewModel
		{
			HeightRequest = 123.45
		};

		// Act
		var func = ExpressionPathHelpers.ConvertExpressionToFunc<TestViewModel, double>(static vm => vm.HeightRequest);

		// Assert
		Assert.That(func(viewModel), Is.EqualTo(123.45));
	}

	[Test]
	public void ConvertExpressionToFuncAcceptsOnlyReferenceTypeBindingContexts()
	{
		// Arrange
		var method = typeof(ExpressionPathHelpers).GetMethod(nameof(ExpressionPathHelpers.ConvertExpressionToFunc)) ?? throw new InvalidOperationException("Expected method");

		// Act
		var attributes = method.GetGenericArguments()[0].GenericParameterAttributes;

		// Assert
		// A delegate can't call a struct's get method, which takes `this` by reference.
		Assert.That(attributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint), Is.True);
	}

	[Test]
	public void ValidateHandlersThrowsArgumentNullExceptionForNullHandlers()
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => ExpressionPathHelpers.ValidateHandlers<TestViewModel>(null!));
	}

	[Test]
	public void ValidateHandlersThrowsInvalidOperationExceptionForEmptyHandlers()
	{
		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => ExpressionPathHelpers.ValidateHandlers<TestViewModel>([]));

		// Assert
		Assert.That(exception?.Message, Is.EqualTo(emptyHandlersMessage));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase(" ")]
	[TestCase("\t")]
	public void ValidateHandlersThrowsInvalidOperationExceptionForInvalidMemberNames(string? invalidMemberName)
	{
		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => ExpressionPathHelpers.ValidateHandlers<TestViewModel>(
		[
			(static vm => vm.Nested, nameof(TestViewModel.Nested)),
			(static vm => vm, invalidMemberName!)
		]));

		// Assert
		Assert.That(exception?.Message, Is.EqualTo(invalidMemberNamesMessage));
	}

	[Test]
	public void ValidateHandlersThrowsInvalidOperationExceptionForNullPartGetter()
	{
		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => ExpressionPathHelpers.ValidateHandlers<TestViewModel>(
		[
			(null!, nameof(TestViewModel.Nested))
		]));

		// Assert
		Assert.That(exception?.Message, Is.EqualTo(nullPartGetterMessage));
	}

	[Test]
	public void CastWithinMemberChainHandlerReturnsCastOwner()
	{
		// Arrange
		var viewModel = new TestViewModel();
		Expression<Func<TestViewModel, string>> getter = static vm => ((NestedViewModel)vm.NestedAsObject).Id;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw new InvalidOperationException("Expected handlers");

		// Assert
		Assert.That(handlers[1].Item1(viewModel), Is.SameAs(viewModel.NestedAsObject));
	}

	[Test]
	public void ValidateHandlersReturnsValidHandlersInOrder()
	{
		// Arrange
		(Func<TestViewModel, object?>, string)[] handlers =
		[
			(static vm => vm, nameof(TestViewModel.Nested)),
			(static vm => vm.Nested, nameof(NestedViewModel.Id))
		];

		// Act
		var validatedHandlers = ExpressionPathHelpers.ValidateHandlers(handlers);

		// Assert
		Assert.That(validatedHandlers, Is.SameAs(handlers));
	}

	[Test]
	public void GetHandlersOrNullReturnsNullForNullExpression()
	{
		// Act & Assert
		Assert.That(ExpressionPathHelpers.GetHandlersOrNull<TestViewModel, double>(null), Is.Null);
	}

	[Test]
	public void NestedPropertyGetterHandlersReturnEachMemberOwner()
	{
		// Arrange
		var viewModel = new TestViewModel();
		Expression<Func<TestViewModel, int>> getter = static vm => vm.Nested.Id.Length;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw new InvalidOperationException("Expected handlers");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(handlers.Select(static handler => handler.Item2), Is.EqualTo(new[] { nameof(TestViewModel.Nested), nameof(NestedViewModel.Id), nameof(string.Length) }));
			Assert.That(handlers[0].Item1(viewModel), Is.SameAs(viewModel));
			Assert.That(handlers[1].Item1(viewModel), Is.SameAs(viewModel.Nested));
			Assert.That(handlers[2].Item1(viewModel), Is.SameAs(viewModel.Nested.Id));
		});
	}

	[Test]
	public void NestedPropertyGetterHandlersReturnNullAfterNullMember()
	{
		// Arrange
		var viewModel = new TestViewModel { NullableNested = null };
		Expression<Func<TestViewModel, string>> getter = static vm => vm.NullableNested!.Id;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw new InvalidOperationException("Expected handlers");

		// Assert
		Assert.That(handlers[1].Item1(viewModel), Is.Null);
	}

	[Test]
	public void FieldGetterHandlersReturnFieldOwner()
	{
		// Arrange
		var viewModel = new TestViewModel();
		Expression<Func<TestViewModel, string>> getter = static vm => vm.NestedField.Id;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw new InvalidOperationException("Expected handlers");

		// Assert
		Assert.That(handlers[1].Item1(viewModel), Is.SameAs(viewModel.NestedField));
	}

	[Test]
	public void SimplePropertyGetterReturnsMemberPath()
	{
		Expression<Func<TestViewModel, double>> getter = static vm => vm.HeightRequest;

		Assert.That(GetHandlerPath(getter), Is.EqualTo(nameof(TestViewModel.HeightRequest)));
	}

	[Test]
	public void NestedPropertyGetterReturnsDottedMemberPath()
	{
		Expression<Func<TestViewModel, string>> getter = static vm => vm.Nested.Id;

		Assert.That(GetHandlerPath(getter), Is.EqualTo($"{nameof(TestViewModel.Nested)}.{nameof(NestedViewModel.Id)}"));
	}

	[Test]
	public void BoxingGetterUnwrapsConversionAndReturnsMemberPath()
	{
		Expression<Func<TestViewModel, object>> getter = static vm => vm.HeightRequest;

		Assert.That(GetHandlerPath(getter), Is.EqualTo(nameof(TestViewModel.HeightRequest)));
	}

	[Test]
	public void StackedConversionsGetterUnwrapsAllConversions()
	{
		Expression<Func<TestViewModel, object>> getter = static vm => (object)(double)vm.Count;

		Assert.That(GetHandlerPath(getter), Is.EqualTo(nameof(TestViewModel.Count)));
	}

	[Test]
	public void CheckedConversionGetterUnwrapsConversion()
	{
		var parameter = Expression.Parameter(typeof(TestViewModel), "vm");
		var heightRequestProperty = Expression.Property(parameter, nameof(TestViewModel.HeightRequest));
		var getter = Expression.Lambda<Func<TestViewModel, int>>(Expression.ConvertChecked(heightRequestProperty, typeof(int)), parameter);

		Assert.That(GetHandlerPath(getter), Is.EqualTo(nameof(TestViewModel.HeightRequest)));
	}

	[Test]
	public void CastWithinMemberChainUnwrapsConversion()
	{
		Expression<Func<TestViewModel, string>> getter = static vm => ((NestedViewModel)vm.NestedAsObject).Id;

		Assert.That(GetHandlerPath(getter), Is.EqualTo($"{nameof(TestViewModel.NestedAsObject)}.{nameof(NestedViewModel.Id)}"));
	}

	[Test]
	public void CapturedLocalVariableGetterReturnsNull()
	{
		var captured = new TestViewModel();
		Expression<Func<TestViewModel, double>> getter = _ => captured.HeightRequest;

		Assert.That(GetHandlerPath(getter), Is.Null);
	}

	[Test]
	public void CapturedLocalValueGetterReturnsNull()
	{
		var captured = new TestViewModel();
		Expression<Func<TestViewModel, TestViewModel>> getter = _ => captured;

		Assert.That(GetHandlerPath(getter), Is.Null);
	}

	[Test]
	public void StaticFieldGetterReturnsNull()
	{
		Expression<Func<TestViewModel, Color>> getter = static _ => Colors.Red;

		Assert.That(GetHandlerPath(getter), Is.Null);
	}

	[Test]
	public void StaticPropertyGetterReturnsNull()
	{
		Expression<Func<TestViewModel, string>> getter = static _ => Environment.NewLine;

		Assert.That(GetHandlerPath(getter), Is.Null);
	}

	[Test]
	public void NestedStaticMemberGetterReturnsNull()
	{
		Expression<Func<TestViewModel, int>> getter = static _ => Environment.NewLine.Length;

		Assert.That(GetHandlerPath(getter), Is.Null);
	}

	[Test]
	public void IdentityGetterReturnsNull()
	{
		// Arrange
		Expression<Func<TestViewModel, TestViewModel>> getter = static vm => vm;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);

		// Assert
		Assert.That(handlers, Is.Null);
	}

	[Test]
	public void IdentityGetterWithConversionReturnsNull()
	{
		// Arrange
		Expression<Func<TestViewModel, object>> getter = static vm => (object)vm;

		// Act
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);

		// Assert
		Assert.That(handlers, Is.Null);
	}

	[Test]
	public void ConstantLiteralGetterThrowsInvalidGetterException()
	{
		Expression<Func<TestViewModel, double>> getter = static _ => 12.0;

		var exception = Assert.Throws<InvalidOperationException>(() => GetHandlerPath(getter));

		Assert.That(exception?.Message, Is.EqualTo(invalidGetterMessage));
	}

	[Test]
	public void MethodCallGetterThrowsInvalidGetterException()
	{
		Expression<Func<TestViewModel, string?>> getter = static vm => vm.ToString();

		var exception = Assert.Throws<InvalidOperationException>(() => GetHandlerPath(getter));

		Assert.That(exception?.Message, Is.EqualTo(invalidGetterMessage));
	}

	[Test]
	public void NegationGetterThrowsInvalidGetterException()
	{
		Expression<Func<TestViewModel, double>> getter = static vm => -vm.HeightRequest;

		var exception = Assert.Throws<InvalidOperationException>(() => GetHandlerPath(getter));

		Assert.That(exception?.Message, Is.EqualTo(invalidGetterMessage));
	}

	[Test]
	public void BinaryExpressionGetterThrowsInvalidGetterException()
	{
		Expression<Func<TestViewModel, double>> getter = static vm => vm.HeightRequest + 1;

		var exception = Assert.Throws<InvalidOperationException>(() => GetHandlerPath(getter));

		Assert.That(exception?.Message, Is.EqualTo(invalidGetterMessage));
	}

	[Test]
	public void CreateInvalidGetterExceptionReturnsInvalidOperationExceptionWithContractMessage()
	{
		var exception = ExpressionPathHelpers.CreateInvalidGetterException();

		Assert.That(exception.Message, Is.EqualTo(invalidGetterMessage));
	}

	static string? GetHandlerPath<TSource>(Expression<Func<TestViewModel, TSource>> getter)
		=> ExpressionPathHelpers.GetHandlersOrNull(getter) is (Func<TestViewModel, object?>, string)[] handlers
			? string.Join(".", handlers.Select(static handler => handler.Item2))
			: null;

	sealed class TestViewModel
	{
		public readonly NestedViewModel NestedField = new();

		public double HeightRequest { get; set; }

		public NestedViewModel? NullableNested { get; set; } = new();

		public int Count { get; set; }

		public NestedViewModel Nested { get; } = new();

		public object NestedAsObject { get; } = new NestedViewModel();
	}

	sealed class NestedViewModel
	{
		public string Id { get; set; } = string.Empty;
	}
}