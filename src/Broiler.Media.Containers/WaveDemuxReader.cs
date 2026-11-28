// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        13/13
// Exempt:           5
// Human-reviewed:   0/13
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  6/10 max
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Parsed RIFF/RF64 WAVE PCM stream format and extent metadata.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=633001
// Hairs-Human:        PENDING
public readonly record struct WaveStreamMetadata(int SampleRate, int Channels, int BitsPerSample,
    int BlockAlign, int ByteRate, long DataByteLength, long TotalFrames);

/// <summary>Reads sample-aligned PCM packets from RIFF/WAVE and RF64/WAVE streams.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=BE26F9
// Hairs-Human:        PENDING
internal sealed class WaveDemuxReader : IDemuxReader
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8058F2
    // Hairs-Human:        PENDING
    private static readonly FourCc Wave = FourCc.FromBytes("WAVE"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=705B7E
    // Hairs-Human:        PENDING
    private static readonly FourCc FormatChunk = FourCc.FromBytes("fmt "u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=72EC07
    // Hairs-Human:        PENDING
    private static readonly FourCc DataChunk = FourCc.FromBytes("data"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=47F163
    // Hairs-Human:        PENDING
    private static readonly DemuxTrackId TrackId = new(1);

    private readonly RiffReader _riff;
    private readonly int _maxFramesPerPacket;
    private long _position;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=154FBE
    // Hairs-Human:        PENDING
    private WaveDemuxReader(RiffReader riff, WaveStreamMetadata metadata, byte[] formatBytes, int maxFramesPerPacket)
    {
        _riff = riff;
        Metadata = metadata;
        _maxFramesPerPacket = maxFramesPerPacket;
        Tracks = Array.AsReadOnly(new[]
        {
            new DemuxTrack(TrackId, MediaKind.Audio, "pcm", new DemuxTimeBase(1, metadata.SampleRate), formatBytes),
        });
    }

    public WaveStreamMetadata Metadata { get; }
    public IReadOnlyList<DemuxTrack> Tracks { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=3B87DF
    // Hairs-Human:        PENDING
    public static async ValueTask<WaveDemuxReader> OpenAsync(Stream stream, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, int maxFramesPerPacket = 4096, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFramesPerPacket);
        cancellationToken.ThrowIfCancellationRequested();

        DemuxLimits effectiveDemux = demuxLimits ?? DemuxLimits.Default;
        RiffReader riff = await RiffReader.OpenAsync(stream, mediaLimits, cancellationToken).ConfigureAwait(false);
        if (riff.FormType != Wave)
            throw ContainerStream.Invalid("Input is not a RIFF/WAVE stream.", 0);

        WaveFormat? format = null;
        byte[]? formatBytes = null;
        while (await riff.ReadChunkAsync(cancellationToken).ConfigureAwait(false) is { } chunk)
        {
            if (chunk.Type == FormatChunk)
            {
                (format, formatBytes) = await ReadFormatAsync(riff, chunk, cancellationToken).ConfigureAwait(false);
            }
            else if (chunk.Type == DataChunk)
            {
                if (format is null || formatBytes is null)
                    throw ContainerStream.Invalid("WAVE data chunk appeared before the fmt chunk.", chunk.HeaderOffset);

                WaveStreamMetadata metadata = CreateMetadata(riff, format.Value, chunk);
                int cappedFrames = Math.Max(1, Math.Min(maxFramesPerPacket,
                    Math.Min(effectiveDemux.MaxPendingPacketBytes, int.MaxValue) / metadata.BlockAlign));
                return new WaveDemuxReader(riff, metadata, formatBytes, cappedFrames);
            }
        }

        throw ContainerStream.Invalid("WAVE stream does not contain a data chunk.", riff.Offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=C23EEF
    // Hairs-Falsified-If: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_position == Metadata.TotalFrames)
            return null;

        int count = (int)Math.Min(_maxFramesPerPacket, Metadata.TotalFrames - _position);
        byte[] bytes = new byte[checked(count * Metadata.BlockAlign)];
        await _riff.ReadPayloadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
        var packet = new DemuxPacket(TrackId, _position, _position, count, true, bytes);
        _position += count;
        return packet;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=0E540E
    // Hairs-Human:        PENDING
    internal static bool TryParseFormat(ReadOnlySpan<byte> fmt, out int sampleRate, out int channels,
        out int bitsPerSample, out int blockAlign, out int byteRate, out string? error, out bool unsupported)
    {
        sampleRate = 0;
        channels = 0;
        bitsPerSample = 0;
        blockAlign = 0;
        byteRate = 0;
        error = null;
        unsupported = false;

        if (fmt.Length < 16)
        {
            error = "WAVE fmt chunk is too small.";
            return false;
        }

        ushort formatTag = BinaryPrimitives.ReadUInt16LittleEndian(fmt[0..2]);
        ushort channelCount = BinaryPrimitives.ReadUInt16LittleEndian(fmt[2..4]);
        uint rate = BinaryPrimitives.ReadUInt32LittleEndian(fmt[4..8]);
        uint bytesPerSecond = BinaryPrimitives.ReadUInt32LittleEndian(fmt[8..12]);
        ushort align = BinaryPrimitives.ReadUInt16LittleEndian(fmt[12..14]);
        ushort depth = BinaryPrimitives.ReadUInt16LittleEndian(fmt[14..16]);

        if (formatTag != 1)
        {
            error = $"Unsupported WAVE format tag {formatTag}.";
            unsupported = true;
            return false;
        }

        if (channelCount == 0 || channelCount > 64)
        {
            error = "WAVE channel count is invalid.";
            return false;
        }

        if (rate == 0 || rate > int.MaxValue)
        {
            error = "WAVE sample rate is invalid.";
            return false;
        }

        if (depth is not (8 or 16 or 24 or 32))
        {
            error = $"Unsupported PCM bit depth {depth}.";
            unsupported = true;
            return false;
        }

        int sourceBytesPerSample = (depth + 7) / 8;
        int expectedBlockAlign = checked(channelCount * sourceBytesPerSample);
        if (align != expectedBlockAlign)
        {
            error = "WAVE block alignment does not match channel count and bit depth.";
            return false;
        }

        long expectedByteRate = (long)rate * align;
        if (expectedByteRate > uint.MaxValue)
        {
            error = "WAVE byte rate exceeds the supported range.";
            return false;
        }

        if (bytesPerSecond != expectedByteRate)
        {
            error = "WAVE byte rate does not match sample rate and block alignment.";
            return false;
        }

        if (bytesPerSecond > int.MaxValue)
        {
            error = "WAVE byte rate exceeds the supported range.";
            return false;
        }

        sampleRate = (int)rate;
        channels = channelCount;
        bitsPerSample = depth;
        blockAlign = align;
        byteRate = (int)bytesPerSecond;
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=64A844
    // Hairs-Falsified-If: malformed or truncated input to ReadFormatAsync(RiffReader, RiffChunk, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static async ValueTask<(WaveFormat Format, byte[] Bytes)> ReadFormatAsync(RiffReader riff, RiffChunk chunk,
        CancellationToken cancellationToken)
    {
        if (chunk.PayloadLength < 16)
            throw ContainerStream.Invalid("WAVE fmt chunk is too small.", chunk.HeaderOffset);

        byte[] fmt = new byte[16];
        await riff.ReadPayloadExactlyAsync(fmt, cancellationToken).ConfigureAwait(false);
        if (!TryParseFormat(fmt, out int sampleRate, out int channels, out int bitsPerSample, out int blockAlign,
                out int byteRate, out string? error, out bool unsupported))
        {
            throw unsupported
                ? new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, error!, byteOffset: chunk.PayloadOffset))
                : ContainerStream.Invalid(error!, chunk.PayloadOffset);
        }

        return (new WaveFormat(sampleRate, channels, bitsPerSample, blockAlign, byteRate), fmt);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=69C9C6
    // Hairs-Human:        PENDING
    private static WaveStreamMetadata CreateMetadata(RiffReader riff, WaveFormat format, RiffChunk chunk)
    {
        long dataByteLength = chunk.PayloadLength;
        if (dataByteLength % format.BlockAlign != 0)
            throw ContainerStream.Invalid("WAVE data chunk contains a partial audio frame.", chunk.HeaderOffset);

        long totalFrames = dataByteLength / format.BlockAlign;
        if (riff.DeclaredSampleFrames is long declared && declared != totalFrames)
            throw ContainerStream.Invalid("RF64 sample count disagrees with PCM data.", chunk.HeaderOffset);

        return new WaveStreamMetadata(format.SampleRate, format.Channels, format.BitsPerSample,
            format.BlockAlign, format.ByteRate, dataByteLength, totalFrames);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=22143C
    // Hairs-Human:        PENDING
    private readonly record struct WaveFormat(int SampleRate, int Channels, int BitsPerSample, int BlockAlign, int ByteRate);
}
