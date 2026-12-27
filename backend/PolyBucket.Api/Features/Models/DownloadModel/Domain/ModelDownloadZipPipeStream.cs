using System.IO.Pipelines;

namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public sealed class ModelDownloadZipPipeStream : Stream
{
    private readonly PipeReader _reader;
    private readonly Stream _inner;
    private readonly Task _writeTask;
    private bool _disposed;

    public ModelDownloadZipPipeStream(PipeReader reader, Task writeTask)
    {
        _reader = reader;
        _writeTask = writeTask;
        _inner = reader.AsStream(leaveOpen: true);
    }

    public override bool CanRead => _inner.CanRead;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() => _inner.Flush();

    public override Task FlushAsync(CancellationToken cancellationToken) => _inner.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        _inner.ReadAsync(buffer, offset, count, cancellationToken);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        _inner.ReadAsync(buffer, cancellationToken);

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _inner.Dispose();
            _reader.Complete();
        }

        _disposed = true;
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await _inner.DisposeAsync();
        await _reader.CompleteAsync();
        try
        {
            await _writeTask.ConfigureAwait(false);
        }
        catch
        {
        }

        _disposed = true;
        await base.DisposeAsync();
    }
}