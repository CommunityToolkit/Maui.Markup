using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Finds the type of a XAML element as .NET MAUI does, with the XmlnsDefinition and XmlnsPrefix attributes of the compilation and its references.</summary>
sealed class XamlTypeResolver
{
	const string extensionSuffix = "Extension";

	readonly Compilation compilation;
	readonly INamedTypeSymbol? markupExtension;
	readonly ImmutableDictionary<string, string> prefixes;
	readonly ImmutableDictionary<string, ImmutableArray<(string Target, string AssemblyName)>> definitions;
	readonly ImmutableDictionary<string, IAssemblySymbol> assemblies;
	readonly ConcurrentDictionary<(string XmlNamespace, string Name), INamedTypeSymbol?> types = new();

	public XamlTypeResolver(Compilation compilation)
	{
		this.compilation = compilation;
		markupExtension = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.Xaml.IMarkupExtension");

		var allAssemblies = new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols).ToList();

		assemblies = allAssemblies
			.GroupBy(static assembly => assembly.Name, StringComparer.OrdinalIgnoreCase)
			.ToImmutableDictionary(static group => group.Key, static group => group.First(), StringComparer.OrdinalIgnoreCase);

		var prefixBuilder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
		var found = new List<(string XmlNamespace, string Target, string AssemblyName)>();

		foreach (var assembly in allAssemblies)
		{
			foreach (var attribute in assembly.GetAttributes())
			{
				if (attribute.AttributeClass is not { Name: "XmlnsDefinitionAttribute" or "XmlnsPrefixAttribute" } attributeClass
					|| attribute.ConstructorArguments is not [{ Value: string first }, { Value: string second }]
					|| attributeClass.ContainingNamespace.ToDisplayString() is not "Microsoft.Maui.Controls")
				{
					continue;
				}

				if (attributeClass.Name is "XmlnsPrefixAttribute")
				{
					prefixBuilder[second] = first;
				}
				// .NET MAUI reads the global namespace of the app's own assembly only
				else if (!string.Equals(first, XamlResourceReader.MauiGlobalNamespace, StringComparison.Ordinal) || SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly))
				{
					var assemblyName = attribute.NamedArguments.FirstOrDefault(static argument => argument.Key is "AssemblyName").Value.Value as string;
					found.Add((first, second, assemblyName ?? assembly.Name));
				}
			}
		}

		prefixes = prefixBuilder.ToImmutable();

		var byNamespace = found.ToLookup(static definition => definition.XmlNamespace, static definition => (definition.Target, definition.AssemblyName), StringComparer.Ordinal);

		// The global namespace can point to other XML namespaces, whose definitions then count for it too
		definitions = byNamespace.ToImmutableDictionary(
			static group => group.Key,
			group => group.SelectMany(definition => byNamespace.Contains(definition.Target) ? byNamespace[definition.Target] : [definition]).Distinct().ToImmutableArray(),
			StringComparer.Ordinal);
	}

	/// <returns>Null when the type isn't found or isn't unique, or when it is a markup extension, whose value is another object.</returns>
	public ITypeSymbol? Resolve(XamlTypeName typeName)
	{
		var type = ResolveDeclaredType(typeName);

		return type is null || (markupExtension is not null && type.AllInterfaces.Contains(markupExtension, SymbolEqualityComparer.Default))
			? null
			: type;
	}

	/// <summary>Finds the type of the element, also when it is a markup extension.</summary>
	INamedTypeSymbol? ResolveDeclaredType(XamlTypeName typeName)
	{
		var xmlNamespace = typeName.XmlNamespace;
		if (xmlNamespace.StartsWith(XamlResourceReader.UndeclaredPrefixNamespace, StringComparison.Ordinal))
		{
			if (!prefixes.TryGetValue(xmlNamespace.Substring(XamlResourceReader.UndeclaredPrefixNamespace.Length), out var declaredNamespace))
			{
				return null;
			}

			xmlNamespace = declaredNamespace;
		}

		var name = typeName.TypeArguments.IsEmpty ? typeName.Name : FormattableString.Invariant($"{typeName.Name}`{typeName.TypeArguments.Length}");
		var type = types.GetOrAdd((xmlNamespace, name), key => FindType(key.XmlNamespace, key.Name, typeName.Name));

		if (type is null || typeName.TypeArguments.IsEmpty)
		{
			return type;
		}

		var arguments = typeName.TypeArguments.Select(ResolveDeclaredType).OfType<ITypeSymbol>().ToArray();

		return arguments.Length == typeName.TypeArguments.Length && type.TypeParameters.Length == arguments.Length
			? type.Construct(arguments)
			: null;
	}

	INamedTypeSymbol? FindType(string xmlNamespace, string name, string elementName)
	{
		var targets = definitions.TryGetValue(xmlNamespace, out var found) ? found : ParseClrNamespace(xmlNamespace);

		// MAUI looks for the name with the Extension suffix first
		if (elementName is not "DataTemplate" && !elementName.EndsWith(extensionSuffix, StringComparison.Ordinal))
		{
			var arityStart = name.IndexOf('`');
			var extensionName = arityStart < 0 ? name + extensionSuffix : name.Insert(arityStart, extensionSuffix);
			var extensions = FindTypes(targets, extensionName).Where(static type => !type.IsStatic).ToList();

			if (extensions.Count > 0)
			{
				return extensions.Count is 1 ? extensions[0] : null;
			}
		}

		return FindTypes(targets, name) is [INamedTypeSymbol type] ? type : null;
	}

	List<INamedTypeSymbol> FindTypes(ImmutableArray<(string Target, string AssemblyName)> targets, string name)
	{
		var matches = new List<INamedTypeSymbol>();

		foreach (var (target, assemblyName) in targets)
		{
			var fullName = $"{target}.{name}";
			// "mscorlib, Version=4.0.0.0, ..." names the assembly, too
			var simpleName = assemblyName.Split(',')[0].Trim();
			var type = assemblies.TryGetValue(simpleName, out var assembly)
				? assembly.GetTypeByMetadataName(fullName) ?? assembly.ResolveForwardedType(fullName)
				: null;

			// mscorlib and System.Private.CoreLib aren't always references, but the compilation has their types
			if (type is null && (target is "System" || target.StartsWith("System.", StringComparison.Ordinal)))
			{
				type = compilation.GetTypeByMetadataName(fullName);
			}

			if (type is not null && type.TypeKind is not TypeKind.Error && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly) && !matches.Contains(type, SymbolEqualityComparer.Default))
			{
				matches.Add(type);
			}
		}

		return matches;
	}

	// "clr-namespace:Toolkit;assembly=Toolkit" or "using:Toolkit"
	ImmutableArray<(string Target, string AssemblyName)> ParseClrNamespace(string xmlNamespace)
	{
		string? clrNamespace = null;
		var assemblyName = compilation.Assembly.Name;

		foreach (var declaration in xmlNamespace.Trim().Split(';'))
		{
			if (declaration.StartsWith("clr-namespace:", StringComparison.Ordinal))
			{
				clrNamespace = declaration.Substring("clr-namespace:".Length);
			}
			else if (declaration.StartsWith("using:", StringComparison.Ordinal))
			{
				clrNamespace = declaration.Substring("using:".Length);
			}
			else if (declaration.StartsWith("assembly=", StringComparison.Ordinal) && declaration.Length > "assembly=".Length)
			{
				assemblyName = declaration.Substring("assembly=".Length);
			}
		}

		return clrNamespace is null ? [] : [(clrNamespace, assemblyName)];
	}
}
