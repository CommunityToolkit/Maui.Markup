using System.Linq.Expressions;

namespace CommunityToolkit.Maui.Markup;

static class ExpressionPathHelpers
{
	public static Func<TBindingContext, TSource> ConvertExpressionToFunc<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> expression)
	{
		ArgumentNullException.ThrowIfNull(expression);

		return expression.Compile();
	}

	public static (Func<TBindingContext, object?>, string)[] ValidateHandlers<TBindingContext>((Func<TBindingContext, object?>, string)[] handlers)
	{
		ArgumentNullException.ThrowIfNull(handlers);

		if (handlers.Length is 0)
		{
			throw new InvalidOperationException("Invalid handlers. The `handlers` parameter must include at least one member path segment.");
		}

		if (handlers.Any(static handler => string.IsNullOrWhiteSpace(handler.Item2)))
		{
			throw new InvalidOperationException("Invalid handlers. The `handlers` parameter cannot contain null/empty member names.");
		}

		if (handlers.Any(static handler => handler.Item1 is null))
		{
			throw new InvalidOperationException("Invalid handlers. Each handler must include the function that returns the object raising PropertyChanged for its member name.");
		}

		return handlers;
	}

	public static (Func<TBindingContext, object?>, string)[]? GetHandlersOrNullForCapturedValue<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? expression)
	{
		if (expression is null)
		{
			return null;
		}

		var members = new Stack<MemberExpression>();
		var currentExpression = UnwrapConvertExpression(expression.Body);

		while (currentExpression is MemberExpression memberExpression)
		{
			members.Push(memberExpression);
			currentExpression = UnwrapConvertExpression(memberExpression.Expression);
		}

		return currentExpression switch
		{
			ParameterExpression parameterExpression when members.Count > 0 => CreateHandlers<TBindingContext>(parameterExpression, members),
			// A getter rooted in a captured variable or a static member doesn't read the binding context, so it has no handlers and no member to write back to.
			ConstantExpression when members.Count > 0 => null,
			null when members.Count > 0 => null,
			// An identity getter returns the binding context itself, which MAUI already watches, so it has no handlers either.
			ParameterExpression => null,
			_ => throw CreateInvalidGetterException()
		};
	}

	public static void ThrowIfIdentityGetterWritesBack<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? getter, Action<TBindingContext, TSource?>? setter, BindingMode mode)
	{
		if (getter is null || UnwrapConvertExpression(getter.Body) is not ParameterExpression)
		{
			return;
		}

		if (setter is not null || mode is BindingMode.TwoWay or BindingMode.OneWayToSource)
		{
			throw new InvalidOperationException("Invalid getter. A `getter` that returns the binding context itself has no member to write back to. Remove the setter and use a binding mode that only reads, such as `BindingMode.OneWay`");
		}
	}

	// An expression getter can't use ?., so without this check a null owner throws a NullReferenceException that MAUI catches on every apply.
	public static Func<TBindingContext, bool>? CreateHasEveryNestedOwner<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> getter, (Func<TBindingContext, object?>, string)[]? handlers)
	{
		if (handlers is null)
		{
			return null;
		}

		// HasValue of a null Nullable<T> is false, so its owner may be null.
		var handlersWithRequiredOwner = IsNullableHasValue(getter.Body) ? handlers[..^1] : handlers;
		if (handlersWithRequiredOwner.Length < 2)
		{
			return null;
		}

		var nestedOwnerGetters = handlersWithRequiredOwner[1..].Select(static handler => handler.Item1).ToArray();
		return bindingContext =>
		{
			foreach (var getNestedOwner in nestedOwnerGetters)
			{
				if (getNestedOwner(bindingContext) is null)
				{
					return false;
				}
			}

			return true;
		};
	}

	public static InvalidOperationException CreateInvalidGetterException()
		=> new("Invalid getter. The `getter` parameter must point to a property path in the ViewModel and cannot add additional logic");

	static (Func<TBindingContext, object?>, string)[] CreateHandlers<TBindingContext>(ParameterExpression parameterExpression, Stack<MemberExpression> membersFromRoot)
	{
		var handlers = new (Func<TBindingContext, object?>, string)[membersFromRoot.Count];
		var index = 0;

		foreach (var memberExpression in membersFromRoot)
		{
			var ownerExpression = UnwrapConvertExpression(memberExpression.Expression) ?? throw CreateInvalidGetterException();

			handlers[index++] = ownerExpression == parameterExpression
				? (static bindingContext => bindingContext, memberExpression.Member.Name)
				: (CompileOwnerGetter<TBindingContext>(ownerExpression, parameterExpression), memberExpression.Member.Name);
		}

		return handlers;
	}

	// TypedBinding reads the owners in order and stops at the first null one,
	// so a nested owner getter only runs after every owner before it returned an object.
	static Func<TBindingContext, object?> CompileOwnerGetter<TBindingContext>(Expression ownerExpression, ParameterExpression parameterExpression)
		=> Expression.Lambda<Func<TBindingContext, object?>>(Expression.Convert(ownerExpression, typeof(object)), parameterExpression).Compile(preferInterpretation: true);

	static bool IsNullableHasValue(Expression getterBody)
		=> UnwrapConvertExpression(getterBody) is MemberExpression { Member.Name: nameof(Nullable<int>.HasValue), Expression: Expression owner }
			&& Nullable.GetUnderlyingType(owner.Type) is not null;

	static Expression? UnwrapConvertExpression(Expression? expression)
	{
		while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
		{
			expression = unaryExpression.Operand;
		}

		return expression;
	}
}