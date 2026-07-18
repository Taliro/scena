namespace Scena.AgentControl.Session;

public enum AgentConnectionState
{
    Ready,
    Unavailable,
}

public sealed record AgentConnectionStatus(AgentConnectionState State, uint? ProcessId);

