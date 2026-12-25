using System.Linq.Expressions;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.Services;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Extension Methods for Element Gestures
/// </summary>
public static partial class TypedGesturesExtensions
{
	/// <summary>Add a <see cref="SwipeGestureRecognizer"/> and bind to its Command </summary>
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="direction">The swipe directions that run the command.</param>
	/// <param name="threshold">The distance a swipe has to travel to run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">The <c>getter</c> doesn't read a member of the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>).</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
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
	/// <remarks>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads, and a <c>parameterSetter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="direction">The swipe directions that run the command.</param>
	/// <param name="threshold">The distance a swipe has to travel to run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">The <c>getter</c> doesn't read a member of the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>), or a <c>parameterSetter</c> is given for a <c>parameterGetter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		ExpressionPathHelpers.ThrowIfIdentityGetterHasSetter(parameterGetter, parameterSetter);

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
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="direction">The swipe directions that run the command.</param>
	/// <param name="threshold">The distance a swipe has to travel to run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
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
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterHandlers">Like <c>handlers</c>, for <c>parameterGetter</c>.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="direction">The swipe directions that run the command.</param>
	/// <param name="threshold">The distance a swipe has to travel to run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null,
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
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="numberOfTapsRequired">The number of taps that run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">The <c>getter</c> doesn't read a member of the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>).</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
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
	/// <remarks>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads, and a <c>parameterSetter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="numberOfTapsRequired">The number of taps that run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">The <c>getter</c> doesn't read a member of the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>), or a <c>parameterSetter</c> is given for a <c>parameterGetter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
	{
		ExpressionPathHelpers.ThrowIfIdentityGetterHasSetter(parameterGetter, parameterSetter);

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
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="numberOfTapsRequired">The number of taps that run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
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
	/// <param name="gestureElement">The view that gets the gesture recognizer.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterHandlers">Like <c>handlers</c>, for <c>parameterGetter</c>.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="numberOfTapsRequired">The number of taps that run the command.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null,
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
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null)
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