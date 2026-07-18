using System.Text.Json.Serialization;
using Scena.AgentControl.Actions;

namespace Scena.AgentControl.Commands;

public sealed record HideWindowCommand : IAgentCommand<WindowHidden>
{
    public HideWindowCommand(string handle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        Handle = handle;
    }

    [JsonPropertyName("type")]
    public string Type => "hide_window";

    [JsonPropertyName("handle")]
    public string Handle { get; }

    [JsonIgnore]
    public string ExpectedResponseType => "hidden";
}
