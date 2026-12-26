using System.Text.Json.Serialization;

namespace CommunityToolkit.Maui.Markup.Sample.Services;

// Every parameter and return type of the methods that JavaScript calls
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(string))]
sealed partial class WebViewsJsonContext : JsonSerializerContext;