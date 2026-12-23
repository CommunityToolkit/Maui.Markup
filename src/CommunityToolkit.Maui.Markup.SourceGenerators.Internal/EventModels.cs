namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record EventTypeModel(string TypeName, string FullTypeName, string CrefTypeName, string? TypeParameterName, string ReceiverName, bool NeedsClassDocumentation, EquatableArray<EventModel> Events)
{
	public string ReceiverTypeName => TypeParameterName ?? FullTypeName;
}

// HasData: the event args have something to read, so there is an overload for them alone
sealed record EventModel(string Name, string ArgsTypeName, bool HasData, bool HasAsyncMethods, bool IsWeak, string? Remarks, EquatableArray<string> CopiedAttributes);