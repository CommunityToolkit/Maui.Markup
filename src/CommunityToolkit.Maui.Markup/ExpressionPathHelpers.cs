using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

static class ExpressionPathHelpers
{
	public static Func<TBindingContext, TSource> ConvertExpressionToFunc<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> expression) where TBindingContext : class?
	{
		ArgumentNullException.ThrowIfNull(expression);

		// Compiling is most of the cost of a binding.
		return expression.Body is MemberExpression { Expression: ParameterExpression, Member: PropertyInfo { GetMethod: MethodInfo getMethod } }
			&& getMethod.ReturnType == typeof(TSource)
				? getMethod.CreateDelegate<Func<TBindingContext, TSource>>()
				: expression.Compile();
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

	public static (Func<TBindingContext, object?>, string)[]? GetHandlersOrNull<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? expression)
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

	public static void ThrowIfIdentityGetterHasSetter<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? getter, Action<TBindingContext, TSource?>? setter)
	{
		if (setter is not null && getter is not null && IsIdentityGetter(getter))
		{
			throw new InvalidOperationException("Invalid getter. A `getter` that returns the binding context itself has no member to write back to. Remove the setter");
		}
	}

	public static bool IsIdentityGetter(LambdaExpression getter)
		=> UnwrapConvertExpression(getter.Body) is ParameterExpression;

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

	public static (Func<TBindingContext, object?>, string)[] GetSourcePropertyHandlers<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> sourceProperty)
	{
		ArgumentNullException.ThrowIfNull(sourceProperty);

		return NamesMemberOfParameter(sourceProperty) && GetHandlersOrNull(sourceProperty) is (Func<TBindingContext, object?>, string)[] handlers
			? handlers
			: throw new InvalidOperationException("Invalid sourceProperty. `BindTwoWay` needs a lambda that names one property or field, such as `static (MyViewModel vm) => vm.Name`, without an indexer, a cast or other logic. Name the property and calculate in convert and convertBack, or give the view model a property for it. To read any other value, use `Bind`, with `handlers` when the lambda has an indexer or other logic");
	}

	// Writes through the members that the lambda names, so there is nothing to compile and nothing to look up by name.
	public static Action<TBindingContext, TSource?>? CreateSetterOrNull<TBindingContext, TSource>(
		Expression<Func<TBindingContext, TSource>> sourceProperty,
		(Func<TBindingContext, object?>, string)[] handlers)
	{
		var writes = new List<(Func<TBindingContext, object?> GetOwner, MemberInfo Member)>();
		for (var currentMember = GetGetterMember(sourceProperty); currentMember is not null; currentMember = UnwrapConvertExpression(currentMember.Expression) as MemberExpression)
		{
			if (!IsWritable(currentMember.Member))
			{
				return null;
			}

			writes.Add((handlers[^(writes.Count + 1)].Item1, currentMember.Member));

			// A struct owner is a boxed copy, so the copy has to be written back into its own owner.
			if (UnwrapConvertExpression(currentMember.Expression)?.Type.IsValueType is not true)
			{
				break;
			}
		}

		return (bindingContext, value) =>
		{
			object? valueToWrite = value;

			foreach (var (getOwner, member) in writes)
			{
				if (getOwner(bindingContext) is not object owner)
				{
					return;
				}

				SetMemberValue(member, owner, valueToWrite);
				valueToWrite = owner;
			}
		};
	}

	static bool NamesMemberOfParameter(LambdaExpression lambda)
	{
		if (lambda.Body is not MemberExpression)
		{
			return false;
		}

		var currentExpression = lambda.Body;
		while (currentExpression is MemberExpression memberExpression)
		{
			currentExpression = UnwrapConvertExpression(memberExpression.Expression);
		}

		return currentExpression is ParameterExpression;
	}

	// Only for a getter that reads a member, so not for an identity getter.
	public static MemberExpression GetGetterMember(LambdaExpression getter)
		=> (MemberExpression)UnwrapConvertExpression(getter.Body)!;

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

	static bool IsWritable(MemberInfo member) => member switch
	{
		// The caller is unknown here, but code that reads a getter can also use a setter that is no less accessible.
		// So `{ get; private set; }` bound inside its own class is only read, although C# lets that class write it.
		PropertyInfo { GetMethod: MethodInfo getMethod, SetMethod: MethodInfo setMethod } => (setMethod.IsPublic || setMethod.IsAssembly || setMethod.IsFamilyOrAssembly || IsNoLessAccessible(setMethod, getMethod))
			&& !IsInitOnly(setMethod),
		FieldInfo field => !field.IsInitOnly,
		_ => false
	};

	// Whether any setter could write it, also one that BindTwoWay can't use but that the developer's own setter can.
	public static bool CanBeSet(MemberInfo member) => member switch
	{
		PropertyInfo { SetMethod: MethodInfo setMethod } => !IsInitOnly(setMethod),
		FieldInfo field => !field.IsInitOnly && !field.IsLiteral,
		_ => false
	};

	// A project below .NET 5 declares its own IsExternalInit, so the type itself wouldn't match.
	static bool IsInitOnly(MethodInfo setMethod)
		=> setMethod.ReturnParameter.GetRequiredCustomModifiers().Any(static modifier => modifier.FullName == typeof(IsExternalInit).FullName);

	static bool IsNoLessAccessible(MethodInfo setMethod, MethodInfo getMethod)
	{
		var setterAccess = setMethod.Attributes & MethodAttributes.MemberAccessMask;
		var getterAccess = getMethod.Attributes & MethodAttributes.MemberAccessMask;

		return setterAccess == getterAccess
			|| getterAccess is MethodAttributes.Private
			|| (getterAccess is MethodAttributes.FamANDAssem && setterAccess is MethodAttributes.Family);
	}

	static void SetMemberValue(MemberInfo member, object owner, object? value)
	{
		if (member is PropertyInfo property)
		{
			// The setter's own exception reaches MAUI's log, as it does from a setter that is passed in.
			property.SetValue(owner, value, BindingFlags.DoNotWrapExceptions, null, null, null);
		}
		else
		{
			((FieldInfo)member).SetValue(owner, value);
		}
	}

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