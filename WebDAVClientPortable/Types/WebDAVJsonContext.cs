using System.Text.Json.Serialization;

namespace WebDAVClient.Types
{
    [JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
    [JsonSerializable(typeof(OCS))]
    [JsonSerializable(typeof(Status))]
    [JsonSerializable(typeof(ResourceInfoModel))]
    internal partial class WebDAVJsonContext : JsonSerializerContext
    {
    }
}