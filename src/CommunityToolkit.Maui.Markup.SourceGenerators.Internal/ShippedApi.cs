namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// The methods of PublicAPI.Shipped.txt. Compared by reference, because the file is parsed again only when it changes.
sealed class ShippedApi
{
	const string methodPrefix = "static CommunityToolkit.Maui.Markup.";

	readonly HashSet<string> methods;

	ShippedApi(HashSet<string> methods) => this.methods = methods;

	public static ShippedApi Parse(string publicApi)
	{
		var methods = new HashSet<string>(StringComparer.Ordinal);

		foreach (var line in publicApi.Split('\n'))
		{
			// ~ marks a member without nullable annotations
			var declaration = line.Trim().TrimStart('~');
			if (!declaration.StartsWith(methodPrefix, StringComparison.Ordinal))
			{
				continue;
			}

			var method = declaration.Substring(methodPrefix.Length);
			var nameLength = method.IndexOfAny(['<', '(']);
			if (nameLength > 0)
			{
				methods.Add(method.Substring(0, nameLength));
			}
		}

		return new(methods);
	}

	public bool Contains(string className, string methodName) => methods.Contains($"{className}.{methodName}");
}