using System.IO.Pipes;
using System.Text;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Codec;
using Scena.AgentControl.Commands;
using Scena.AgentControl.Protocol;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Client;

public sealed class NamedPipeAgentClient :
    IAgentHealthProbe,
    IDesktopSnapshotReader,
    IWindowActivator,
    IWindowMover,
    IWindowVisibility,
    IDisposable,
    IAsyncDisposable
{
    private readonly IAgentProtocolCodec _codec;
    private readonly string _pipeName;
    private readonly TimeSpan _connectionTimeout;
    private readonly TimeSpan _operationTimeout;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private NamedPipeClientStream? _pipe;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public NamedPipeAgentClient(IAgentProtocolCodec codec)
        : this(codec, AgentProtocol.PipeName, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2))
    {
    }

    public NamedPipeAgentClient(IAgentProtocolCodec codec, string pipeName, TimeSpan connectionTimeout)
        : this(codec, pipeName, connectionTimeout, TimeSpan.FromSeconds(2))
    {
    }

    public NamedPipeAgentClient(
        IAgentProtocolCodec codec,
        string pipeName,
        TimeSpan connectionTimeout,
        TimeSpan operationTimeout)
    {
        ArgumentNullException.ThrowIfNull(codec);
        ArgumentException.ThrowIfNullOrWhiteSpace(pipeName);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(connectionTimeout, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(operationTimeout, TimeSpan.Zero);

        _codec = codec;
        _pipeName = pipeName;
        _connectionTimeout = connectionTimeout;
        _operationTimeout = operationTimeout;
    }

    public Task<AgentHealth> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync(new HealthCommand(), cancellationToken);

    public Task<DesktopSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        SendAsync(new SnapshotCommand(), cancellationToken);

    public Task<WindowActivation> ActivateWindowAsync(string handle, CancellationToken cancellationToken = default)
    {
        return SendAsync(new ActivateWindowCommand(handle), cancellationToken);
    }

    public Task<WindowMovement> MoveWindowAsync(
        string handle,
        WindowBounds bounds,
        CancellationToken cancellationToken = default) =>
        SendAsync(new MoveWindowCommand(handle, bounds), cancellationToken);

    public Task<WindowMovementBatch> MoveWindowsAsync(
        IReadOnlyList<WindowMoveRequest> windows,
        CancellationToken cancellationToken = default) =>
        SendAsync(new MoveWindowsCommand(windows), cancellationToken);

    public Task<WindowHidden> HideWindowAsync(
        string handle,
        CancellationToken cancellationToken = default) =>
        SendAsync(new HideWindowCommand(handle), cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await ResetConnectionAsync().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    public void Dispose()
    {
        _writer?.Dispose();
        _reader?.Dispose();
        _pipe?.Dispose();
        _gate.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task<TResponse> SendAsync<TResponse>(
        IAgentCommand<TResponse> command,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_operationTimeout);
        try
        {
            await EnsureConnectedAsync(timeout.Token).ConfigureAwait(false);

            string requestId = Guid.NewGuid().ToString("N");
            string request = _codec.EncodeRequest(command, requestId);

            await _writer!.WriteLineAsync(request.AsMemory(), timeout.Token).ConfigureAwait(false);
            await _writer.FlushAsync(timeout.Token).ConfigureAwait(false);

            string? response = await _reader!.ReadLineAsync(timeout.Token).ConfigureAwait(false);
            if (response is null)
            {
                throw new EndOfStreamException("The agent closed the named pipe without a response.");
            }

            return _codec.DecodePayload(response, requestId, command);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            await ResetConnectionAsync().ConfigureAwait(false);
            throw new AgentClientException("The Scena agent operation timed out.", error);
        }
        catch (Exception error) when (error is IOException or TimeoutException or EndOfStreamException)
        {
            await ResetConnectionAsync().ConfigureAwait(false);
            throw new AgentClientException("The Scena agent is not reachable.", error);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_pipe?.IsConnected is true)
        {
            return;
        }

        await ResetConnectionAsync().ConfigureAwait(false);

        _pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_connectionTimeout);

        try
        {
            await _pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Timed out while connecting to the Scena agent.", error);
        }

        _reader = new StreamReader(_pipe, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        _writer = new StreamWriter(_pipe, new UTF8Encoding(false), leaveOpen: true)
        {
            NewLine = "\n",
        };
    }

    private async ValueTask ResetConnectionAsync()
    {
        if (_writer is not null)
        {
            await _writer.DisposeAsync().ConfigureAwait(false);
            _writer = null;
        }

        _reader?.Dispose();
        _reader = null;

        if (_pipe is not null)
        {
            await _pipe.DisposeAsync().ConfigureAwait(false);
            _pipe = null;
        }
    }
}
