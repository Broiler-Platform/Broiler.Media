// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   19
// Annotated:        19/19
// Exempt:           13
// Human-reviewed:   0/19
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  2/10 max
// Unverified:       19
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers.Mp3;

// Hairs-AI:           Origin=AI; Spec=ISO/IEC-11172-3,ID3v2.4; IP=Low; Security=High; Resources=2; CS=8; CL=4; Fingerprint=D2D9D4
// Hairs-Falsified-If: a declared metadata or free-format frame size causes an allocation proportional to unvalidated input
// Hairs-Human:        PENDING
/// <summary>Reads MPEG Layer III frames and skips leading and trailing ID3 tags.</summary>
/// <remarks>The caller owns the stream. Complete each operation before starting another.</remarks>
public sealed class Mp3FrameReader
{
    /// <summary>The largest supported free-format frame, including padding.</summary>
    public const int MaximumFreeFormatFrameLength = Mp3FrameProbe.MaxFreeBaseLength + 1;

    private const int FreeSearchChunk = 256;

    private readonly Stream _stream;
    private readonly MediaLimits _limits;
    private readonly byte[] _buffer = new byte[Mp3FrameProbe.MaxLookahead];
    private int _start;
    private int _end;
    private long _offset;
    private bool _eof;
    private Mp3FrameHeader? _firstHeader;
    private int _freeBaseLength;
    private int? _inspectionMetadataBytes;
    internal Mp3Id3Text Id3Text { get; private set; } = new(null, null, null);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E4FB26
    // Hairs-Human:        PENDING
    public Mp3FrameReader(Stream stream, MediaLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
            throw new ArgumentException("MP3 input streams must be readable.", nameof(stream));

        _stream = stream;
        _limits = limits ?? MediaLimits.Default;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=B2382E
    // Hairs-Human:        PENDING
    internal Mp3FrameReader(Stream stream, MediaLimits? limits, int inspectionMetadataBytes) : this(stream, limits) =>
        _inspectionMetadataBytes = inspectionMetadataBytes;

    /// <summary>Probes an encoded prefix for Layer III frame headers, optionally using source hints.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=B62E54
    // Hairs-Human:        PENDING
    public static MediaProbeResult Probe(ReadOnlySpan<byte> prefix, MediaSourceHints? hints = null)
    {
        MediaProbeResult result = Mp3FrameProbe.Probe(prefix);
        if (!result.IsMatch && hints is not null && HasMp3Hint(hints) &&
            Mp3Id3Tag.TryParse(prefix, out Mp3Id3Tag tag) && tag.TotalLength >= prefix.Length)
        {
            return MediaProbeResult.Match(MediaKind.Audio, MediaProbeConfidence.Low, "MP3", "audio/mpeg",
                Mp3Id3Tag.HeaderSize, "An MP3 hint accompanies an ID3v2 tag covering the probe prefix.");
        }

        return result;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=59677C
    // Hairs-Human:        PENDING
    private int Available => _end - _start;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F60BE2
    // Hairs-Human:        PENDING
    private ReadOnlySpan<byte> Buffered => _buffer.AsSpan(_start, Available);

    // Offsets are relative to the beginning of this input, including skipped tags.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8B2085
    // Hairs-Human:        PENDING
    public async ValueTask<Mp3Frame?> ReadFrameAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_firstHeader is null)
        {
            while (await FillAsync(3, cancellationToken).ConfigureAwait(false) && Mp3Id3Tag.StartsId3v2(Buffered))
                await SkipId3v2Async(cancellationToken, leading: true).ConfigureAwait(false);

            _firstHeader = await FindFirstFrameAsync(cancellationToken).ConfigureAwait(false);
        }

        bool hasHeaderBytes = await FillAsync(Mp3FrameHeader.Size, cancellationToken).ConfigureAwait(false);
        if (Available == 0)
            return null;

        if (Mp3Id3Tag.StartsTrailingTag(Buffered))
        {
            await ReadTrailingTagsAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        if (!hasHeaderBytes)
            throw Invalid("Truncated MP3 frame header.", _offset);

        if (!Mp3FrameProbe.TryGetCompatibleHeader(Buffered, _firstHeader.Value, out Mp3FrameHeader header))
            throw Invalid("Invalid or incompatible MP3 frame header.", _offset);

        int length = header.FrameLength ?? _freeBaseLength + header.Padding;
        if (length < header.MainDataOffset)
            throw Invalid("MP3 frame is too short for its side information.", _offset);

        RequireBudget(length);
        if (!await FillAsync(length, cancellationToken).ConfigureAwait(false))
            throw Invalid("Truncated MP3 frame payload.", _offset);

        var frame = new Mp3Frame(_offset, header, Buffered[..length].ToArray());
        Consume(length);
        return frame;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1C1E8A
    // Hairs-Human:        PENDING
    private async ValueTask<Mp3FrameHeader> FindFirstFrameAsync(CancellationToken cancellationToken)
    {
        long searchStart = _offset;
        long? truncatedFrame = null;
        for (int skipped = 0; skipped < _limits.MaxProbeBytes; skipped++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await FillAsync(Mp3FrameHeader.Size, cancellationToken).ConfigureAwait(false))
                break;

            if (Mp3FrameHeader.TryParse(Buffered, out Mp3FrameHeader header))
            {
                if (header.FrameLength is int length)
                {
                    await FillAsync(length + Mp3FrameHeader.Size, cancellationToken).ConfigureAwait(false);
                    if (Available >= length &&
                        (Mp3FrameProbe.TryGetCompatibleHeader(Buffered[length..], header, out _) || IsTerminalAt(length)))
                    {
                        return header;
                    }

                    if (Available < length)
                        truncatedFrame ??= _offset;
                }
                else
                {
                    int baseLength = await FindFreeSpacingAsync(header, cancellationToken).ConfigureAwait(false);
                    if (baseLength != 0)
                    {
                        _freeBaseLength = baseLength;
                        return header;
                    }
                }
            }

            Consume(1);
        }

        if (_offset - searchStart >= _limits.MaxProbeBytes)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "MP3 synchronization search limit exceeded.", byteOffset: _offset));

        if (truncatedFrame is long offset)
            throw Invalid("Truncated MP3 frame payload.", offset);

        throw Invalid("No complete MP3 frame found.", searchStart);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=EC01F6
    // Hairs-Human:        PENDING
    private async ValueTask<int> FindFreeSpacingAsync(Mp3FrameHeader header, CancellationToken cancellationToken)
    {
        int last = Mp3FrameProbe.MaxFreeBaseLength + header.Padding;
        for (int next = header.MainDataOffset; next <= last; next++)
        {
            int headerEnd = next + Mp3FrameHeader.Size;
            if (Available < headerEnd)
            {
                await FillAsync(Math.Min(last + Mp3FrameHeader.Size, headerEnd + FreeSearchChunk - 1), cancellationToken)
                    .ConfigureAwait(false);
                if (Available < headerEnd)
                    break;
            }

            if (!Mp3FrameProbe.TryGetFreeSpacing(header, Buffered[next..], next, out int third))
                continue;

            int baseLength = next - header.Padding;
            await FillAsync(third + Mp3FrameHeader.Size, cancellationToken).ConfigureAwait(false);
            if (Available >= third &&
                (Mp3FrameProbe.IsFreeFrameAt(Buffered[third..], header, baseLength) || IsTerminalAt(third)))
            {
                return baseLength;
            }
        }

        return 0;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=37B7ED
    // Hairs-Human:        PENDING
    private bool IsTerminalAt(int offset) =>
        (_eof && Available == offset) || Mp3Id3Tag.StartsTrailingTag(Buffered[offset..]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=5908C7
    // Hairs-Human:        PENDING
    private async ValueTask SkipId3v2Async(CancellationToken cancellationToken, bool leading = false)
    {
        long tagOffset = _offset;
        if (!await FillAsync(Mp3Id3Tag.HeaderSize, cancellationToken).ConfigureAwait(false))
            throw Invalid("Truncated ID3v2 header.", tagOffset);

        if (!Mp3Id3Tag.TryParse(Buffered, out Mp3Id3Tag tag))
            throw Invalid("Invalid ID3v2 header.", tagOffset);

        RequireBudget(tag.TotalLength);
        int version = Buffered[3], flags = Buffered[5];
        byte[]? header = tag.HasFooter ? Buffered[..Mp3Id3Tag.HeaderSize].ToArray() : null;
        Consume(Mp3Id3Tag.HeaderSize);
        if (leading && _inspectionMetadataBytes is int budget)
        {
            if (tag.BodyLength > budget)
                throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "MP3 inspection tag budget exceeded.", byteOffset: tagOffset));
            _inspectionMetadataBytes = budget - tag.BodyLength;
            var body = new byte[tag.BodyLength];
            for (int index = 0; index < body.Length;)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(body.Length - index, _buffer.Length);
                if (!await FillAsync(count, cancellationToken).ConfigureAwait(false))
                    throw Invalid("Truncated ID3v2 tag.", _offset + Available);
                Buffered[..count].CopyTo(body.AsSpan(index));
                Consume(count);
                index += count;
            }
            Id3Text = Id3Text.Read(version, flags, body, tagOffset, cancellationToken);
        }
        else
        {
            await SkipAsync(tag.BodyLength, "ID3v2 tag", cancellationToken).ConfigureAwait(false);
        }
        if (header is null)
            return;

        if (!await FillAsync(Mp3Id3Tag.HeaderSize, cancellationToken).ConfigureAwait(false))
            throw Invalid("Truncated ID3v2 footer.", _offset);

        if (!Mp3Id3Tag.FooterMatches(header, Buffered[..Mp3Id3Tag.HeaderSize]))
            throw Invalid("Invalid ID3v2 footer.", _offset);

        Consume(Mp3Id3Tag.HeaderSize);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B2FE9E
    // Hairs-Human:        PENDING
    private async ValueTask ReadTrailingTagsAsync(CancellationToken cancellationToken)
    {
        while (await FillAsync(3, cancellationToken).ConfigureAwait(false))
        {
            if (Mp3Id3Tag.StartsId3v2(Buffered))
                await SkipId3v2Async(cancellationToken).ConfigureAwait(false);
            else if (Mp3Id3Tag.StartsId3v1(Buffered))
                await SkipAsync(Mp3Id3Tag.Id3v1Size, "ID3v1 tag", cancellationToken).ConfigureAwait(false);
            else
                break;
        }

        if (Available != 0)
            throw Invalid("Unexpected data after MP3 trailing tags.", _offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F9E329
    // Hairs-Human:        PENDING
    private async ValueTask SkipAsync(int length, string description, CancellationToken cancellationToken)
    {
        RequireBudget(length);
        while (length > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int chunk = Math.Min(length, _buffer.Length);
            if (!await FillAsync(chunk, cancellationToken).ConfigureAwait(false))
                throw Invalid($"Truncated {description}.", _offset + Available);

            Consume(chunk);
            length -= chunk;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2A1DD5
    // Hairs-Human:        PENDING
    private async ValueTask<bool> FillAsync(int count, CancellationToken cancellationToken)
    {
        if (Available >= count || _eof)
            return Available >= count;

        if (count > _buffer.Length - _start)
        {
            int buffered = Available;
            Buffered.CopyTo(_buffer);
            _start = 0;
            _end = buffered;
        }

        while (Available < count)
        {
            long remaining = _limits.MaxEncodedBytes - _offset - Available;
            // A one-byte read distinguishes exact-budget EOF on forward-only input.
            // That byte never enters the buffer if it would exceed the budget.
            if (remaining == 0)
            {
                if (await _stream.ReadAsync(_buffer.AsMemory(_end, 1), cancellationToken).ConfigureAwait(false) != 0)
                    throw EncodedLimitExceeded();
            }
            else
            {
                int requested = (int)Math.Min(count - Available, remaining);
                int read = await _stream.ReadAsync(_buffer.AsMemory(_end, requested), cancellationToken).ConfigureAwait(false);
                if (read != 0)
                {
                    _end += read;
                    continue;
                }
            }

            _eof = true;
            break;
        }

        return Available >= count;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4782EC
    // Hairs-Human:        PENDING
    private void Consume(int count)
    {
        _start += count;
        _offset += count;
        if (_start == _end)
            _start = _end = 0;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8BAED0
    // Hairs-Human:        PENDING
    private void RequireBudget(int count)
    {
        if (count > _limits.MaxEncodedBytes - _offset)
            throw EncodedLimitExceeded();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=5F8730
    // Hairs-Human:        PENDING
    private MediaException EncodedLimitExceeded() =>
        new(new MediaError(MediaErrorCode.LimitExceeded, "MP3 encoded byte limit exceeded.", byteOffset: _limits.MaxEncodedBytes));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=270EA9
    // Hairs-Human:        PENDING
    private static bool HasMp3Hint(MediaSourceHints hints) =>
        string.Equals(hints.FileExtension?.TrimStart('.'), "mp3", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(hints.MimeType, "audio/mpeg", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(hints.MimeType, "audio/mp3", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(hints.MimeType, "audio/x-mp3", StringComparison.OrdinalIgnoreCase);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2774DE
    // Hairs-Human:        PENDING
    private static MediaException Invalid(string message, long offset) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, byteOffset: offset));
}
