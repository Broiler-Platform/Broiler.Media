using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Parsed RIFF/RF64 WAVE PCM stream format and extent metadata.</summary>
public readonly record struct WaveStreamMetadata(int SampleRate, int Channels, int BitsPerSample,
    int BlockAlign, int ByteRate, long DataByteLength, long TotalFrames);

/// <summary>Reads sample-aligned PCM packets from RIFF/WAVE and RF64/WAVE streams.</summary>
internal sealed class WaveDemuxReader : IDemuxReader
{
    private static readonly FourCc Wave = FourCc.FromBytes("WAVE"u8);
    private static readonly FourCc FormatChunk = FourCc.FromBytes("fmt "u8);
    private static readonly FourCc DataChunk = FourCc.FromBytes("data"u8);
    private static readonly DemuxTrackId TrackId = new(1);

    private readonly RiffReader _riff;
    private readonly int _maxFramesPerPacket;
    private long _position;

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

    private readonly record struct WaveFormat(int SampleRate, int Channels, int BitsPerSample, int BlockAlign, int ByteRate);
}
