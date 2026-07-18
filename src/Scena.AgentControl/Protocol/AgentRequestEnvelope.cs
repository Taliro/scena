using System.Text.Json;
using System.Text.Json.Serialization;

namespace Scena.AgentControl.Protocol;

internal sealed record AgentRequestEnvelope(
    [property: JsonPropertyName("protocol")] string Protocol,
    [property: JsonPropertyName("version")] ushort Version,
    [property: JsonPropertyName("request_id")] string RequestId,
    [property: JsonPropertyName("command")] JsonElement Command);
