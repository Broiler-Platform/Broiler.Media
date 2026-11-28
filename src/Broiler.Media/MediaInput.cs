// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           6
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=25525E
// Hairs-Human:        PENDING
public sealed class MediaInput : IDisposable
{
    private Stream _stream;
    private bool _disposed;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=718A88
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=5CEE9B
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=3; Fingerprint=D962CE
    // Hairs-Falsified-If: malformed or truncated input to ReadProbePrefixAsync(int, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=1C3447
    // Hairs-Human:        PENDING
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (!LeaveOpen)
            _stream.Dispose();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=0A45A6
    // Hairs-Human:        PENDING
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
