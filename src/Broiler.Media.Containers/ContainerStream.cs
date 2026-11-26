using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

internal sealed class ContainerStream
{
    private readonly Stream _stream;
    private readonly long _maxBytes;
    private byte[]? _discard;

    public ContainerStream(Stream stream, MediaLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
            throw new ArgumentException("Container input streams must be readable.", nameof(stream));

        _stream = stream;
        _maxBytes = (limits ?? MediaLimits.Default).MaxEncodedBytes;
    }

    public long Offset { get; private set; }

    public long? Available => _stream.CanSeek ? Math.Max(0, _stream.Length - _stream.Position) : null;

    public async ValueTask ReadExactlyAsync(Memory<byte> buffer, string context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RequireBudget(buffer.Length);
        while (!buffer.IsEmpty)
        {
            int read = await _stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
                throw Invalid($"Truncated {context}.", Offset);

            Offset += read;
            buffer = buffer[read..];
        }
    }

    // Used at an implicit EOF boundary. One byte of lookahead distinguishes exact-budget EOF
    // on a forward-only stream from input that exceeds the budget.
    public async ValueTask<int> ReadUpToAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (buffer.IsEmpty)
            return 0;

        long? available = Available;
        if (available == 0)
            return 0;

        long remaining = _maxBytes - Offset;
        if (remaining == 0)
        {
            if (available is not null)
                RequireBudget(1);

            byte[] lookahead = new byte[1];
            RequireBudget(await _stream.ReadAsync(lookahead.AsMemory(), cancellationToken).ConfigureAwait(false));
            return 0;
        }

        int count = (int)Math.Min(buffer.Length, remaining);
        int read = await _stream.ReadAsync(buffer[..count], cancellationToken).ConfigureAwait(false);
        Offset += read;
        return read;
    }

    public async ValueTask<bool> TryReadExactlyAsync(Memory<byte> buffer, string context,
        CancellationToken cancellationToken)
    {
        int read = await ReadUpToAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (read == 0)
            return false;

        await ReadExactlyAsync(buffer[read..], context, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async ValueTask SkipAsync(long length, string context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RequireBudget(length);
        if (length == 0)
            return;

        if (Available is long available)
        {
            if (length > available)
                throw Invalid($"Truncated {context}.", Offset + available);

            _stream.Seek(length, SeekOrigin.Current);
            Offset += length;
            return;
        }

        byte[] discard = _discard ??= new byte[8192];
        while (length > 0)
        {
            int count = (int)Math.Min(length, discard.Length);
            await ReadExactlyAsync(discard.AsMemory(0, count), context, cancellationToken).ConfigureAwait(false);
            length -= count;
        }
    }

    public async ValueTask SkipToEndAsync(CancellationToken cancellationToken)
    {
        byte[] discard = _discard ??= new byte[8192];
        while (await ReadUpToAsync(discard, cancellationToken).ConfigureAwait(false) != 0) { }
    }

    public void RequireBudget(long length)
    {
        if (length > _maxBytes - Offset)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded,
                "Container exceeds the configured encoded-byte limit.", byteOffset: Offset));
    }

    public static MediaException Invalid(string message, long offset) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, byteOffset: offset));
}
