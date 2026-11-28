// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        12/12
// Exempt:           3
// Human-reviewed:   0/12
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=7BCF2B
// Hairs-Human:        PENDING
internal readonly record struct MatroskaElement(uint Id, long Offset, long Payload, long? Length)
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=59113E
    // Hairs-Human:        PENDING
    public long? End => Length is long size ? Payload + size : null;
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=7598D4
// Hairs-Human:        PENDING
internal sealed class MatroskaEbmlReader(Stream stream, MediaLimits? mediaLimits)
{
    private readonly ContainerStream _input = new(stream, mediaLimits);
    private readonly byte[] _header = new byte[12];
    public long Offset => _input.Offset;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=DDDA4F
    // Hairs-Human:        PENDING
    public async ValueTask<MatroskaElement?> ReadElementAsync(long? parentEnd, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        long start = Offset;
        if (start == parentEnd)
            return null;
        RequireSpace(parentEnd, 1, start);
        if (!await _input.TryReadExactlyAsync(_header.AsMemory(0, 1), "EBML ID", cancellationToken).ConfigureAwait(false))
        {
            if (parentEnd is not null)
                throw ContainerStream.Invalid("Truncated EBML parent element.", start);
            return null;
        }
        int idWidth = Width(_header[0], 4, start);
        RequireSpace(parentEnd, idWidth, Offset);
        await _input.ReadExactlyAsync(_header.AsMemory(1, idWidth), "EBML element header", cancellationToken).ConfigureAwait(false);
        int sizeWidth = Width(_header[idWidth], 8, start);
        RequireSpace(parentEnd, sizeWidth - 1, Offset);
        await _input.ReadExactlyAsync(_header.AsMemory(idWidth + 1, sizeWidth - 1), "EBML size", cancellationToken).ConfigureAwait(false);
        if (!EbmlElementHeader.TryParse(_header.AsSpan(0, idWidth + sizeWidth), out EbmlElementHeader header))
            throw ContainerStream.Invalid("Invalid EBML element header.", start);
        if (header.PayloadLength is long length)
        {
            RequireSpace(parentEnd, length, Offset);
            _input.RequireBudget(length);
        }
        return new MatroskaElement(header.Id, start, Offset, header.PayloadLength);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=9D6462
    // Hairs-Falsified-If: malformed or truncated input to ReadPayloadAsync(MatroskaElement, int, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<byte[]> ReadPayloadAsync(MatroskaElement element, int limit, CancellationToken cancellationToken)
    {
        long length = FiniteSize(element);
        if (length > limit)
            throw MatroskaMetadata.Limit("Matroska payload byte limit exceeded.", element.Offset);
        var bytes = new byte[(int)length];
        await _input.ReadExactlyAsync(bytes, "Matroska payload", cancellationToken).ConfigureAwait(false);
        return bytes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=0E202E
    // Hairs-Human:        PENDING
    public async ValueTask<ulong> ReadUnsignedAsync(MatroskaElement element, CancellationToken cancellationToken)
    {
        int size = IntegerSize(element);
        await _input.ReadExactlyAsync(_header.AsMemory(0, size), "Matroska integer", cancellationToken).ConfigureAwait(false);
        return MatroskaMetadata.ReadUnsigned(_header.AsSpan(0, size));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=65CC45
    // Hairs-Human:        PENDING
    public async ValueTask<long> ReadSignedAsync(MatroskaElement element, CancellationToken cancellationToken)
    {
        int size = IntegerSize(element);
        await _input.ReadExactlyAsync(_header.AsMemory(0, size), "Matroska integer", cancellationToken).ConfigureAwait(false);
        if (size == 0)
            return 0;
        int shift = 64 - size * 8;
        return (long)(MatroskaMetadata.ReadUnsigned(_header.AsSpan(0, size)) << shift) >> shift;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=074FA5
    // Hairs-Human:        PENDING
    public ValueTask SkipAsync(MatroskaElement element, CancellationToken cancellationToken) =>
        _input.SkipAsync(FiniteSize(element), "Matroska element", cancellationToken);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=18EA5E
    // Hairs-Human:        PENDING
    private static int Width(byte value, int max, long offset)
    {
        if (value == 0)
            throw ContainerStream.Invalid("Invalid EBML variable integer marker.", offset);
        int width = System.Numerics.BitOperations.LeadingZeroCount((uint)value) - 23;
        if (width > max)
            throw ContainerStream.Invalid("Unsupported EBML variable integer width.", offset);
        return width;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=381CFC
    // Hairs-Human:        PENDING
    private static void RequireSpace(long? end, long size, long offset)
    {
        if (end is long boundary && size > boundary - offset)
            throw ContainerStream.Invalid("EBML element crosses its parent boundary.", offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=33003A
    // Hairs-Human:        PENDING
    private static long FiniteSize(MatroskaElement element) => element.Length ??
        throw ContainerStream.Invalid("Only Matroska Segment and Cluster can have unknown sizes.", element.Offset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8D85FC
    // Hairs-Human:        PENDING
    private static int IntegerSize(MatroskaElement element)
    {
        long size = FiniteSize(element);
        return size <= 8 ? (int)size : throw ContainerStream.Invalid("Invalid Matroska integer size.", element.Offset);
    }
}
