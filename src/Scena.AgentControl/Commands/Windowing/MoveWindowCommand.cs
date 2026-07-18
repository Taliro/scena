using System.Text.Json.Serialization;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Commands;

public sealed record MoveWindowCommand : IAgentCommand<WindowMovement>
{
    public MoveWindowCommand(string handle, WindowBounds bounds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), "Window bounds must have a positive size.");
        }

        Handle = handle;
        Bounds = bounds;
    }

    [JsonPropertyName("type")]
    public string Type => "move_window";

    [JsonPropertyName("handle")]
    public string Handle { get; }

    [JsonPropertyName("bounds")]
    public WindowBounds Bounds { get; }

    [JsonIgnore]
    public string ExpectedResponseType => "moved";
}
