using System.Text.Json;
using System.Text.Json.Serialization;
namespace CommunityToolkit.Maui.Markup.Sample.Services;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(IReadOnlyList<long>))]
[JsonSerializable(typeof(StoryModel))]
sealed partial class HackerNewsJsonContext : JsonSerializerContext;