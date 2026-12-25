using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Says whether a resource of one type can be used as another one. It answers yes whenever that can't be known.</summary>
sealed class ResourceConversion
{
	readonly CSharpCompilation compilation;
	readonly MarkupSymbols symbols;
	readonly INamedTypeSymbol? onPlatform;
	readonly INamedTypeSymbol? onIdiom;
	readonly INamedTypeSymbol? mauiStyle;
	readonly INamedTypeSymbol? bindingBase;
	readonly INamedTypeSymbol? markupExtension;
	readonly INamedTypeSymbol? dateOnly;
	readonly INamedTypeSymbol? timeOnly;
	readonly INamedTypeSymbol? timeSpan;
	readonly ImmutableArray<INamedTypeSymbol> typesParsedFromText;

	public ResourceConversion(CSharpCompilation compilation, MarkupSymbols symbols)
	{
		this.compilation = compilation;
		this.symbols = symbols;
		onPlatform = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.OnPlatform`1");
		onIdiom = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.OnIdiom`1");
		mauiStyle = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Style");
		bindingBase = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.BindingBase");
		markupExtension = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Xaml.IMarkupExtension");
		dateOnly = compilation.GetTypeByMetadataName("System.DateOnly");
		timeOnly = compilation.GetTypeByMetadataName("System.TimeOnly");
		timeSpan = compilation.GetTypeByMetadataName("System.TimeSpan");
		typesParsedFromText = new[] { "System.DateTime", "System.Uri" }
			.Select(compilation.GetTypeByMetadataName)
			.OfType<INamedTypeSymbol>()
			.ToImmutableArray();
	}

	/// <summary>Whether .NET MAUI sets a property of this type to a value of that type. It ignores a value that it can't convert.</summary>
	public bool CanSetProperty(ITypeSymbol valueType, ITypeSymbol propertyType)
	{
		if (propertyType.SpecialType is SpecialType.System_String or SpecialType.System_Object || IsOpen(propertyType) || IsOpen(valueType))
		{
			return true;
		}

		return CanSetPropertyTo(valueType) || CanSetPropertyTo(Unwrap(valueType));

		bool CanSetPropertyTo(ITypeSymbol type)
		{
			if (IsBinding(type) || HasUnknownTypeConverter(type) || HasUnknownTypeConverter(RemoveNullable(propertyType)))
			{
				return true;
			}

			var conversion = compilation.ClassifyConversion(type, propertyType);

			// The value can be of a derived type, so a cast that can succeed counts
			return (conversion.Exists && (conversion.IsImplicit || conversion.IsReference || conversion.IsUnboxing))
				|| (type.SpecialType is SpecialType.System_String && IsParsedFromText(RemoveNullable(propertyType)))
				|| HasOperatorReturning(type, propertyType)
				|| IsConvertedFromDateOrTimeOnly(type, RemoveNullable(propertyType));
		}
	}

	/// <summary>Whether <c>StaticResource&lt;T&gt;</c> returns a resource of this type. It doesn't convert, so a numeric or user-defined conversion doesn't count.</summary>
	public bool CanRead(ITypeSymbol valueType, ITypeSymbol requestedType)
	{
		if (IsOpen(requestedType) || IsOpen(valueType))
		{
			return true;
		}

		return CanCast(valueType) || CanCast(Unwrap(valueType));

		bool CanCast(ITypeSymbol type)
		{
			var conversion = compilation.ClassifyConversion(type, requestedType);

			return conversion.IsIdentity
				|| (conversion.Exists && (conversion.IsReference || conversion.IsBoxing || conversion.IsUnboxing))
				|| SymbolEqualityComparer.Default.Equals(RemoveNullable(type), RemoveNullable(requestedType));
		}
	}

	/// <summary>Gets the type of what the resource holds: the value of an <c>OnPlatform</c> or <c>OnIdiom</c>, and the style of Markup's <c>Style&lt;T&gt;</c>.</summary>
	public ITypeSymbol Unwrap(ITypeSymbol type)
	{
		// A class can derive from any of the three
		for (var namedType = type as INamedTypeSymbol; namedType is not null; namedType = namedType.BaseType)
		{
			if (namedType.TypeArguments is [ITypeSymbol value]
				&& (SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, onPlatform) || SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, onIdiom)))
			{
				return RemoveNullable(value);
			}

			if (symbols.IsMarkupStyle(namedType) && mauiStyle is not null)
			{
				return mauiStyle;
			}
		}

		return type;
	}

	public static ITypeSymbol RemoveNullable(ITypeSymbol type)
		=> type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [ITypeSymbol value] } ? value : type;

	/// <summary>Whether the type isn't known until the app runs.</summary>
	public static bool IsOpen(ITypeSymbol type) => type switch
	{
		{ TypeKind: TypeKind.Error or TypeKind.Dynamic or TypeKind.TypeParameter } => true,
		IArrayTypeSymbol array => IsOpen(array.ElementType),
		INamedTypeSymbol namedType => namedType.TypeArguments.Any(IsOpen),
		_ => false
	};

	// .NET MAUI finds an implicit operator by reflection, so it also uses one to reach an interface, such as FileImageSource's string as an IEnumerable
	bool HasOperatorReturning(ITypeSymbol valueType, ITypeSymbol propertyType)
		=> valueType.GetMembers(WellKnownMemberNames.ImplicitConversionName)
			.OfType<IMethodSymbol>()
			.Any(method => compilation.ClassifyConversion(method.ReturnType, propertyType) is { IsImplicit: true, IsReference: true });

	// .NET MAUI's converters for DateTime and TimeSpan properties take these two
	bool IsConvertedFromDateOrTimeOnly(ITypeSymbol valueType, ITypeSymbol propertyType)
		=> (SymbolEqualityComparer.Default.Equals(valueType, dateOnly) && propertyType.SpecialType is SpecialType.System_DateTime)
			|| (SymbolEqualityComparer.Default.Equals(valueType, timeOnly) && SymbolEqualityComparer.Default.Equals(propertyType, timeSpan));

	// A binding or a markup extension provides another value
	bool IsBinding(ITypeSymbol type)
		=> symbols.DerivesFrom(type, bindingBase)
			|| (markupExtension is not null && type.AllInterfaces.Contains(markupExtension, SymbolEqualityComparer.Default));

	// What a converter of another library or of the app accepts can't be known
	bool HasUnknownTypeConverter(ITypeSymbol type)
		=> HasTypeConverter(type)
			&& !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, symbols.MarkupAssembly)
			&& type.ContainingAssembly?.Name is not ("Microsoft.Maui" or "Microsoft.Maui.Controls" or "Microsoft.Maui.Graphics");

	bool IsParsedFromText(ITypeSymbol type)
		=> HasTypeConverter(type) || typesParsedFromText.Contains(type, SymbolEqualityComparer.Default);

	static bool HasTypeConverter(ITypeSymbol type)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.GetAttributes().Any(static attribute => attribute.AttributeClass is { Name: "TypeConverterAttribute" }))
			{
				return true;
			}
		}

		return false;
	}
}
