using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Codec;
using Scena.AgentControl.Snapshots;

namespace Scena.Core.Tests.Agent;

public sealed class WindowCommandAgentClientTests
{
    [Fact]
    public async Task MovementTransfersTypedBounds()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        WindowBounds bounds = new(10, 20, 800, 600);
        Task server = ServeMovementAsync(pipeName, bounds);
        await using NamedPipeAgentClient client = CreateClient(pipeName);

        WindowMovement movement = await client.MoveWindowAsync("0x2A", bounds);

        Assert.Equal("0x2A", movement.Handle);
        Assert.Equal(bounds, movement.Bounds);
        Assert.IsAssignableFrom<IWindowMover>(client);
        await server;
    }

    [Fact]
    public async Task BatchMovementTransfersAllEntriesInOneRequestAndResponse()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        WindowMoveRequest[] windows =
        [
            new("0x2A", new WindowBounds(10, 20, 800, 600)),
            new("0x2B", new WindowBounds(810, 20, 800, 600)),
        ];
        Task server = ServeMovementBatchAsync(pipeName, windows);
        await using NamedPipeAgentClient client = CreateClient(pipeName);

        WindowMovementBatch batch = await client.MoveWindowsAsync(windows);

        Assert.Collection(
            batch.Movements,
            first => Assert.Equal(windows[0].Bounds, first.Bounds),
            second => Assert.Equal("0x2B", second.Handle));
        await server;
    }

    [Fact]
    public async Task VisibilityTransfersTheOpaqueHandle()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        Task server = ServeVisibilityAsync(pipeName);
        await using NamedPipeAgentClient client = CreateClient(pipeName);

        WindowHidden hidden = await client.HideWindowAsync("0x2A");

        Assert.Equal("0x2A", hidden.Handle);
        Assert.IsAssignableFrom<IWindowVisibility>(client);
        await server;
    }

    private static NamedPipeAgentClient CreateClient(string pipeName) =>
        new(new JsonLineAgentProtocolCodec(), pipeName, TimeSpan.FromSeconds(2));

    private static async Task ServeMovementAsync(string pipeName, WindowBounds bounds)
    {
        await using NamedPipeServerStream pipe = CreateServer(pipeName);
        await pipe.WaitForConnectionAsync();
        (StreamReader reader, StreamWriter writer) = CreateTextStreams(pipe);
        using (reader)
        await using (writer)
        {
            (string requestId, JsonElement command) = await ReadCommandAsync(reader);
            Assert.Equal("move_window", command.GetProperty("type").GetString());
            Assert.Equal("0x2A", command.GetProperty("handle").GetString());
            Assert.Equal(800, command.GetProperty("bounds").GetProperty("width").GetInt32());
            await WriteResponseAsync(writer, requestId, new
            {
                type = "moved",
                handle = "0x2A",
                bounds = new
                {
                    left = bounds.Left,
                    top = bounds.Top,
                    width = bounds.Width,
                    height = bounds.Height,
                },
            });
        }
    }

    private static async Task ServeVisibilityAsync(string pipeName)
    {
        await using NamedPipeServerStream pipe = CreateServer(pipeName);
        await pipe.WaitForConnectionAsync();
        (StreamReader reader, StreamWriter writer) = CreateTextStreams(pipe);
        using (reader)
        await using (writer)
        {
            (string requestId, JsonElement command) = await ReadCommandAsync(reader);
            Assert.Equal("hide_window", command.GetProperty("type").GetString());
            Assert.Equal("0x2A", command.GetProperty("handle").GetString());
            await WriteResponseAsync(writer, requestId, new { type = "hidden", handle = "0x2A" });
        }
    }

    private static async Task ServeMovementBatchAsync(
        string pipeName,
        IReadOnlyList<WindowMoveRequest> windows)
    {
        await using NamedPipeServerStream pipe = CreateServer(pipeName);
        await pipe.WaitForConnectionAsync();
        (StreamReader reader, StreamWriter writer) = CreateTextStreams(pipe);
        using (reader)
        await using (writer)
        {
            (string requestId, JsonElement command) = await ReadCommandAsync(reader);
            Assert.Equal("move_windows", command.GetProperty("type").GetString());
            JsonElement.ArrayEnumerator entries = command.GetProperty("windows").EnumerateArray();
            Assert.Collection(
                entries,
                first => Assert.Equal("0x2A", first.GetProperty("handle").GetString()),
                second => Assert.Equal(810, second.GetProperty("bounds").GetProperty("left").GetInt32()));

            await WriteResponseAsync(writer, requestId, new
            {
                type = "windows_moved",
                movements = windows.Select(window => new
                {
                    handle = window.Handle,
                    bounds = new
                    {
                        left = window.Bounds.Left,
                        top = window.Bounds.Top,
                        width = window.Bounds.Width,
                        height = window.Bounds.Height,
                    },
                }),
            });
        }
    }

    private static NamedPipeServerStream CreateServer(string pipeName) =>
        new(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);

    private static (StreamReader Reader, StreamWriter Writer) CreateTextStreams(Stream pipe) =>
        (
            new StreamReader(pipe, new UTF8Encoding(false), leaveOpen: true),
            new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" });

    private static async Task<(string RequestId, JsonElement Command)> ReadCommandAsync(StreamReader reader)
    {
        string request = await reader.ReadLineAsync() ?? throw new EndOfStreamException();
        using JsonDocument document = JsonDocument.Parse(request);
        return (
            document.RootElement.GetProperty("request_id").GetString()!,
            document.RootElement.GetProperty("command").Clone());
    }

    private static async Task WriteResponseAsync(
        StreamWriter writer,
        string requestId,
        object payload)
    {
        string response = JsonSerializer.Serialize(new
        {
            protocol = "scena.agent",
            version = 1,
            request_id = requestId,
            status = "ok",
            payload,
        });
        await writer.WriteLineAsync(response);
        await writer.FlushAsync();
    }
}
