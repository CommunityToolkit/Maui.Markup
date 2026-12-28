using System.Collections.Immutable;
using System.Xml;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>A type as XAML names it. An undeclared prefix stays in the namespace, because only the compilation knows what it stands for.</summary>
sealed record XamlTypeName(string XmlNamespace, string Name, ImmutableArray<XamlTypeName> TypeArguments);

/// <summary>An element with <c>x:Key</c>. <see cref="Type"/> is null when the element alone doesn't say what the resource is.</summary>
sealed record XamlResource(string Key, XamlTypeName? Type);

sealed record XamlResourceFile(XamlTypeName Root, ImmutableArray<XamlResource> Resources);

/// <summary>Reads the keys of one XAML file. It needs no compilation, so the result can be kept for as long as the file doesn't change.</summary>
static class XamlResourceReader
{
	public const string UndeclaredPrefixNamespace = "prefix:";
	public const string MauiGlobalNamespace = "http://schemas.microsoft.com/dotnet/maui/global";
	public const string Xaml2006Namespace = "http://schemas.microsoft.com/winfx/2006/xaml";
	public const string Xaml2009Namespace = "http://schemas.microsoft.com/winfx/2009/xaml";

	static readonly string[] xamlNamespaces = [Xaml2009Namespace, Xaml2006Namespace, UndeclaredPrefixNamespace + "x"];

	/// <returns>Null when the file isn't valid XML, because nothing in it can be trusted then.</returns>
	public static XamlResourceFile? Read(SourceText text)
	{
		var namespaces = new UndeclaredPrefixResolver();
		// .NET MAUI 11 allows a file without xmlns declarations
		namespaces.AddNamespace(string.Empty, MauiGlobalNamespace);

		var settings = new XmlReaderSettings
		{
			ConformanceLevel = ConformanceLevel.Fragment,
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null
		};

		try
		{
			using var reader = XmlReader.Create(new StringReader(text.ToString()), settings, new XmlParserContext(namespaces.NameTable, namespaces, null, XmlSpace.None));

			XamlTypeName? root = null;
			var resources = ImmutableArray.CreateBuilder<XamlResource>();

			while (reader.Read())
			{
				if (reader.NodeType is not XmlNodeType.Element)
				{
					continue;
				}

				root ??= new XamlTypeName(reader.NamespaceURI, reader.LocalName, []);

				if (GetXamlAttribute(reader, "Key") is string key && TryGetLiteral(key, out var literalKey))
				{
					var type = GetXamlAttribute(reader, "FactoryMethod") is null ? ReadTypeName(reader) : null;
					resources.Add(new XamlResource(literalKey, type));
				}
			}

			return root is null ? null : new XamlResourceFile(root, resources.ToImmutable());
		}
		catch (XmlException)
		{
			return null;
		}
	}

	static string? GetXamlAttribute(XmlReader reader, string name)
	{
		foreach (var xamlNamespace in xamlNamespaces)
		{
			if (reader.GetAttribute(name, xamlNamespace) is string value)
			{
				return value;
			}
		}

		return null;
	}

	// A key in braces is a markup extension, unless it starts with the {} escape
	static bool TryGetLiteral(string key, out string literal)
	{
		literal = key.StartsWith("{}", StringComparison.Ordinal) ? key.Substring(2) : key;
		return literal.Length != key.Length || !key.StartsWith("{", StringComparison.Ordinal);
	}

	static XamlTypeName? ReadTypeName(XmlReader reader)
	{
		if (GetXamlAttribute(reader, "TypeArguments") is not string typeArguments)
		{
			return new XamlTypeName(reader.NamespaceURI, reader.LocalName, []);
		}

		var position = 0;
		return TryReadTypeList(typeArguments, ref position, reader, out var arguments) && position == typeArguments.Length
			? new XamlTypeName(reader.NamespaceURI, reader.LocalName, arguments)
			: null;
	}

	// The syntax of x:TypeArguments, such as "x:String, scg:List(x:Int32)"
	static bool TryReadTypeList(string text, ref int position, XmlReader reader, out ImmutableArray<XamlTypeName> types)
	{
		var builder = ImmutableArray.CreateBuilder<XamlTypeName>();
		types = [];

		while (true)
		{
			var start = position;
			while (position < text.Length && text[position] is not (',' or '(' or ')'))
			{
				position++;
			}

			var qualifiedName = text.Substring(start, position - start).Trim();
			var colon = qualifiedName.IndexOf(':');
			var prefix = colon < 0 ? string.Empty : qualifiedName.Substring(0, colon);
			var name = qualifiedName.Substring(colon + 1);

			if (name.Length is 0 || reader.LookupNamespace(reader.NameTable.Add(prefix)) is not string xmlNamespace)
			{
				return false;
			}

			ImmutableArray<XamlTypeName> arguments = [];
			if (position < text.Length && text[position] is '(')
			{
				position++;
				if (!TryReadTypeList(text, ref position, reader, out arguments) || position >= text.Length || text[position] is not ')')
				{
					return false;
				}

				position++;
			}

			builder.Add(new XamlTypeName(xmlNamespace, name, arguments));

			if (position >= text.Length || text[position] is not ',')
			{
				types = builder.ToImmutable();
				return true;
			}

			position++;
		}
	}

	// MAUI's XmlnsPrefix attributes declare prefixes such as x for every file, and they are in the compilation
	sealed class UndeclaredPrefixResolver() : XmlNamespaceManager(new NameTable())
	{
		public override string? LookupNamespace(string prefix)
			=> base.LookupNamespace(prefix) ?? NameTable?.Add(UndeclaredPrefixNamespace + prefix);
	}
}
