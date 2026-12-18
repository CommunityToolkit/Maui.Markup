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
			// Getters rooted in a captured variable (`ConstantExpression`, e.g. `_ => capturedViewModel.HeightRequest`)
			// or in a static member (`null`, e.g. `_ => Colors.Black`) do not reference the binding context.
			// Both are intentionally treated as captured values: the binding has no handlers and evaluates
			// the compiled getter when the binding context changes. Setters remain unsupported for these getters
			// because there is no member of the binding context to write back to.
			ConstantExpression when members.Count > 0 => null,
			null when members.Count > 0 => null,
			_ => throw CreateInvalidGetterException()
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
		=> Expression.Lambda<Func<TBindingContext, object?>>(Expression.Convert(ownerExpression, typeof(object)), parameterExpression).Compile();

	static Expression? UnwrapConvertExpression(Expression? expression)
	{
		while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
		{
			expression = unaryExpression.Operand;
		}

		return expression;
	}
}