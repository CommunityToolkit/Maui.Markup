#pragma warning disable MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Linq.Expressions;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using Microsoft.Maui.Controls.Xaml.Diagnostics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingGetterDelegateTests : BaseMarkupTestFixture
{
	const string mauiDiagnosticsSwitch = "Microsoft.Maui.RuntimeFeature.EnableMauiDiagnostics";

	[Test]
	public void VirtualGetterDispatchesToTheOverride()
	{
		// Arrange
		Expression<Func<VirtualViewModel, string>> getter = static vm => vm.Name;

		// Act
		var getName = ExpressionPathHelpers.ConvertExpressionToFunc(getter);

		// Assert
		AssertUsesGetMethod(getName);
		AssertSameAsCompiled(getter, getName, new VirtualViewModel(), "virtual");
		AssertSameAsCompiled(getter, getName, new OverridingViewModel(), "overridden");
	}

	[Test]
	public void OverriddenGetterReadThroughTheDerivedTypeDispatchesToTheFurtherOverride()
	{
		// Arrange
		Expression<Func<OverridingViewModel, string>> getter = static vm => vm.Name;

		// Act
		var getName = ExpressionPathHelpers.ConvertExpressionToFunc(getter);

		// Assert
		AssertUsesGetMethod(getName);
		AssertSameAsCompiled(getter, getName, new OverridingViewModel(), "overridden");
		AssertSameAsCompiled(getter, getName, new TwiceOverridingViewModel(), "overridden twice");
	}

	[Test]
	public void CovariantReturnOverrideDispatchesToTheFurtherOverride()
	{
		// Arrange
		Expression<Func<CovariantViewModel, string>> getter = static vm => vm.Value;

		// Act
		var getValue = ExpressionPathHelpers.ConvertExpressionToFunc(getter);

		// Assert
		AssertUsesGetMethod(getValue);
		AssertSameAsCompiled(getter, getValue, new CovariantViewModel(), "covariant");
		AssertSameAsCompiled(getter, getValue, new FurtherCovariantViewModel(), "further covariant");
	}

	[Test]
	public void InterfaceGetterDispatchesToTheImplementation()
	{
		// Arrange
		Expression<Func<INamed, string>> getter = static vm => vm.Name;
		Expression<Func<INamed, string>> defaultGetter = static vm => vm.Kind;

		// Act
		var getName = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var getKind = ExpressionPathHelpers.ConvertExpressionToFunc(defaultGetter);

		// Assert
		AssertUsesGetMethod(getName);
		AssertUsesGetMethod(getKind);
		AssertSameAsCompiled(getter, getName, new ImplicitlyNamed(), "implicit");
		AssertSameAsCompiled(getter, getName, new ExplicitlyNamed(), "explicit");
		AssertSameAsCompiled(getter, getName, new NamedStruct(), "struct");
		AssertSameAsCompiled(defaultGetter, getKind, new ImplicitlyNamed(), "default");
		AssertSameAsCompiled(defaultGetter, getKind, new ExplicitlyNamed(), "replaced");
	}

	[Test]
	public void AbstractGetterDispatchesToTheOverride()
	{
		// Arrange
		Expression<Func<AbstractViewModel, int>> getter = static vm => vm.Count;

		// Act
		var getCount = ExpressionPathHelpers.ConvertExpressionToFunc(getter);

		// Assert
		AssertUsesGetMethod(getCount);
		AssertSameAsCompiled(getter, getCount, new ConcreteViewModel(), 3);
	}

	[Test]
	public void InheritedGetterReadsTheBaseProperty()
	{
		// Arrange
		Expression<Func<InheritingViewModel, string>> getter = static vm => vm.Name;

		// Act
		var getName = ExpressionPathHelpers.ConvertExpressionToFunc(getter);

		// Assert
		AssertUsesGetMethod(getName);
		AssertSameAsCompiled(getter, getName, new InheritingViewModel(), "virtual");
	}

	[Test]
	public void HiddenGetterReadsThePropertyOfTheStaticType()
	{
		// Arrange
		Expression<Func<HidingViewModel, int>> hidingGetter = static vm => vm.Name;
		Expression<Func<VirtualViewModel, string>> hiddenGetter = static vm => vm.Name;

		// Act
		var getHiding = ExpressionPathHelpers.ConvertExpressionToFunc(hidingGetter);
		var getHidden = ExpressionPathHelpers.ConvertExpressionToFunc(hiddenGetter);

		// Assert
		AssertUsesGetMethod(getHiding);
		AssertUsesGetMethod(getHidden);
		AssertSameAsCompiled(hidingGetter, getHiding, new HidingViewModel(), 42);
		AssertSameAsCompiled(hiddenGetter, getHidden, new HidingViewModel(), "virtual");
	}

	[Test]
	public void GenericGettersReadTheClosedType()
	{
		// Arrange
		Expression<Func<GenericViewModel<int>, int>> valueGetter = static vm => vm.Value;
		Expression<Func<GenericViewModel<string>, string?>> referenceGetter = static vm => vm.Value;
		Expression<Func<IValue<DateTime>, DateTime>> interfaceGetter = static vm => vm.Value;

		// Act
		var getValue = ExpressionPathHelpers.ConvertExpressionToFunc(valueGetter);
		var getReference = ExpressionPathHelpers.ConvertExpressionToFunc(referenceGetter);
		var getThroughInterface = ExpressionPathHelpers.ConvertExpressionToFunc(interfaceGetter);

		// Assert
		AssertUsesGetMethod(getValue);
		AssertUsesGetMethod(getReference);
		AssertUsesGetMethod(getThroughInterface);
		AssertSameAsCompiled(valueGetter, getValue, new GenericViewModel<int> { Value = 7 }, 7);
		AssertSameAsCompiled(referenceGetter, getReference, new GenericViewModel<string> { Value = "seven" }, "seven");
		AssertSameAsCompiled(interfaceGetter, getThroughInterface, new GenericViewModel<DateTime> { Value = DateTime.UnixEpoch }, DateTime.UnixEpoch);
	}

	[Test]
	public void NonPublicGettersAreRead()
	{
		// Arrange
		Expression<Func<NonPublicViewModel, string>> internalGetter = static vm => vm.Internal;
		var privateGetter = NonPublicViewModel.PrivateGetter;
		var protectedGetter = NonPublicViewModel.ProtectedGetter;

		// Act
		var getInternal = ExpressionPathHelpers.ConvertExpressionToFunc(internalGetter);
		var getPrivate = ExpressionPathHelpers.ConvertExpressionToFunc(privateGetter);
		var getProtected = ExpressionPathHelpers.ConvertExpressionToFunc(protectedGetter);

		// Assert
		AssertUsesGetMethod(getInternal);
		AssertUsesGetMethod(getPrivate);
		AssertUsesGetMethod(getProtected);
		AssertSameAsCompiled(internalGetter, getInternal, new NonPublicViewModel(), "internal");
		AssertSameAsCompiled(privateGetter, getPrivate, new NonPublicViewModel(), "private");
		AssertSameAsCompiled(protectedGetter, getProtected, new NonPublicViewModel(), "protected");
	}

	[Test]
	public void GetterWithACastFallsBackToTheCompiledGetter()
	{
		// Arrange
		Expression<Func<CastViewModel, string>> resultCastGetter = static vm => (string)vm.Boxed;
		Expression<Func<CastViewModel, object>> boxingGetter = static vm => vm.Count;
		Expression<Func<CastViewModel, object>> upcastGetter = static vm => vm.Name;
		Expression<Func<object, string>> ownerCastGetter = static vm => ((CastViewModel)vm).Name;

		// Act
		var getCast = ExpressionPathHelpers.ConvertExpressionToFunc(resultCastGetter);
		var getBoxed = ExpressionPathHelpers.ConvertExpressionToFunc(boxingGetter);
		var getUpcast = ExpressionPathHelpers.ConvertExpressionToFunc(upcastGetter);
		var getThroughOwnerCast = ExpressionPathHelpers.ConvertExpressionToFunc(ownerCastGetter);

		// Assert
		AssertIsCompiled(getCast);
		AssertIsCompiled(getBoxed);
		AssertIsCompiled(getUpcast);
		AssertIsCompiled(getThroughOwnerCast);
		AssertSameAsCompiled(resultCastGetter, getCast, new CastViewModel(), "boxed");
		AssertSameAsCompiled(boxingGetter, getBoxed, new CastViewModel(), 5);
		AssertSameAsCompiled(upcastGetter, getUpcast, new CastViewModel(), "name");
		AssertSameAsCompiled(ownerCastGetter, getThroughOwnerCast, new CastViewModel(), "name");
	}

	[Test]
	public void GettersThatReadNoPropertyOfTheViewModelFallBackToTheCompiledGetter()
	{
		// Arrange
		Expression<Func<CastViewModel, string>> staticGetter = static _ => CastViewModel.Shared;
		Expression<Func<CastViewModel, string>> fieldGetter = static vm => vm.Field;
		Expression<Func<CastViewModel, int>> nestedGetter = static vm => vm.Name.Length;
		Expression<Func<CastViewModel, CastViewModel>> identityGetter = static vm => vm;

		// Act
		var getStatic = ExpressionPathHelpers.ConvertExpressionToFunc(staticGetter);
		var getField = ExpressionPathHelpers.ConvertExpressionToFunc(fieldGetter);
		var getNested = ExpressionPathHelpers.ConvertExpressionToFunc(nestedGetter);
		var getItself = ExpressionPathHelpers.ConvertExpressionToFunc(identityGetter);

		// Assert
		var viewModel = new CastViewModel();
		AssertIsCompiled(getStatic);
		AssertIsCompiled(getField);
		AssertIsCompiled(getNested);
		AssertIsCompiled(getItself);
		AssertSameAsCompiled(staticGetter, getStatic, viewModel, "shared");
		AssertSameAsCompiled(fieldGetter, getField, viewModel, "field");
		AssertSameAsCompiled(nestedGetter, getNested, viewModel, 4);
		AssertSameAsCompiled(identityGetter, getItself, viewModel, viewModel);
	}

	[TestCase(typeof(NullReferenceException))]
	[TestCase(typeof(KeyNotFoundException))]
	[TestCase(typeof(IndexOutOfRangeException))]
	[TestCase(typeof(ArgumentOutOfRangeException))]
	[TestCase(typeof(InvalidOperationException))]
	public void ThrowingGetterShowsAndReportsWhatTheCompiledGetterDoes(Type exceptionType)
	{
		// Arrange
		Expression<Func<ThrowingViewModel, string>> getter = static vm => vm.Name;
		var viewModel = new ThrowingViewModel(exceptionType);
		var failures = new List<string>();
		EventHandler<BindingBaseErrorEventArgs> recordFailure = (_, args) => failures.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, args.Message, args.MessageArgs));
		// .NET MAUI reports binding failures only when diagnostics are on.
		AppContext.SetSwitch(mauiDiagnosticsSwitch, true);
		BindingDiagnostics.BindingFailed += recordFailure;

		try
		{
			// Act
			var label = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, getter, converter: null, fallbackValue: "fallback");
			var failuresFromDelegate = failures.ToList();
			failures.Clear();
			var compiledLabel = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, getter.Compile(), [(static vm => vm, nameof(ThrowingViewModel.Name))], converter: null, fallbackValue: "fallback");

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(Assert.Throws(exceptionType, () => ExpressionPathHelpers.ConvertExpressionToFunc(getter)(viewModel))?.Message, Is.EqualTo("thrown by the getter"));
				Assert.That(label.Text, Is.EqualTo(compiledLabel.Text));
				Assert.That(label.Text, Is.EqualTo("fallback"));
				Assert.That(failuresFromDelegate, Is.EqualTo(failures));
				Assert.That(failuresFromDelegate, exceptionType == typeof(InvalidOperationException) ? Is.Not.Empty : Is.Empty);
			});
		}
		finally
		{
			BindingDiagnostics.BindingFailed -= recordFailure;
			AppContext.SetSwitch(mauiDiagnosticsSwitch, false);
		}
	}

	[Test]
	public void NullViewModelShowsWhatTheCompiledGetterDoes()
	{
		// Arrange
		Expression<Func<CastViewModel, string>> getter = static vm => vm.Constant;
		var label = new Label().Bind(Label.TextProperty, getter, converter: null, fallbackValue: "fallback", targetNullValue: "null");
		var compiledLabel = new Label().Bind(Label.TextProperty, getter.Compile(), [(static vm => vm, nameof(CastViewModel.Constant))], converter: null, fallbackValue: "fallback", targetNullValue: "null");

		// Assert
		Assert.That(label.Text, Is.EqualTo(compiledLabel.Text));

		// Act
		label.BindingContext = compiledLabel.BindingContext = new CastViewModel();

		// Assert
		Assert.That(label.Text, Is.EqualTo("constant").And.EqualTo(compiledLabel.Text));

		// Act
		label.BindingContext = compiledLabel.BindingContext = null;

		// Assert
		Assert.That(label.Text, Is.EqualTo("fallback").And.EqualTo(compiledLabel.Text));
	}

	[Test]
	public void BoundOneLevelGetterFollowsTheViewModelAndWritesBack()
	{
		// Arrange
		var viewModel = new OverridingViewModel();
		var label = new Label { BindingContext = viewModel }.BindTwoWay(Label.TextProperty, static (VirtualViewModel vm) => vm.Name);
		var entryViewModel = new GenericViewModel<string> { Value = "first" };
		var entry = new Entry { BindingContext = entryViewModel }.BindTwoWay(Entry.TextProperty, static (GenericViewModel<string> vm) => vm.Value);

		// Act
		entryViewModel.Value = "second";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.Text, Is.EqualTo("overridden"));
			Assert.That(entry.Text, Is.EqualTo("second"));
		});

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That(entryViewModel.Value, Is.EqualTo("typed"));
	}

	static void AssertSameAsCompiled<TViewModel, TValue>(Expression<Func<TViewModel, TValue>> getter, Func<TViewModel, TValue> getValue, TViewModel viewModel, TValue expected)
	{
		Assert.Multiple(() =>
		{
			Assert.That(getValue(viewModel), Is.EqualTo(expected));
			Assert.That(getter.Compile()(viewModel), Is.EqualTo(expected));
		});
	}

	static void AssertUsesGetMethod(Delegate getValue)
		=> Assert.That(getValue.Method.Name, Does.Contain("get_"));

	static void AssertIsCompiled(Delegate getValue)
		=> Assert.That(getValue.Method.Name, Does.Not.Contain("get_"));

	class VirtualViewModel
	{
		public virtual string Name => "virtual";
	}

	class OverridingViewModel : VirtualViewModel
	{
		public override string Name => "overridden";
	}

	sealed class TwiceOverridingViewModel : OverridingViewModel
	{
		public override string Name => "overridden twice";
	}

	sealed class InheritingViewModel : VirtualViewModel;

	sealed class HidingViewModel : VirtualViewModel
	{
		public new int Name { get; } = 42;
	}

	class ObjectValueViewModel
	{
		public virtual object Value => "object";
	}

	class CovariantViewModel : ObjectValueViewModel
	{
		public override string Value => "covariant";
	}

	sealed class FurtherCovariantViewModel : CovariantViewModel
	{
		public override string Value => "further covariant";
	}

	interface INamed
	{
		string Name { get; }
		string Kind => "default";
	}

	sealed class ImplicitlyNamed : INamed
	{
		public string Name => "implicit";
	}

	sealed class ExplicitlyNamed : INamed
	{
		string INamed.Name => "explicit";
		string INamed.Kind => "replaced";
	}

	readonly struct NamedStruct : INamed
	{
		public string Name => "struct";
	}

	abstract class AbstractViewModel
	{
		public abstract int Count { get; }
	}

	sealed class ConcreteViewModel : AbstractViewModel
	{
		public override int Count => 3;
	}

	interface IValue<out T>
	{
		T? Value { get; }
	}

	sealed class GenericViewModel<T> : IValue<T>, INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public T? Value
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
			}
		}
	}

	class NonPublicViewModel
	{
		public static Expression<Func<NonPublicViewModel, string>> PrivateGetter => static vm => vm.Private;
		public static Expression<Func<NonPublicViewModel, string>> ProtectedGetter => static vm => vm.Protected;

		internal string Internal { get; } = "internal";
		protected string Protected { get; } = "protected";
		string Private { get; } = "private";
	}

	sealed class CastViewModel
	{
		public readonly string Field = "field";

		public static string Shared => "shared";

		public object Boxed { get; } = "boxed";
		public int Count { get; } = 5;
		public string Name { get; } = "name";

#pragma warning disable CA1822 // An instance getter that never touches `this` is what the null view model test needs
		public string Constant => "constant";
#pragma warning restore CA1822
	}

	sealed class ThrowingViewModel(Type exceptionType)
	{
		public string Name => throw CreateException();

		Exception CreateException()
		{
			if (exceptionType == typeof(ArgumentOutOfRangeException))
			{
				return new ArgumentOutOfRangeException(null, "thrown by the getter");
			}

			return (Exception)Activator.CreateInstance(exceptionType, "thrown by the getter")!;
		}
	}
}