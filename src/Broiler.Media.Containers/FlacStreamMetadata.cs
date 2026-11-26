using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Native or Ogg FLAC stream parameters. Zero encoded sizes or sample count indicate unknown values.</summary>
public readonly record struct FlacStreamInfo(int MinimumBlockSize, int MaximumBlockSize, int MinimumFrameSize,
    int MaximumFrameSize, int SampleRate, int Channels, int BitsPerSample, long TotalSamples,
    ReadOnlyMemory<byte> Md5);

public readonly record struct FlacSeekPoint(long SampleIndex, long FrameOffset, int FrameSamples);

/// <summary>Selected native FLAC metadata. Seek offsets are relative to the first frame.</summary>
public sealed record FlacStreamMetadata(FlacStreamInfo StreamInfo, string? Vendor, IReadOnlyList<string> Comments,
    IReadOnlyList<FlacSeekPoint> SeekPoints)
{
    public static async ValueTask<FlacStreamMetadata> ReadAsync(Stream stream, MediaLimits? mediaLimits = null,
        CancellationToken cancellationToken = default)
    {
        FlacMetadataReader reader = await FlacMetadataReader.OpenAsync(stream, mediaLimits, cancellationToken).ConfigureAwait(false);
        return (await ReadAsync(reader, DemuxLimits.Default, cancellationToken).ConfigureAwait(false)).Metadata;
    }

    internal static async ValueTask<(FlacStreamMetadata Metadata, byte[] Configuration)> ReadAsync(
        FlacMetadataReader reader, DemuxLimits limits, CancellationToken ct)
    {
        FlacStreamInfo info = default;
        byte[] configuration = [];
        string? vendor = null;
        IReadOnlyList<string> comments = [];
        IReadOnlyList<FlacSeekPoint> seek = [];
        bool hasSeek = false;
        int bytes = 0, entries = 0;
        while (await reader.ReadBlockAsync(ct).ConfigureAwait(false) is { } block)
        {
            if (block.PayloadLength + 4 > limits.MaxMetadataBytes - bytes || ++entries > limits.MaxIndexEntries)
                throw FlacFrameParser.Limit("FLAC metadata limit exceeded.", block.PayloadOffset);
            bytes += block.PayloadLength + 4;
            if (block.Type is not (0 or 3 or 4))
                continue;

            var payload = new byte[block.PayloadLength];
            await reader.ReadPayloadExactlyAsync(payload, ct).ConfigureAwait(false);
            if (block.Type == 0)
            {
                configuration = payload;
                info = ParseStreamInfo(payload, block.PayloadOffset);
            }
            else if (block.Type == 3 && !hasSeek)
            {
                seek = ReadSeekTable(payload, info, limits.MaxIndexEntries, block.PayloadOffset, ct);
                hasSeek = true;
            }
            else if (block.Type == 4 && vendor is null)
            {
                (vendor, comments) = ParseComments(payload, limits.MaxIndexEntries, block.PayloadOffset, ct);
            }
            else
            {
                throw ContainerStream.Invalid("Duplicate FLAC metadata block.", block.PayloadOffset);
            }
        }
        return (new FlacStreamMetadata(info, vendor, comments, seek), configuration);
    }

    internal static FlacStreamInfo ParseStreamInfo(ReadOnlySpan<byte> payload, long offset)
    {
        if (payload.Length != 34)
            throw ContainerStream.Invalid("Invalid FLAC STREAMINFO length.", offset);
        int minimumBlock = BinaryPrimitives.ReadUInt16BigEndian(payload);
        int maximumBlock = BinaryPrimitives.ReadUInt16BigEndian(payload[2..]);
        int minimumFrame = Read24(payload[4..]);
        int maximumFrame = Read24(payload[7..]);
        ulong packed = BinaryPrimitives.ReadUInt64BigEndian(payload[10..]);
        int rate = (int)(packed >> 44);
        int channels = (int)((packed >> 41) & 7) + 1;
        int bits = (int)((packed >> 36) & 31) + 1;
        if (minimumBlock < 16 || maximumBlock < minimumBlock ||
            (maximumFrame != 0 && maximumFrame < minimumFrame) || rate == 0 || bits < 4)
            throw ContainerStream.Invalid("Invalid FLAC STREAMINFO fields.", offset);
        return new FlacStreamInfo(minimumBlock, maximumBlock, minimumFrame, maximumFrame, rate, channels, bits,
            (long)(packed & 0xfffffffffUL), payload[18..].ToArray());
    }

    internal static (string Vendor, IReadOnlyList<string> Comments) ParseComments(ReadOnlySpan<byte> data,
        int maxEntries, long offset, CancellationToken ct)
    {
        string vendor = ReadString(ref data, offset);
        if (data.Length < 4)
            throw ContainerStream.Invalid("Truncated FLAC comment count.", offset);
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(data);
        data = data[4..];
        if (count > data.Length / 4)
            throw ContainerStream.Invalid("FLAC comments cross the metadata block boundary.", offset);
        if (count > maxEntries)
            throw FlacFrameParser.Limit("FLAC comment entry limit exceeded.", offset);
        var comments = new string[(int)count];
        for (int i = 0; i < comments.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            comments[i] = ReadString(ref data, offset);
        }
        if (!data.IsEmpty)
            throw ContainerStream.Invalid("Unexpected bytes after FLAC comments.", offset);
        return (vendor, Array.AsReadOnly(comments));
    }

    private static string ReadString(ref ReadOnlySpan<byte> data, long offset)
    {
        if (data.Length < 4 || BinaryPrimitives.ReadUInt32LittleEndian(data) > data.Length - 4)
            throw ContainerStream.Invalid("Truncated FLAC comment string.", offset);
        int length = BinaryPrimitives.ReadInt32LittleEndian(data);
        string value = Encoding.UTF8.GetString(data.Slice(4, length));
        data = data[(4 + length)..];
        return value;
    }

    private static IReadOnlyList<FlacSeekPoint> ReadSeekTable(ReadOnlySpan<byte> payload, FlacStreamInfo info,
        int maxEntries, long offset, CancellationToken ct)
    {
        if (payload.Length % 18 != 0)
            throw ContainerStream.Invalid("Invalid FLAC SEEKTABLE length.", offset);
        if (payload.Length / 18 > maxEntries)
            throw FlacFrameParser.Limit("FLAC seek entry limit exceeded.", offset);
        var entries = new List<FlacSeekPoint>();
        long lastSample = -1, lastOffset = -1;
        bool placeholder = false;
        for (int i = 0; i < payload.Length; i += 18)
        {
            ct.ThrowIfCancellationRequested();
            ulong sample = BinaryPrimitives.ReadUInt64BigEndian(payload[i..]);
            if (sample == ulong.MaxValue)
            {
                placeholder = true;
                continue;
            }
            ulong position = BinaryPrimitives.ReadUInt64BigEndian(payload[(i + 8)..]);
            int frames = BinaryPrimitives.ReadUInt16BigEndian(payload[(i + 16)..]);
            if (placeholder || sample > 0xfffffffffUL || (long)sample <= lastSample || frames == 0 ||
                (info.TotalSamples != 0 && (long)sample >= info.TotalSamples) ||
                position > long.MaxValue || (long)position <= lastOffset)
                throw ContainerStream.Invalid("Invalid or unordered FLAC seek point.", offset + i);
            lastSample = (long)sample;
            lastOffset = (long)position;
            entries.Add(new FlacSeekPoint(lastSample, lastOffset, frames));
        }
        return entries.AsReadOnly();
    }

    private static int Read24(ReadOnlySpan<byte> data) => (data[0] << 16) | (data[1] << 8) | data[2];
}
