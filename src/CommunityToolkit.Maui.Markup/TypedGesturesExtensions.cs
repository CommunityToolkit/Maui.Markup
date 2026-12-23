using System.Linq.Expressions;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.Services;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Element Gestures
/// </summary>
public static class TypedGesturesExtensions
{
	/// <summary>Add a <see cref="SwipeGestureRecognizer"/> and bind to its Command </summary>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
	{
		return BindSwipeGesture<TGestureElement, TCommandBindingContext, object, object?>(
			gestureElement,
			getter,
			setter,
			source,
			mode,
			direction: direction,
			threshold: threshold);
	}

	/// <summary>Add a <see cref="SwipeGestureRecognizer"/> and bind to its Command and (optionally) CommandParameter properties</summary>
	/// <remarks>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads. A <c>parameterSetter</c>, or a <c>parameterBindingMode</c> of <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/>, throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		ExpressionPathHelpers.ThrowIfIdentityGetterWritesBack(parameterGetter, parameterSetter, parameterBindingMode);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var parameterGetterFunc = parameterGetter switch
		{
			null => null,
			_ => ExpressionPathHelpers.ConvertExpressionToFunc(parameterGetter)
		};

		var parameterGetterHandlers = ExpressionPathHelpers.GetHandlersOrNull(parameterGetter);

		return BindSwipeGesture(
			gestureElement,
			getterFunc,
			ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw ExpressionPathHelpers.CreateInvalidGetterException(),
			setter,
			source,
			commandBindingMode,
			parameterGetterFunc,
			parameterGetterHandlers,
			parameterSetter,
			parameterBindingMode,
			parameterSource,
			direction,
			threshold);
	}

	/// <summary>Add a <see cref="SwipeGestureRecognizer"/> and bind to its Command</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
	{
		return gestureElement.BindSwipeGesture<TGestureElement, TCommandBindingContext, object, object?>(
			getter,
			handlers,
			setter,
			source,
			mode,
			direction: direction,
			threshold: threshold);
	}

	/// <summary>Add a <see cref="SwipeGestureRecognizer"/> and bind to its Command and (optionally) CommandParameter properties</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>. The same applies to <c>parameterHandlers</c>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		var clickGesture = gestureElement.BindGesture<SwipeGestureRecognizer, TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			getter,
			handlers,
			setter,
			source,
			commandBindingMode,
			parameterGetter,
			parameterHandlers,
			parameterSetter,
			parameterBindingMode,
			parameterSource);

		return gestureElement.ConfigureSwipeGesture(clickGesture, direction, threshold);
	}

	/// <summary>Adds a <see cref="TapGestureRecognizer"/> and bind its Command</summary>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
	{

		return BindTapGesture<TGestureElement, TCommandBindingContext, object, object?>(
			gestureElement,
			getter,
			setter,
			source,
			mode,
			numberOfTapsRequired: numberOfTapsRequired);
	}

	/// <summary>Adds a <see cref="TapGestureRecognizer"/> and bind its Command and (optionally) CommandParameter properties</summary>
	/// <remarks>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads. A <c>parameterSetter</c>, or a <c>parameterBindingMode</c> of <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/>, throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		ExpressionPathHelpers.ThrowIfIdentityGetterWritesBack(parameterGetter, parameterSetter, parameterBindingMode);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var parameterGetterFunc = parameterGetter switch
		{
			null => null,
			_ => ExpressionPathHelpers.ConvertExpressionToFunc(parameterGetter)
		};

		var parameterGetterHandlers = ExpressionPathHelpers.GetHandlersOrNull(parameterGetter);

		return BindTapGesture(
			gestureElement,
			getterFunc,
			ExpressionPathHelpers.GetHandlersOrNull(getter) ?? throw ExpressionPathHelpers.CreateInvalidGetterException(),
			setter,
			source,
			commandBindingMode,
			parameterGetterFunc,
			parameterGetterHandlers,
			parameterSetter,
			parameterBindingMode,
			parameterSource,
			numberOfTapsRequired);
	}

	/// <summary>Adds a <see cref="TapGestureRecognizer"/> and bind its Command </summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
	{
		return gestureElement.BindTapGesture<TGestureElement, TCommandBindingContext, object, object?>(
			getter,
			handlers,
			setter,
			source,
			mode,
			numberOfTapsRequired: numberOfTapsRequired);
	}

	/// <summary>Adds a <see cref="TapGestureRecognizer"/> and bind its Command and (optionally) CommandParameter properties</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>. The same applies to <c>parameterHandlers</c>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		var tapGesture = gestureElement.BindGesture<TapGestureRecognizer, TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			getter,
			handlers,
			setter,
			source,
			commandBindingMode,
			parameterGetter,
			parameterHandlers,
			parameterSetter,
			parameterBindingMode,
			parameterSource);

		return gestureElement.ConfigureTapGesture(tapGesture, numberOfTapsRequired);
	}

	static TGestureRecognizer BindGesture<TGestureRecognizer, TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default)
		where TGestureElement : IGestureRecognizers
		where TGestureRecognizer : BindableObject, IGestureRecognizer, new()
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		var gestureRecognizer = new TGestureRecognizer().BindCommand(getter,
			handlers,
			setter,
			source,
			commandBindingMode,
			parameterGetter,
			parameterHandlers,
			parameterSetter,
			parameterSource,
			parameterBindingMode);
		gestureElement.GestureRecognizers.Add(gestureRecognizer);

		return gestureRecognizer;
	}
}