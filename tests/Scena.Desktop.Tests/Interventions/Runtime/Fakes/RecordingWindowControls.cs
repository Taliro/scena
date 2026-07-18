using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;

namespace Scena.Desktop.Tests.Interventions.Runtime.Fakes;

internal sealed class RecordingWindowControls(string? initialActiveHandle) :
    IWindowActivator,
    IWindowVisibility
{
    private readonly HashSet<string> _failNextActivations = new(StringComparer.OrdinalIgnoreCase);

    public List<string> ActivationRequests { get; } = [];

    public List<string> HiddenHandles { get; } = [];

    public string? ActiveHandle { get; private set; } = initialActiveHandle;

    public void FailNextActivation(string handle) => _failNextActivations.Add(handle);

    public Task<WindowActivation> ActivateWindowAsync(
        string handle,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ActivationRequests.Add(handle);
        if (_failNextActivations.Remove(handle))
        {
            throw new AgentClientException($"The cached handle '{handle}' is stale.");
        }

        string? previousHandle = ActiveHandle;
        ActiveHandle = handle;
        return Task.FromResult(new WindowActivation(handle, previousHandle));
    }

    public Task<WindowHidden> HideWindowAsync(
        string handle,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        HiddenHandles.Add(handle);
        if (string.Equals(ActiveHandle, handle, StringComparison.OrdinalIgnoreCase))
        {
            ActiveHandle = null;
        }

        return Task.FromResult(new WindowHidden(handle));
    }
}
