using System.Text.Json;
using System.Text.Json.Serialization;

namespace Scena.AgentControl.Protocol;

internal sealed record AgentResponseEnvelope(
    [property: JsonPropertyName("protocol")] string Protocol,
    [property: JsonPropertyName("version")] ushort Version,
    [property: JsonPropertyName("request_id")] string? RequestId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("payload")] JsonElement Payload,
    [property: JsonPropertyName("error")] AgentErrorBody? Error);

internal sealed record AgentErrorBody(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("message")] string Message);

