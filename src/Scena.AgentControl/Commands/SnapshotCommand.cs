using System.Text.Json.Serialization;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Commands;

public sealed record SnapshotCommand : IAgentCommand<DesktopSnapshot>
{
    [JsonPropertyName("type")]
    public string Type => "snapshot";

    [JsonIgnore]
    public string ExpectedResponseType => "snapshot";
}
