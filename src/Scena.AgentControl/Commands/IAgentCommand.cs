namespace Scena.AgentControl.Commands;

public interface IAgentCommand<TResponse>
{
    string Type { get; }

    string ExpectedResponseType { get; }
}
