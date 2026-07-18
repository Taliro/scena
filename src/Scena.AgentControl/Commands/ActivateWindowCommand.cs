using System.Text.Json.Serialization;
using Scena.AgentControl.Actions;

namespace Scena.AgentControl.Commands;

public sealed record ActivateWindowCommand : IAgentCommand<WindowActivation>
{
    public ActivateWindowCommand(string handle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        Handle = handle;
    }

    [JsonPropertyName("type")]
    public string Type => "activate_window";

    [JsonPropertyName("handle")]
    public string Handle { get; }

    [JsonIgnore]
    public string ExpectedResponseType => "activated";
}
