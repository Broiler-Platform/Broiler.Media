// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        13/13
// Exempt:           13
// Human-reviewed:   0/13
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=3D27A0
// Hairs-Human:        PENDING
public sealed class MediaPrefixReplayStream : Stream
{
    private byte[] _prefix;
    private readonly Stream _tail;
    private readonly bool _leaveOpen;
    private int _prefixOffset;
    private int _prefixLength;
    private bool _tailEnded;
    private bool _disposed;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=6E936A
    // Hairs-Human:        PENDING
    public MediaPrefixReplayStream(ReadOnlyMemory<byte> prefix, Stream tail, bool leaveOpen = true)
    {
        _prefix = prefix.ToArray();
        _prefixLength = _prefix.Length;
        _tail = tail ?? throw new ArgumentNullException(nameof(tail));
        if (!tail.CanRead)
            throw new ArgumentException("The replay tail stream must be readable.", nameof(tail));
        
        _leaveOpen = leaveOpen;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=2AFD1B
    // Hairs-Human:        PENDING
    public override bool CanRead => !_disposed && _tail.CanRead;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=23FD2C
    // Hairs-Human:        PENDING
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=2CCA5F
    // Hairs-Human:        PENDING
    public override void Flush()
    {
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=355766
    // Hairs-Human:        PENDING
    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        return Read(buffer.AsSpan(offset, count));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=1FBBF7
    // Hairs-Human:        PENDING
    public override int Read(Span<byte> buffer)
    {
        ThrowIfDisposed();

        int copied = ReadPrefix(buffer);
        if (copied > 0)
            return copied;

        return _tail.Read(buffer);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=DD35E6
    // Hairs-Human:        PENDING
    public override int ReadByte()
    {
        ThrowIfDisposed();

        if (_prefixOffset < _prefixLength)
            return _prefix[_prefixOffset++];

        return _tail.ReadByte();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=A904D6
    // Hairs-Human:        PENDING
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        int copied = ReadPrefix(buffer.Span);
        if (copied > 0)
            return ValueTask.FromResult(copied);

        return _tail.ReadAsync(buffer, cancellationToken);
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=99914E
    // Hairs-Human:        PENDING
    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing && !_leaveOpen)
            _tail.Dispose();

        _disposed = true;
        base.Dispose(disposing);
    }

    // Retain a partially read probe even when cancellation or the input
    // interrupts it. Repeated probes reuse the same prefix and tail stream.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=FD0DCD
    // Hairs-Human:        PENDING
    internal async ValueTask<ReadOnlyMemory<byte>> PeekAsync(int maxBytes, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();
        int remaining = _prefixLength - _prefixOffset;
        if (remaining < maxBytes && !_tailEnded)
        {
            if (_prefixOffset != 0)
            {
                _prefix.AsSpan(_prefixOffset, remaining).CopyTo(_prefix);
                _prefixOffset = 0;
                _prefixLength = remaining;
            }

            if (_prefix.Length < maxBytes)
                Array.Resize(ref _prefix, maxBytes);

            while (_prefixLength < maxBytes)
            {
                int count = await _tail.ReadAsync(_prefix.AsMemory(_prefixLength, maxBytes - _prefixLength), cancellationToken)
                    .ConfigureAwait(false);
                if (count == 0)
                {
                    _tailEnded = true;
                    break;
                }

                _prefixLength += count;
            }

            remaining = _prefixLength;
        }

        // A codec can keep its probe request. Future reads may compact this buffer.
        return _prefix.AsSpan(_prefixOffset, Math.Min(remaining, maxBytes)).ToArray();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=5D39B4
    // Hairs-Human:        PENDING
    private int ReadPrefix(Span<byte> destination)
    {
        int remaining = _prefixLength - _prefixOffset;
        if (remaining <= 0 || destination.Length == 0)
            return 0;

        int count = Math.Min(destination.Length, remaining);
        _prefix.AsSpan(_prefixOffset, count).CopyTo(destination);
        _prefixOffset += count;
        return count;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=0A45A6
    // Hairs-Human:        PENDING
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}

