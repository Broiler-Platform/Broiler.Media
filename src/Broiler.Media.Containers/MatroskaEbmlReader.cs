using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

internal readonly record struct MatroskaElement(uint Id, long Offset, long Payload, long? Length)
{
    public long? End => Length is long size ? Payload + size : null;
}

internal sealed class MatroskaEbmlReader(Stream stream, MediaLimits? mediaLimits)
{
    private readonly ContainerStream _input = new(stream, mediaLimits);
    private readonly byte[] _header = new byte[12];
    public long Offset => _input.Offset;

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

    public async ValueTask<byte[]> ReadPayloadAsync(MatroskaElement element, int limit, CancellationToken cancellationToken)
    {
        long length = FiniteSize(element);
        if (length > limit)
            throw MatroskaMetadata.Limit("Matroska payload byte limit exceeded.", element.Offset);
        var bytes = new byte[(int)length];
        await _input.ReadExactlyAsync(bytes, "Matroska payload", cancellationToken).ConfigureAwait(false);
        return bytes;
    }

    public async ValueTask<ulong> ReadUnsignedAsync(MatroskaElement element, CancellationToken cancellationToken)
    {
        int size = IntegerSize(element);
        await _input.ReadExactlyAsync(_header.AsMemory(0, size), "Matroska integer", cancellationToken).ConfigureAwait(false);
        return MatroskaMetadata.ReadUnsigned(_header.AsSpan(0, size));
    }

    public async ValueTask<long> ReadSignedAsync(MatroskaElement element, CancellationToken cancellationToken)
    {
        int size = IntegerSize(element);
        await _input.ReadExactlyAsync(_header.AsMemory(0, size), "Matroska integer", cancellationToken).ConfigureAwait(false);
        if (size == 0)
            return 0;
        int shift = 64 - size * 8;
        return (long)(MatroskaMetadata.ReadUnsigned(_header.AsSpan(0, size)) << shift) >> shift;
    }

    public ValueTask SkipAsync(MatroskaElement element, CancellationToken cancellationToken) =>
        _input.SkipAsync(FiniteSize(element), "Matroska element", cancellationToken);

    private static int Width(byte value, int max, long offset)
    {
        if (value == 0)
            throw ContainerStream.Invalid("Invalid EBML variable integer marker.", offset);
        int width = System.Numerics.BitOperations.LeadingZeroCount((uint)value) - 23;
        if (width > max)
            throw ContainerStream.Invalid("Unsupported EBML variable integer width.", offset);
        return width;
    }

    private static void RequireSpace(long? end, long size, long offset)
    {
        if (end is long boundary && size > boundary - offset)
            throw ContainerStream.Invalid("EBML element crosses its parent boundary.", offset);
    }

    private static long FiniteSize(MatroskaElement element) => element.Length ??
        throw ContainerStream.Invalid("Only Matroska Segment and Cluster can have unknown sizes.", element.Offset);

    private static int IntegerSize(MatroskaElement element)
    {
        long size = FiniteSize(element);
        return size <= 8 ? (int)size : throw ContainerStream.Invalid("Invalid Matroska integer size.", element.Offset);
    }
}
