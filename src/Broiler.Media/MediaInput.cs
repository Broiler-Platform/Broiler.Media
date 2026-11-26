using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

public sealed class MediaInput : IDisposable
{
    private Stream _stream;
    private bool _disposed;

    public MediaInput(Stream stream, MediaSourceHints? hints = null, bool leaveOpen = true)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        if (!stream.CanRead)
            throw new ArgumentException("Media input streams must be readable.", nameof(stream));

        Hints = hints ?? MediaSourceHints.Empty;
        LeaveOpen = leaveOpen;
    }

    public Stream Stream => _stream;
    public MediaSourceHints Hints { get; }
    public bool LeaveOpen { get; }

    public MediaPrefixReplayStream CreateReplayStream(ReadOnlyMemory<byte> prefix, bool leaveOpen = true)
    {
        ThrowIfDisposed();
        return new MediaPrefixReplayStream(prefix, Stream, leaveOpen);
    }

    /// <summary>
    /// Reads up to <paramref name="maxBytes"/> from the input without advancing its visible position.
    /// Seekable streams restore their position; non-seekable streams buffer the prefix in a replay stream.
    /// </summary>
    public ValueTask<ReadOnlyMemory<byte>> PeekPrefixAsync(int maxBytes, CancellationToken cancellationToken = default) =>
        ReadProbePrefixAsync(maxBytes, cancellationToken);

    internal async ValueTask<ReadOnlyMemory<byte>> ReadProbePrefixAsync(int maxBytes, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        if (!_stream.CanSeek)
        {
            if (_stream is not MediaPrefixReplayStream replay)
            {
                replay = new MediaPrefixReplayStream(ReadOnlyMemory<byte>.Empty, _stream, LeaveOpen);
                _stream = replay;
            }

            return await replay.PeekAsync(maxBytes, cancellationToken).ConfigureAwait(false);
        }

        long position = _stream.Position;
        var buffer = new byte[maxBytes];
        try
        {
            int count = await _stream.ReadAtLeastAsync(buffer, maxBytes, false, cancellationToken)
                .ConfigureAwait(false);
            return buffer.AsMemory(0, count);
        }
        finally
        {
            _stream.Position = position;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (!LeaveOpen)
            _stream.Dispose();
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
