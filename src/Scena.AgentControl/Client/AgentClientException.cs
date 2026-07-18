namespace Scena.AgentControl.Client;

public sealed class AgentClientException : Exception
{
    public AgentClientException(string message)
        : base(message)
    {
    }

    public AgentClientException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

