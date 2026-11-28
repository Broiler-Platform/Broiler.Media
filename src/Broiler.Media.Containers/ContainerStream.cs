// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           4
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=8FC8EB
// Hairs-Human:        PENDING
internal sealed class ContainerStream
{
    private readonly Stream _stream;
    private readonly long _maxBytes;
    private byte[]? _discard;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=67A997
    // Hairs-Human:        PENDING
    public ContainerStream(Stream stream, MediaLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
            throw new ArgumentException("Container input streams must be readable.", nameof(stream));

        _stream = stream;
        _maxBytes = (limits ?? MediaLimits.Default).MaxEncodedBytes;
    }

    public long Offset { get; private set; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=70FA09
    // Hairs-Human:        PENDING
    public long? Available => _stream.CanSeek ? Math.Max(0, _stream.Length - _stream.Position) : null;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=6C4A2A
    // Hairs-Human:        PENDING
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
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; Fingerprint=8034B9
    // Hairs-Falsified-If: malformed or truncated input to ReadUpToAsync(Memory<byte>, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=1071E7
    // Hairs-Human:        PENDING
    public async ValueTask<bool> TryReadExactlyAsync(Memory<byte> buffer, string context,
        CancellationToken cancellationToken)
    {
        int read = await ReadUpToAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (read == 0)
            return false;

        await ReadExactlyAsync(buffer[read..], context, cancellationToken).ConfigureAwait(false);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=A8B849
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=E2E0B4
    // Hairs-Human:        PENDING
    public async ValueTask SkipToEndAsync(CancellationToken cancellationToken)
    {
        byte[] discard = _discard ??= new byte[8192];
        while (await ReadUpToAsync(discard, cancellationToken).ConfigureAwait(false) != 0) { }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=906117
    // Hairs-Human:        PENDING
    public void RequireBudget(long length)
    {
        if (length > _maxBytes - Offset)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded,
                "Container exceeds the configured encoded-byte limit.", byteOffset: Offset));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=B854A7
    // Hairs-Human:        PENDING
    public static MediaException Invalid(string message, long offset) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, byteOffset: offset));
}
