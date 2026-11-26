using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers.Mp3;

public sealed record Mp3Id3Text(string? Title, string? Artist, string? Album)
{
    internal Mp3Id3Text Read(int version, int flags, ReadOnlySpan<byte> bytes, long offset, CancellationToken ct)
    {
        if (version == 2 && (flags & 0x40) != 0)
            return this; // ID3v2.2 compression is unsupported.
        if (version < 4 && (flags & 0x80) != 0)
            bytes = Deunsynchronize(bytes);
        if (version >= 3 && (flags & 0x40) != 0)
        {
            if (bytes.Length < 4)
                throw ContainerStream.Invalid("Truncated ID3v2 extended header.", offset);
            long size = version == 4 ? SyncSafe(bytes[..4], offset) : BinaryPrimitives.ReadUInt32BigEndian(bytes) + 4L;
            if (size < 6 || size > bytes.Length)
                throw ContainerStream.Invalid("Invalid ID3v2 extended header size.", offset);
            bytes = bytes[(int)size..];
        }

        string? title = Title, artist = Artist, album = Album;
        int headerSize = version == 2 ? 6 : 10;
        while (bytes.Length >= headerSize && bytes[0] != 0 && (title is null || artist is null || album is null))
        {
            ct.ThrowIfCancellationRequested();
            ReadOnlySpan<byte> id = bytes[..(version == 2 ? 3 : 4)];
            long size = version switch
            {
                2 => (bytes[3] << 16) | (bytes[4] << 8) | bytes[5],
                3 => BinaryPrimitives.ReadUInt32BigEndian(bytes[4..]),
                _ => SyncSafe(bytes[4..8], offset),
            };
            if (size > bytes.Length - headerSize)
                throw ContainerStream.Invalid("ID3v2 field crosses its tag boundary.", offset);
            int frameFlags = version == 2 ? 0 : bytes[9];
            ReadOnlySpan<byte> field = bytes.Slice(headerSize, (int)size);
            bool simple = version != 4 ? frameFlags == 0 : (frameFlags & ~2) == 0;
            if (simple && !field.IsEmpty)
            {
                if (version == 4 && ((frameFlags & 2) != 0 || (flags & 0x80) != 0))
                    field = Deunsynchronize(field);
                if (title is null && (id.SequenceEqual("TIT2"u8) || id.SequenceEqual("TT2"u8)))
                    title = ReadText(field);
                if (artist is null && (id.SequenceEqual("TPE1"u8) || id.SequenceEqual("TP1"u8)))
                    artist = ReadText(field);
                if (album is null && (id.SequenceEqual("TALB"u8) || id.SequenceEqual("TAL"u8)))
                    album = ReadText(field);
            }
            bytes = bytes[(headerSize + (int)size)..];
        }
        return new Mp3Id3Text(title, artist, album);
    }

    private static int SyncSafe(ReadOnlySpan<byte> bytes, long offset)
    {
        int value = 0;
        foreach (byte part in bytes)
        {
            if (part > 127)
                throw ContainerStream.Invalid("Invalid ID3v2 synchsafe size.", offset);
            value = (value << 7) | part;
        }
        return value;
    }

    private static ReadOnlySpan<byte> Deunsynchronize(ReadOnlySpan<byte> data)
    {
        if (data.IndexOf((byte)0xff) < 0)
            return data;
        var bytes = new byte[data.Length];
        int count = 0;
        for (int i = 0; i < data.Length; i++)
        {
            bytes[count++] = data[i];
            if (data[i] == 0xff && i + 1 < data.Length && data[i + 1] == 0)
                i++;
        }
        return bytes.AsSpan(0, count);
    }

    private static string? ReadText(ReadOnlySpan<byte> field)
    {
        byte kind = field[0];
        field = field[1..];
        Encoding? encoding = kind switch
        {
            0 => Encoding.Latin1,
            1 when field.Length >= 2 && field[0] == 0xfe && field[1] == 0xff => Encoding.BigEndianUnicode,
            1 => Encoding.Unicode,
            2 => Encoding.BigEndianUnicode,
            3 => Encoding.UTF8,
            _ => null,
        };
        if (encoding is null)
            return null;
        if (kind == 1 && field.Length >= 2 &&
            ((field[0] == 0xfe && field[1] == 0xff) || (field[0] == 0xff && field[1] == 0xfe)))
            field = field[2..];
        string text = encoding.GetString(field);
        int end = text.IndexOf('\0');
        if (end >= 0)
            text = text[..end];
        return text.Length == 0 ? null : text;
    }
}

/// <summary>Declared MP3 seek hints. Xing entries are byte-fraction hints, not random-access points.</summary>
public sealed record Mp3SeekMetadata(string Header, uint? FrameCount, uint? EncodedBytes,
    ReadOnlyMemory<byte> XingTable, int StartTrim, int EndTrim);

public sealed record Mp3Inspection(Mp3Id3Text Id3, Mp3SeekMetadata? Seek)
{
    /// <summary>Inspects leading text tags and the first MPEG audio frame. Seekable streams are rewound.</summary>
    public static async ValueTask<Mp3Inspection> ReadAsync(Stream stream, MediaLimits? limits = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        long? start = stream.CanSeek ? stream.Position : null;
        try
        {
            var reader = new Mp3FrameReader(stream, limits, DemuxLimits.Default.MaxMetadataBytes);
            Mp3Frame? frame = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false);
            Mp3Metadata metadata = frame is null ? default : Mp3Metadata.Read(frame, includeSeekTable: true);
            Mp3SeekMetadata? seek = metadata.SeekHeader is { } header
                ? new Mp3SeekMetadata(header, metadata.AudioFrames == 0 ? null : metadata.AudioFrames,
                    metadata.EncodedBytes == 0 ? null : metadata.EncodedBytes, metadata.XingSeekTable,
                    metadata.StartTrim, metadata.EndTrim)
                : null;
            return new Mp3Inspection(reader.Id3Text, seek);
        }
        finally
        {
            if (start is long position)
                stream.Position = position;
        }
    }
}
