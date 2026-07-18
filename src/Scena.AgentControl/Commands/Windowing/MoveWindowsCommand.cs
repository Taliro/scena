using System.Text.Json.Serialization;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;

namespace Scena.AgentControl.Commands;

public sealed record MoveWindowsCommand : IAgentCommand<WindowMovementBatch>
{
    public MoveWindowsCommand(IReadOnlyList<WindowMoveRequest> windows)
    {
        ArgumentNullException.ThrowIfNull(windows);
        if (windows.Count == 0)
        {
            throw new ArgumentException("At least one window movement is required.", nameof(windows));
        }

        Windows = windows.ToArray();
    }

    [JsonPropertyName("type")]
    public string Type => "move_windows";

    [JsonPropertyName("windows")]
    public IReadOnlyList<WindowMoveRequest> Windows { get; }

    [JsonIgnore]
    public string ExpectedResponseType => "windows_moved";
}
