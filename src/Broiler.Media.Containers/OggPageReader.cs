// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        8/8
// Exempt:           17
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

[Flags]
public enum OggPageFlags : byte
{
    None = 0,
    ContinuedPacket = 1,
    BeginningOfStream = 2,
    EndOfStream = 4,
}

/// <summary>A CRC-verified page with its lacing table and encoded body.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=07AB9A
// Hairs-Human:        PENDING
public sealed class OggPage
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=92FB54
    // Hairs-Human:        PENDING
    internal OggPage(long offset, ReadOnlySpan<byte> header, byte[] segments, byte[] payload)
    {
        Offset = offset;
        Flags = (OggPageFlags)header[5];
        GranulePosition = BinaryPrimitives.ReadInt64LittleEndian(header[6..]);
        StreamSerialNumber = BinaryPrimitives.ReadUInt32LittleEndian(header[14..]);
        SequenceNumber = BinaryPrimitives.ReadUInt32LittleEndian(header[18..]);
        SegmentTable = segments;
        Payload = payload;
    }

    public long Offset { get; }
    public OggPageFlags Flags { get; }
    public long GranulePosition { get; }
    public uint StreamSerialNumber { get; }
    public uint SequenceNumber { get; }
    public ReadOnlyMemory<byte> SegmentTable { get; }
    public ReadOnlyMemory<byte> Payload { get; }
}

/// <summary>Reads Ogg version 0 pages from seekable or forward-only input.</summary>
/// <remarks>The caller owns the stream. Complete each operation before starting another.</remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=0E658C
// Hairs-Human:        PENDING
public sealed class OggPageReader(Stream stream, MediaLimits? limits = null)
{
    private const int HeaderSize = 27;
    private const uint Polynomial = 0x04c11db7;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4ED4F7
    // Hairs-Human:        PENDING
    private static readonly uint[] CrcTable = CreateCrcTable();
    private readonly ContainerStream _input = new(stream, limits);
    private readonly byte[] _header = new byte[HeaderSize];
    internal long Offset => _input.Offset;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=4853B0
    // Hairs-Human:        PENDING
    internal static bool HasPageHeader(ReadOnlySpan<byte> prefix) =>
        prefix.Length >= HeaderSize && prefix.StartsWith("OggS"u8) && prefix[4] == 0 && (prefix[5] & 0xf8) == 0;

    /// <summary>Reads one complete physical page, or returns null at EOF.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=C48A70
    // Hairs-Falsified-If: malformed or truncated input to ReadPageAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<OggPage?> ReadPageAsync(CancellationToken cancellationToken = default)
    {
        long offset = _input.Offset;
        if (!await _input.TryReadExactlyAsync(_header, "Ogg page header", cancellationToken).ConfigureAwait(false))
            return null;

        if (!HasPageHeader(_header))
            throw ContainerStream.Invalid("Invalid Ogg page header.", offset);

        int segmentCount = _header[26];
        _input.RequireBudget(segmentCount);
        var segments = new byte[segmentCount];
        await _input.ReadExactlyAsync(segments, "Ogg segment table", cancellationToken).ConfigureAwait(false);

        int payloadLength = 0;
        foreach (byte segment in segments)
            payloadLength += segment;

        _input.RequireBudget(payloadLength);
        var payload = new byte[payloadLength];
        await _input.ReadExactlyAsync(payload, "Ogg page body", cancellationToken).ConfigureAwait(false);

        uint expected = BinaryPrimitives.ReadUInt32LittleEndian(_header.AsSpan(22));
        _header.AsSpan(22, 4).Clear();
        uint crc = UpdateCrc(UpdateCrc(UpdateCrc(0, _header), segments), payload);
        if (crc != expected)
            throw ContainerStream.Invalid("Ogg page checksum does not match.", offset);

        return new OggPage(offset, _header, segments, payload);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=6CF34E
    // Hairs-Human:        PENDING
    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (byte value in data)
            crc = (crc << 8) ^ CrcTable[(crc >> 24) ^ value];

        return crc;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=A80C1F
    // Hairs-Human:        PENDING
    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (int i = 0; i < table.Length; i++)
        {
            uint crc = (uint)i << 24;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc << 1) ^ ((crc & 0x80000000) != 0 ? Polynomial : 0);

            table[i] = crc;
        }

        return table;
    }
}
