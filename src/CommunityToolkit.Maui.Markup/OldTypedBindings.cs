using System.ComponentModel;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.SourceGenerators;

namespace CommunityToolkit.Maui.Markup;

// 22 signatures of 9.0.0, so apps built for it keep running and a getter without a parameter type keeps compiling.
// 8 more take calls that 9.0.0 compiles and the 22 can't, because their source is required:
// 6 without a source parameter give an untyped parameterGetter its type when the call passes only a parameterSource,
// and 2 without a converterParameter take the calls that leave it out.
// The lower priority hands every other call to the method whose source is a BindingSource.
// The 2 without a converterParameter are lower still, so a call that 9.0.0 compiles keeps passing it a string such as "{0}".
// F# doesn't apply the priority, so source has no default value: F# calls that leave it out would be ambiguous.
// F# also can't import a method that has an optional parameter of a generic type without a default value (FS1110), and a TParam? before
// a required source can't have one, so converterParameter is required where it exists.
public static partial class TypedBindingExtensions
{
	const string obsoletionUrlFormat = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{0}";

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		TCommandBindingContext? source)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			mode: mode,
			source: source);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			stringFormat: stringFormat,
			source: source);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TSource>? convertBack,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] IValueConverter? converter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			converter: converter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] IValueConverter? converter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			converter: converter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TParam?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TParam?, TSource>? convertBack,
		TParam? converterParameter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: converterParameter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-2)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TParam?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TParam?, TSource>? convertBack,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: default,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] IValueConverter? converter,
		TParam? converterParameter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			setter: setter,
			mode: mode,
			converter: converter,
			converterParameter: converterParameter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		TCommandBindingContext? source)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			source: source);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		TParameterBindingContext? parameterSource = default,
		BindingMode parameterBindingMode = BindingMode.Default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterSource: parameterSource,
			parameterBindingMode: parameterBindingMode);

	/// <summary>Use <c>BindCommand</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional, DefaultParameterValue(null)] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		TParameterBindingContext? parameterSource,
		BindingMode parameterBindingMode = BindingMode.Default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
		=> BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			bindable: bindable,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterSource: parameterSource,
			parameterBindingMode: parameterBindingMode);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			stringFormat: stringFormat,
			source: source);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TSource>? convertBack,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TParam?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TParam?, TSource>? convertBack,
		TParam? converterParameter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: converterParameter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-2)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] Func<TSource?, TParam?, TDest>? convert,
		[Optional, DefaultParameterValue(null)] Func<TDest?, TParam?, TSource>? convertBack,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			convert: convert,
			convertBack: convertBack,
			converterParameter: default,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

	/// <summary>Use <c>Bind</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TBindingContext, TSource?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode mode,
		[Optional, DefaultParameterValue(null)] IValueConverter? converter,
		TParam? converterParameter,
		[Optional, DefaultParameterValue(null)] string? stringFormat,
		TBindingContext? source,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
			bindable: bindable,
			targetProperty: targetProperty,
			getter: getter,
			handlers: handlers,
			setter: setter,
			mode: mode,
			converter: converter,
			converterParameter: converterParameter,
			stringFormat: stringFormat,
			source: source,
			targetNullValue: targetNullValue,
			fallbackValue: fallbackValue);

}

public static partial class TypedGesturesExtensions
{
	const string obsoletionUrlFormat = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/obsoletions#{0}";

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			mode: mode,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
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
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			mode: mode,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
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
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindSwipeGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional, DefaultParameterValue(null)] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		SwipeDirection? direction = null,
		uint? threshold = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindSwipeGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			direction: direction,
			threshold: threshold);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			mode: mode,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
		BindingMode mode = BindingMode.Default,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			mode: mode,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		TCommandBindingContext? source,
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
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			source: source,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);

	/// <summary>Use <c>BindTapGesture</c> with a typed getter parameter, such as <c>static (MyViewModel vm) =&gt; vm.Name</c>. This method only keeps apps built for earlier releases working.</summary>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[Obsolete("Give the getter's parameter a type: static (MyViewModel vm) => vm.Name. This method will be removed in the .NET 12 release.", DiagnosticId = MarkupDiagnosticIds.UntypedBindingGetter, UrlFormat = obsoletionUrlFormat)]
	[OverloadResolutionPriority(-1)]
	public static TGestureElement BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TGestureElement gestureElement,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		[Optional, DefaultParameterValue(null)] Action<TCommandBindingContext, ICommand?>? setter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode commandBindingMode,
		[Optional, DefaultParameterValue(null)] Func<TParameterBindingContext, TParameterSource>? parameterGetter,
		[Optional, DefaultParameterValue(null)] (Func<TParameterBindingContext, object?>, string)[]? parameterHandlers,
		[Optional, DefaultParameterValue(null)] Action<TParameterBindingContext, TParameterSource?>? parameterSetter,
		[Optional, DefaultParameterValue(BindingMode.Default)] BindingMode parameterBindingMode,
		TParameterBindingContext? parameterSource,
		int? numberOfTapsRequired = null)
		where TGestureElement : BindableObject, IGestureRecognizers
		where TCommandBindingContext : class
		where TParameterBindingContext : class
		=> BindTapGesture<TGestureElement, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
			gestureElement: gestureElement,
			getter: getter,
			handlers: handlers,
			setter: setter,
			commandBindingMode: commandBindingMode,
			parameterGetter: parameterGetter,
			parameterHandlers: parameterHandlers,
			parameterSetter: parameterSetter,
			parameterBindingMode: parameterBindingMode,
			parameterSource: parameterSource,
			numberOfTapsRequired: numberOfTapsRequired);
}