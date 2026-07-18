using System.Text.Json;
using System.Text.Json.Serialization;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Codec;
using Scena.AgentControl.Commands;
using Scena.AgentControl.Snapshots;

namespace Scena.Core.Tests.Agent;

public sealed class JsonLineAgentProtocolCodecTests
{
    [Fact]
    public void EncodeRequestSupportsANewTypedCommandWithoutCodecChanges()
    {
        JsonLineAgentProtocolCodec codec = new();
        FocusSurfaceCommand command = new("editor");

        string request = codec.EncodeRequest(command, "request-42");

        using JsonDocument document = JsonDocument.Parse(request);
        JsonElement root = document.RootElement;
        JsonElement encodedCommand = root.GetProperty("command");
        Assert.Equal("scena.agent", root.GetProperty("protocol").GetString());
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal("request-42", root.GetProperty("request_id").GetString());
        Assert.Equal("focus_surface", encodedCommand.GetProperty("type").GetString());
        Assert.Equal("editor", encodedCommand.GetProperty("surface_id").GetString());
        Assert.False(encodedCommand.TryGetProperty("expected_response_type", out _));
    }

    [Fact]
    public void DecodeSnapshotPreservesMonitorTopologyAndWorkArea()
    {
        JsonLineAgentProtocolCodec codec = new();
        SnapshotCommand command = new();
        const string Response = """
            {
              "protocol":"scena.agent",
              "version":1,
              "request_id":"request-7",
              "status":"ok",
              "payload":{
                "type":"snapshot",
                "captured_at_unix_ms":123,
                "monitors":[{
                  "id":"0x1",
                  "device_name":"DISPLAY1",
                  "bounds":{"left":-1920,"top":0,"width":1920,"height":1080},
                  "work_area":{"left":-1920,"top":0,"width":1920,"height":1040},
                  "is_primary":true
                }],
                "windows":[]
              }
            }
            """;

        DesktopSnapshot snapshot = codec.DecodePayload(Response, "request-7", command);

        MonitorSnapshot monitor = Assert.Single(snapshot.Monitors);
        Assert.True(monitor.IsPrimary);
        Assert.Equal(-1920, monitor.Bounds.Left);
        Assert.Equal(1040, monitor.WorkArea.Height);
    }

    [Fact]
    public void BatchMovementRoundTripsTypedEntriesAndOneTypedResult()
    {
        JsonLineAgentProtocolCodec codec = new();
        WindowMoveRequest[] windows =
        [
            new("0x2A", new WindowBounds(10, 20, 800, 600)),
            new("0x2B", new WindowBounds(810, 20, 800, 600)),
        ];
        MoveWindowsCommand command = new(windows);

        string request = codec.EncodeRequest(command, "request-batch");

        using (JsonDocument document = JsonDocument.Parse(request))
        {
            JsonElement encoded = document.RootElement.GetProperty("command");
            Assert.Equal("move_windows", encoded.GetProperty("type").GetString());
            JsonElement.ArrayEnumerator entries = encoded.GetProperty("windows").EnumerateArray();
            Assert.Collection(
                entries,
                first => Assert.Equal("0x2A", first.GetProperty("handle").GetString()),
                second => Assert.Equal(810, second.GetProperty("bounds").GetProperty("left").GetInt32()));
        }

        const string Response = """
            {
              "protocol":"scena.agent",
              "version":1,
              "request_id":"request-batch",
              "status":"ok",
              "payload":{
                "type":"windows_moved",
                "movements":[
                  {"handle":"0x2A","bounds":{"left":10,"top":20,"width":800,"height":600}},
                  {"handle":"0x2B","bounds":{"left":810,"top":20,"width":800,"height":600}}
                ]
              }
            }
            """;

        WindowMovementBatch result = codec.DecodePayload(Response, "request-batch", command);

        Assert.Collection(
            result.Movements,
            first => Assert.Equal(windows[0].Bounds, first.Bounds),
            second => Assert.Equal("0x2B", second.Handle));
    }

    [Fact]
    public void BatchMovementRequiresAtLeastOneValidatedEntry()
    {
        Assert.Throws<ArgumentException>(() => new MoveWindowsCommand([]));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new WindowMoveRequest("0x2A", new WindowBounds(0, 0, 0, 600)));
    }

    private sealed record FocusSurfaceCommand(
        [property: JsonPropertyName("surface_id")] string SurfaceId) : IAgentCommand<FocusSurfaceResult>
    {
        [JsonPropertyName("type")]
        public string Type => "focus_surface";

        [JsonIgnore]
        public string ExpectedResponseType => "surface_focused";
    }

    private sealed record FocusSurfaceResult(string SurfaceId);
}
