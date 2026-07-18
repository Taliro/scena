using Scena.AgentControl.Commands;

namespace Scena.AgentControl.Codec;

public interface IAgentProtocolCodec
{
    string EncodeRequest<TResponse>(IAgentCommand<TResponse> command, string requestId);

    TResponse DecodePayload<TResponse>(
        string response,
        string requestId,
        IAgentCommand<TResponse> command);
}
