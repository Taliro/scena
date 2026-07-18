using System.Text.Json;
using Scena.AgentControl.Client;
using Scena.AgentControl.Commands;
using Scena.AgentControl.Protocol;

namespace Scena.AgentControl.Codec;

public sealed class JsonLineAgentProtocolCodec : IAgentProtocolCodec
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public string EncodeRequest<TResponse>(IAgentCommand<TResponse> command, string requestId)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Type);

        JsonElement commandPayload = JsonSerializer.SerializeToElement(
            command,
            command.GetType(),
            SerializerOptions);

        AgentRequestEnvelope request = new(
            AgentProtocol.Name,
            AgentProtocol.Version,
            requestId,
            commandPayload);

        return JsonSerializer.Serialize(request, SerializerOptions);
    }

    public TResponse DecodePayload<TResponse>(
        string response,
        string requestId,
        IAgentCommand<TResponse> command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(response);
        ArgumentNullException.ThrowIfNull(command);

        AgentResponseEnvelope envelope = JsonSerializer.Deserialize<AgentResponseEnvelope>(response, SerializerOptions)
            ?? throw new AgentClientException("The agent returned an empty response.");

        ValidateEnvelope(envelope, requestId);

        if (!string.Equals(envelope.Status, "ok", StringComparison.Ordinal))
        {
            string code = envelope.Error?.Code ?? "unknown_error";
            string message = envelope.Error?.Message ?? "The agent rejected the request.";
            throw new AgentClientException($"Agent error '{code}': {message}");
        }

        if (envelope.Payload.ValueKind != JsonValueKind.Object ||
            !envelope.Payload.TryGetProperty("type", out JsonElement type) ||
            !string.Equals(type.GetString(), command.ExpectedResponseType, StringComparison.Ordinal))
        {
            throw new AgentClientException(
                $"The agent returned an unexpected '{command.ExpectedResponseType}' payload.");
        }

        return envelope.Payload.Deserialize<TResponse>(SerializerOptions)
            ?? throw new AgentClientException("The agent payload could not be decoded.");
    }

    private static void ValidateEnvelope(AgentResponseEnvelope envelope, string requestId)
    {
        if (!string.Equals(envelope.Protocol, AgentProtocol.Name, StringComparison.Ordinal) || envelope.Version != AgentProtocol.Version)
        {
            throw new AgentClientException("The agent protocol is incompatible with this desktop client.");
        }

        if (!string.Equals(envelope.RequestId, requestId, StringComparison.Ordinal))
        {
            throw new AgentClientException("The agent response does not match the request.");
        }
    }
}
