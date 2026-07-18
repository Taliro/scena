using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Codec;
using Scena.AgentControl.Snapshots;

namespace Scena.Core.Tests.Agent;

public sealed class NamedPipeAgentClientTests
{
    [Fact]
    public async Task HealthUsesTheVersionedJsonLineProtocol()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        Task server = ServeHealthAsync(pipeName);
        await using NamedPipeAgentClient client = new(
            new JsonLineAgentProtocolCodec(),
            pipeName,
            TimeSpan.FromSeconds(2));

        AgentHealth health = await client.GetHealthAsync();

        Assert.Equal("ready", health.State);
        Assert.Equal((uint)42, health.ProcessId);
        Assert.IsAssignableFrom<IAgentHealthProbe>(client);
        await server;
    }

    [Fact]
    public async Task ActivationTransfersTheOpaqueWindowHandle()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        Task server = ServeActivationAsync(pipeName);
        await using NamedPipeAgentClient client = new(
            new JsonLineAgentProtocolCodec(),
            pipeName,
            TimeSpan.FromSeconds(2));

        WindowActivation activation = await client.ActivateWindowAsync("0x2A");

        Assert.Equal("0x2A", activation.Handle);
        Assert.Equal("0x10", activation.PreviousHandle);
        Assert.IsAssignableFrom<IWindowActivator>(client);
        await server;
    }

    [Fact]
    public async Task OperationTimeoutReleasesAStalledConnection()
    {
        string pipeName = $"scena.tests.{Guid.NewGuid():N}";
        Task server = ServeWithoutResponseAsync(pipeName);
        await using NamedPipeAgentClient client = new(
            new JsonLineAgentProtocolCodec(),
            pipeName,
            TimeSpan.FromSeconds(2),
            TimeSpan.FromMilliseconds(100));

        Stopwatch elapsed = Stopwatch.StartNew();
        AgentClientException error = await Assert.ThrowsAsync<AgentClientException>(() => client.GetHealthAsync());

        Assert.Contains("timed out", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(2));
        await server.WaitAsync(TimeSpan.FromSeconds(2));
    }

    private static async Task ServeHealthAsync(string pipeName)
    {
        await using NamedPipeServerStream pipe = new(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        await pipe.WaitForConnectionAsync();

        using StreamReader reader = new(pipe, new UTF8Encoding(false), leaveOpen: true);
        await using StreamWriter writer = new(pipe, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };

        string request = await reader.ReadLineAsync() ?? throw new EndOfStreamException();
        using JsonDocument document = JsonDocument.Parse(request);
        JsonElement root = document.RootElement;
        string requestId = root.GetProperty("request_id").GetString()!;
        JsonElement command = root.GetProperty("command");
        Assert.Equal("health", command.GetProperty("type").GetString());
        Assert.False(command.TryGetProperty("expected_response_type", out _));

        string response = JsonSerializer.Serialize(new
        {
            protocol = "scena.agent",
            version = 1,
            request_id = requestId,
            status = "ok",
            payload = new
            {
                type = "health",
                state = "ready",
                process_id = 42,
                protocol_version = 1,
            },
        });
        await writer.WriteLineAsync(response);
        await writer.FlushAsync();
    }

    private static async Task ServeActivationAsync(string pipeName)
    {
        await using NamedPipeServerStream pipe = new(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        await pipe.WaitForConnectionAsync();

        using StreamReader reader = new(pipe, new UTF8Encoding(false), leaveOpen: true);
        await using StreamWriter writer = new(pipe, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };

        string request = await reader.ReadLineAsync() ?? throw new EndOfStreamException();
        using JsonDocument document = JsonDocument.Parse(request);
        JsonElement root = document.RootElement;
        string requestId = root.GetProperty("request_id").GetString()!;
        JsonElement command = root.GetProperty("command");
        Assert.Equal("activate_window", command.GetProperty("type").GetString());
        Assert.Equal("0x2A", command.GetProperty("handle").GetString());
        Assert.False(command.TryGetProperty("expected_response_type", out _));

        string response = JsonSerializer.Serialize(new
        {
            protocol = "scena.agent",
            version = 1,
            request_id = requestId,
            status = "ok",
            payload = new
            {
                type = "activated",
                handle = "0x2A",
                previous_handle = "0x10",
            },
        });
        await writer.WriteLineAsync(response);
        await writer.FlushAsync();
    }

    private static async Task ServeWithoutResponseAsync(string pipeName)
    {
        await using NamedPipeServerStream pipe = new(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        await pipe.WaitForConnectionAsync();

        using StreamReader reader = new(pipe, new UTF8Encoding(false), leaveOpen: true);
        _ = await reader.ReadLineAsync() ?? throw new EndOfStreamException();
        _ = await reader.ReadToEndAsync();
    }
}
