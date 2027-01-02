using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Reads the compiled code of .NET MAUI's Android, iOS, Mac Catalyst and Windows handlers, which this project can't run, from the NuGet packages.</summary>
static class MauiPlatformCode
{
	static readonly string controlsPackageFolder = FindPackageFolder("MauiControlsPackage");
	static readonly string corePackageFolder = FindPackageFolder("MauiCorePackage");

	/// <summary>Finds the methods that only this platform has and that use one of these members of <c>Shell</c> or <c>ShellAppearance</c>.</summary>
	/// <param name="platform">The platform's name in the package, such as <c>android</c>.</param>
	/// <param name="memberNames">The compiled names, such as <c>get_FlyoutWidth</c>.</param>
	public static IEnumerable<string> FindReaders(string platform, IReadOnlyCollection<string> memberNames)
	{
		var platformFolder = FindPlatformFolder(controlsPackageFolder, platform);
		var sharedFolder = Path.Combine(controlsPackageFolder, "lib", Path.GetFileName(platformFolder).Split('-')[0]);

		return FindReadersInFolder(platformFolder, memberNames).Except(FindReadersInFolder(sharedFolder, memberNames)).Order(StringComparer.Ordinal);
	}

	/// <summary>Finds the methods that one method of .NET MAUI's handlers calls on this platform.</summary>
	/// <param name="platform">The platform's name in the package, such as <c>maccatalyst</c>.</param>
	/// <param name="typeName">The handler's name, such as <c>PickerHandler</c>.</param>
	/// <param name="methodName">The handler's method, such as <c>MapIsOpen</c>.</param>
	public static IEnumerable<string> FindCalls(string platform, string typeName, string methodName)
	{
		using var assembly = new PEReader(File.OpenRead(Path.Combine(FindPlatformFolder(corePackageFolder, platform), "Microsoft.Maui.dll")));
		var metadata = assembly.GetMetadataReader();
		var method = metadata.MethodDefinitions.Select(metadata.GetMethodDefinition)
			.Single(method => metadata.StringComparer.Equals(method.Name, methodName) && metadata.StringComparer.Equals(metadata.GetTypeDefinition(method.GetDeclaringType()).Name, typeName));
		var code = assembly.GetMethodBody(method.RelativeVirtualAddress).GetILBytes();

		var methods = metadata.MethodDefinitions.Select(handle => (Handle: (EntityHandle)handle, Called: (EntityHandle)handle))
			.Concat(metadata.MemberReferences.Where(handle => metadata.GetMemberReference(handle).GetKind() is MemberReferenceKind.Method).Select(static handle => (Handle: (EntityHandle)handle, Called: (EntityHandle)handle)))
			// A call of a generic method names its type arguments too
			.Concat(Enumerable.Range(1, metadata.GetTableRowCount(TableIndex.MethodSpec)).Select(MetadataTokens.MethodSpecificationHandle)
				.Select(handle => (Handle: (EntityHandle)handle, Called: metadata.GetMethodSpecification(handle).Method)));

		return
		[
			.. methods.Where(called => FindCallInstructions(called.Handle).Any(instruction => code.AsSpan().IndexOf(instruction) >= 0))
				.Select(called => GetName(called.Called))
				.Distinct()
				.Order(StringComparer.Ordinal)
		];

		string GetName(EntityHandle handle)
		{
			if (handle.Kind is HandleKind.MethodDefinition)
			{
				var definition = metadata.GetMethodDefinition((MethodDefinitionHandle)handle);
				return $"{metadata.GetString(metadata.GetTypeDefinition(definition.GetDeclaringType()).Name)}.{metadata.GetString(definition.Name)}";
			}

			var reference = metadata.GetMemberReference((MemberReferenceHandle)handle);
			var type = reference.Parent.Kind switch
			{
				HandleKind.TypeReference => metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)reference.Parent).Name),
				HandleKind.TypeDefinition => metadata.GetString(metadata.GetTypeDefinition((TypeDefinitionHandle)reference.Parent).Name),
				// A member of a generic type, such as a handler's PlatformView
				_ => "generic type"
			};

			return $"{type}.{metadata.GetString(reference.Name)}";
		}
	}

	static string FindPackageFolder(string metadataKey)
		=> typeof(MauiPlatformCode).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(metadata => string.Equals(metadata.Key, metadataKey, StringComparison.Ordinal)).Value!;

	static string FindPlatformFolder(string packageFolder, string platform)
		=> Directory.GetDirectories(Path.Combine(packageFolder, "lib")).Where(folder => Path.GetFileName(folder).Contains($"-{platform}", StringComparison.Ordinal)).Order(StringComparer.Ordinal).First();

	// call and callvirt, each followed by the method's number
	static byte[][] FindCallInstructions(EntityHandle method)
	{
		var token = new byte[sizeof(int)];
		BinaryPrimitives.WriteInt32LittleEndian(token, MetadataTokens.GetToken(method));

		return [[0x28, .. token], [0x6F, .. token]];
	}

	static List<string> FindReadersInFolder(string folder, IReadOnlyCollection<string> memberNames)
	{
		using var assembly = new PEReader(File.OpenRead(Path.Combine(folder, "Microsoft.Maui.Controls.dll")));
		var metadata = assembly.GetMetadataReader();
		var methods = metadata.MethodDefinitions.Select(handle => (Handle: (EntityHandle)handle, Method: metadata.GetMethodDefinition(handle))).ToList();
		var members = methods.Select(method => (method.Handle, TypeName: GetTypeName(method.Method.GetDeclaringType()), Name: metadata.GetString(method.Method.Name)))
			.Concat(metadata.FieldDefinitions.Select(handle => (Handle: (EntityHandle)handle, Field: metadata.GetFieldDefinition(handle))).Select(field => (field.Handle, TypeName: GetTypeName(field.Field.GetDeclaringType()), Name: metadata.GetString(field.Field.Name))))
			.Where(member => member.TypeName is "Shell" or "ShellAppearance" && memberNames.Contains(member.Name))
			.Select(member => (Instructions: GetInstructions(member.Handle), Name: $"{member.TypeName}.{member.Name.Replace("get_", "", StringComparison.Ordinal)}"))
			.ToList();

		return
		[
			.. from method in methods
			   where method.Method.RelativeVirtualAddress is not 0
			   let code = assembly.GetMethodBody(method.Method.RelativeVirtualAddress).GetILBytes()
			   from member in members
			   where member.Instructions.Any(instruction => code.AsSpan().IndexOf(instruction) >= 0)
			   select $"{GetTypeName(method.Method.GetDeclaringType())}.{metadata.GetString(method.Method.Name).Split('.')[^1]} reads {member.Name}"
		];

		string GetTypeName(TypeDefinitionHandle type) => metadata.GetString(metadata.GetTypeDefinition(type).Name);

		// call, callvirt and ldsfld, each followed by the member's number
		static byte[][] GetInstructions(EntityHandle member)
		{
			var token = new byte[sizeof(int)];
			BinaryPrimitives.WriteInt32LittleEndian(token, MetadataTokens.GetToken(member));

			return [[0x28, .. token], [0x6F, .. token], [0x7E, .. token]];
		}
	}
}