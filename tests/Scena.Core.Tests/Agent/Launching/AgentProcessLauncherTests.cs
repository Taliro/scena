using Scena.AgentControl.Launching;
using Scena.AgentControl.Launching.Availability;
using Scena.AgentControl.Launching.Processes;

namespace Scena.Core.Tests.Agent.Launching;

public sealed class AgentProcessLauncherTests
{
    [Fact]
    public async Task EnsureStartedLeavesAnAvailableAgentUntouched()
    {
        FakeProcessSupervisor supervisor = new();
        using AgentProcessLauncher launcher = new(new FixedAvailabilityProbe(isAvailable: true), supervisor);

        await launcher.EnsureStartedAsync();

        Assert.Equal(0, supervisor.StartCount);
    }

    [Fact]
    public async Task EnsureStartedDelegatesOwnershipWhenAgentIsUnavailable()
    {
        FakeProcessSupervisor supervisor = new();
        using AgentProcessLauncher launcher = new(new FixedAvailabilityProbe(isAvailable: false), supervisor);

        await launcher.EnsureStartedAsync();

        Assert.Equal(1, supervisor.StartCount);
    }

    [Fact]
    public async Task StopOwnedDelegatesToTheProcessSupervisor()
    {
        FakeProcessSupervisor supervisor = new();
        using AgentProcessLauncher launcher = new(new FixedAvailabilityProbe(isAvailable: false), supervisor);

        await launcher.StopOwnedAsync();

        Assert.Equal(1, supervisor.StopCount);
    }

    private sealed class FixedAvailabilityProbe(bool isAvailable) : IAgentAvailabilityProbe
    {
        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) => Task.FromResult(isAvailable);
    }

    private sealed class FakeProcessSupervisor : IAgentProcessSupervisor
    {
        public int StartCount { get; private set; }

        public int StopCount { get; private set; }

        public void Start() => StartCount++;

        public Task StopAsync(CancellationToken cancellationToken = default)
        {
            StopCount++;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }
}
