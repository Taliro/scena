using System.Text.Json.Serialization;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Commands;

public sealed record HealthCommand : IAgentCommand<AgentHealth>
{
    [JsonPropertyName("type")]
    public string Type => "health";

    [JsonIgnore]
    public string ExpectedResponseType => "health";
}
