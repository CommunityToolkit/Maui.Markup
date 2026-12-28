namespace CommunityToolkit.Maui.Markup.Sample.Models;

record ChatMessage(string Text, bool IsSystem = false);

sealed record UserMessage(string Text) : ChatMessage(Text);