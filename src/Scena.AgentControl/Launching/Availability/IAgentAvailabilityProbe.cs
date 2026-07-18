namespace Scena.AgentControl.Launching.Availability;

public interface IAgentAvailabilityProbe
{
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}
