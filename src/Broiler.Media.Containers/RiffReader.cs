// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           10
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  6/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>A top-level RIFF chunk with offsets relative to the start of the reader's input.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=03225C
// Hairs-Human:        PENDING
public readonly record struct RiffChunk(FourCc Type, long HeaderOffset, long PayloadOffset, long PayloadLength);

/// <summary>Reads little-endian RIFF and RF64/WAVE forms from seekable or forward-only input.</summary>
/// <remarks>The caller owns the stream. Complete each operation before starting another.</remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=CE749A
// Hairs-Human:        PENDING
public sealed class RiffReader
{
    private readonly ContainerStream _input;
    private readonly long _end;
    private readonly byte[] _header;
    private RiffChunk? _current;
    private long? _rf64DataSize;
    private Dictionary<FourCc, Queue<long>>? _rf64Sizes;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4F6D4E
    // Hairs-Human:        PENDING
    private static readonly FourCc Data = FourCc.FromBytes("data"u8);

    private RiffReader(ContainerStream input, byte[] header, FourCc formType, long end)
    {
        _input = input;
        _header = header;
        FormType = formType;
        _end = end;
    }

    public FourCc FormType { get; }
    public long Offset => _input.Offset;
    /// <summary>The sample-frame count declared by RF64 ds64, when supplied.</summary>
    public long? DeclaredSampleFrames { get; private set; }

    /// <summary>Identifies a RIFF form from its prefix. The payload is validated by the reader.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=FE13EC
    // Hairs-Human:        PENDING
    public static bool TryProbeFormType(ReadOnlySpan<byte> prefix, out FourCc formType)
    {
        formType = default;
        if (prefix.Length < 12)
            return false;
        uint size = BinaryPrimitives.ReadUInt32LittleEndian(prefix[4..]);
        if (!(prefix.StartsWith("RIFF"u8) && size >= 4) &&
            !(prefix.StartsWith("RF64"u8) && size == uint.MaxValue && prefix[8..12].SequenceEqual("WAVE"u8)))
            return false;

        formType = FourCc.FromBytes(prefix[8..]);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=9767A9
    // Hairs-Falsified-If: malformed or truncated input to OpenAsync(Stream, MediaLimits?, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public static async ValueTask<RiffReader> OpenAsync(Stream stream, MediaLimits? limits = null,
        CancellationToken cancellationToken = default)
    {
        var input = new ContainerStream(stream, limits);
        byte[] header = new byte[12];
        await input.ReadExactlyAsync(header, "RIFF header", cancellationToken).ConfigureAwait(false);
        if (!TryProbeFormType(header, out FourCc formType))
            throw ContainerStream.Invalid("Invalid RIFF header.", 0);

        if (header.AsSpan().StartsWith("RF64"u8))
            return await OpenRf64Async(input, header, formType, cancellationToken).ConfigureAwait(false);

        long remaining = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4)) - 4L;
        input.RequireBudget(remaining);
        return new RiffReader(input, header, formType, input.Offset + remaining);
    }

    /// <summary>Skips the previous chunk's unread payload and padding, then reads the next header.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E7276A
    // Hairs-Human:        PENDING
    public async ValueTask<RiffChunk?> ReadChunkAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_current is { } previous)
        {
            long end = previous.PayloadOffset + previous.PayloadLength + (previous.PayloadLength & 1);
            await _input.SkipAsync(end - Offset, "RIFF chunk", cancellationToken).ConfigureAwait(false);
            _current = null;
        }

        if (Offset == _end)
            return null;

        long headerOffset = Offset;
        if (_end - headerOffset < 8)
            throw ContainerStream.Invalid("Incomplete chunk header within the RIFF form.", headerOffset);

        await _input.ReadExactlyAsync(_header.AsMemory(0, 8), "RIFF chunk header", cancellationToken).ConfigureAwait(false);
        FourCc type = FourCc.FromBytes(_header);
        long size = ResolveSize(type, BinaryPrimitives.ReadUInt32LittleEndian(_header.AsSpan(4)), headerOffset);
        if (!RiffChunkLayout.TryGetNext(Offset, size, _end, _end, out _))
            throw ContainerStream.Invalid("Chunk extends past the RIFF form boundary.", headerOffset);

        var chunk = new RiffChunk(type, headerOffset, Offset, size);
        _current = chunk;
        return chunk;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=AE9E2C
    // Hairs-Human:        PENDING
    private long ResolveSize(FourCc type, uint size, long offset)
    {
        if (_rf64Sizes is null)
            return size;
        if (type == Data && _rf64DataSize is long dataSize)
        {
            _rf64DataSize = null;
            if (size == uint.MaxValue || size == dataSize)
                return dataSize;
            throw ContainerStream.Invalid("RF64 data chunk disagrees with ds64.", offset);
        }
        if (size != uint.MaxValue)
            return size;
        if (_rf64Sizes.TryGetValue(type, out Queue<long>? sizes) && sizes.TryDequeue(out long resolved))
            return resolved;
        throw ContainerStream.Invalid("Missing RF64 ds64 chunk size.", offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=D2E03E
    // Hairs-Falsified-If: malformed or truncated input to OpenRf64Async(ContainerStream, byte[], FourCc, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static async ValueTask<RiffReader> OpenRf64Async(ContainerStream input, byte[] header, FourCc form,
        CancellationToken ct)
    {
        await input.ReadExactlyAsync(header.AsMemory(0, 8), "RF64 ds64 header", ct).ConfigureAwait(false);
        uint size = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
        if (!header.AsSpan().StartsWith("ds64"u8) || size < 28)
            throw ContainerStream.Invalid("RF64 requires ds64 as its first chunk.", 12);

        byte[] fixedFields = new byte[28];
        await input.ReadExactlyAsync(fixedFields, "RF64 ds64 fields", ct).ConfigureAwait(false);
        long riffSize = ReadRf64Size(fixedFields);
        long dataSize = ReadRf64Size(fixedFields.AsSpan(8));
        long samples = ReadRf64Size(fixedFields.AsSpan(16));
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(fixedFields.AsSpan(24));
        if ((long)count * 12 > size - 28 || riffSize < 4 || riffSize > long.MaxValue - 8)
            throw ContainerStream.Invalid("Invalid RF64 ds64 table or container size.", 12);
        long end = riffSize + 8;
        if (!RiffChunkLayout.TryGetNext(20, size, end, end, out long tableEnd) || dataSize > end - tableEnd)
            throw ContainerStream.Invalid("RF64 ds64 sizes exceed the form boundary.", 12);
        input.RequireBudget(end - input.Offset);
        if (size > DemuxLimits.Default.MaxMetadataBytes || count > DemuxLimits.Default.MaxIndexEntries)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "RF64 ds64 metadata limit exceeded.", byteOffset: 12));
        var table = new Dictionary<FourCc, Queue<long>>();
        for (uint i = 0; i < count; i++)
        {
            await input.ReadExactlyAsync(header, "RF64 ds64 entry", ct).ConfigureAwait(false);
            FourCc type = FourCc.FromBytes(header);
            if (!table.TryGetValue(type, out Queue<long>? entries))
                table.Add(type, entries = new Queue<long>());
            entries.Enqueue(ReadRf64Size(header.AsSpan(4)));
        }
        await input.SkipAsync(tableEnd - input.Offset, "RF64 ds64 padding", ct).ConfigureAwait(false);
        return new RiffReader(input, header, form, end)
        {
            _rf64DataSize = dataSize,
            _rf64Sizes = table,
            DeclaredSampleFrames = samples == 0 ? null : samples,
        };
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=76BDEA
    // Hairs-Human:        PENDING
    private static long ReadRf64Size(ReadOnlySpan<byte> data)
    {
        ulong value = BinaryPrimitives.ReadUInt64LittleEndian(data);
        return value <= long.MaxValue ? (long)value : throw ContainerStream.Invalid("RF64 size exceeds Int64.", 12);
    }

    /// <summary>Reads exactly the requested bytes within the current chunk's unpadded payload.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2B8A50
    // Hairs-Human:        PENDING
    public ValueTask ReadPayloadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        RiffChunk chunk = _current ?? throw new InvalidOperationException("Read a RIFF chunk header first.");
        if (buffer.Length > chunk.PayloadOffset + chunk.PayloadLength - Offset)
            throw new ArgumentOutOfRangeException(nameof(buffer), "The buffer extends past the current RIFF payload.");

        return _input.ReadExactlyAsync(buffer, "RIFF chunk payload", cancellationToken);
    }
}
