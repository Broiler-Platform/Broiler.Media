using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>A top-level box. Null payload length indicates a box extending to EOF on forward-only input.</summary>
public readonly record struct IsoBmffBox(FourCc Type, long HeaderOffset, long PayloadOffset, long? PayloadLength,
    Guid? UserType);

/// <summary>Reads top-level ISO Base Media File Format boxes from the stream's current position.</summary>
/// <remarks>The caller owns the stream. Offsets start at zero. Complete each operation before starting another.</remarks>
public sealed class IsoBmffReader(Stream stream, MediaLimits? limits = null)
{
    private static readonly FourCc Uuid = FourCc.FromBytes("uuid"u8);
    private static readonly FourCc FileType = FourCc.FromBytes("ftyp"u8);
    private static readonly FourCc Free = FourCc.FromBytes("free"u8);
    private static readonly FourCc Skip = FourCc.FromBytes("skip"u8);
    private static readonly FourCc Wide = FourCc.FromBytes("wide"u8);
    private readonly ContainerStream _input = new(stream, limits);
    private readonly byte[] _header = new byte[16];
    private IsoBmffBox? _current;
    private bool _atEnd;

    internal long Offset => _input.Offset;

    internal ValueTask SkipPayloadAsync(long length, CancellationToken cancellationToken)
    {
        IsoBmffBox box = _current ?? throw new InvalidOperationException("Read an ISO BMFF box header first.");
        if (length < 0 || (box.PayloadLength.HasValue && length > Remaining(box)))
            throw ContainerStream.Invalid("ISO BMFF skip crosses the current box boundary.", Offset);
        return _input.SkipAsync(length, "ISO BMFF box payload", cancellationToken);
    }

    /// <summary>Identifies ISO BMFF from a file-type box and reports its major brand.</summary>
    /// <remarks>A bounded prefix may end before the minor version or compatible-brands list.</remarks>
    public static bool TryProbeFileType(ReadOnlySpan<byte> prefix, out FourCc majorBrand, out int bytesExamined)
    {
        majorBrand = default;
        bytesExamined = 0;
        int offset = 0;
        while (prefix.Length - offset >= 8)
        {
            ReadOnlySpan<byte> box = prefix[offset..];
            FourCc type = FourCc.FromBytes(box[4..]);
            int headerLength = 8;
            ulong size = BinaryPrimitives.ReadUInt32BigEndian(box);
            if (size == 1)
            {
                if (box.Length < 16)
                    return false;

                size = BinaryPrimitives.ReadUInt64BigEndian(box[8..]);
                headerLength = 16;
            }

            if (type == FileType)
            {
                if (size < (ulong)(headerLength + 8) || size > long.MaxValue ||
                    (size - (ulong)headerLength) % 4 != 0 || box.Length < headerLength + 4)
                    return false;

                majorBrand = FourCc.FromBytes(box[headerLength..]);
                bytesExamined = offset + headerLength + 4;
                return true;
            }

            if ((type != Free && type != Skip && type != Wide) ||
                size < (ulong)headerLength || size > (ulong)box.Length)
                return false;

            offset += (int)size;
        }

        return false;
    }

    /// <summary>Skips unread box data and reads the next header. Returns null at EOF.</summary>
    public async ValueTask<IsoBmffBox?> ReadBoxAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_atEnd)
            return null;

        if (_current is { } previous)
        {
            if (previous.PayloadLength is null)
            {
                await _input.SkipToEndAsync(cancellationToken).ConfigureAwait(false);
                _current = null;
                _atEnd = true;
                return null;
            }

            await _input.SkipAsync(Remaining(previous), "ISO BMFF box payload", cancellationToken).ConfigureAwait(false);
            _current = null;
        }

        long headerOffset = _input.Offset;
        if (!await _input.TryReadExactlyAsync(_header.AsMemory(0, 8), "ISO BMFF box header", cancellationToken)
            .ConfigureAwait(false))
        {
            _atEnd = true;
            return null;
        }

        FourCc type = FourCc.FromBytes(_header.AsSpan(4));
        ulong size = BinaryPrimitives.ReadUInt32BigEndian(_header);
        bool extendsToEnd = size == 0;
        if (size == 1)
        {
            await _input.ReadExactlyAsync(_header.AsMemory(0, 8), "ISO BMFF extended size", cancellationToken)
                .ConfigureAwait(false);
            size = BinaryPrimitives.ReadUInt64BigEndian(_header);
        }

        int headerLength = (int)(_input.Offset - headerOffset) + (type == Uuid ? 16 : 0);
        if (!MediaBoxLayout.TryResolve(size, extendsToEnd, headerLength, null, out long? totalLength))
            throw ContainerStream.Invalid("Invalid ISO BMFF box size.", headerOffset);

        Guid? userType = null;
        if (type == Uuid)
        {
            await _input.ReadExactlyAsync(_header, "ISO BMFF user type", cancellationToken).ConfigureAwait(false);
            userType = new Guid(_header, bigEndian: true);
        }

        long? length = totalLength is long total ? total - headerLength : _input.Available;
        if (length is long known)
            _input.RequireBudget(known);

        var box = new IsoBmffBox(type, headerOffset, _input.Offset, length, userType);
        _current = box;
        return box;
    }

    /// <summary>Reads up to the buffer size and returns zero at the current box's payload boundary.</summary>
    public async ValueTask<int> ReadPayloadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        IsoBmffBox box = _current ?? throw new InvalidOperationException("Read an ISO BMFF box header first.");
        if (box.PayloadLength is null)
            return await _input.ReadUpToAsync(buffer, cancellationToken).ConfigureAwait(false);

        int length = (int)Math.Min(buffer.Length, Remaining(box));
        await _input.ReadExactlyAsync(buffer[..length], "ISO BMFF box payload", cancellationToken).ConfigureAwait(false);
        return length;
    }

    private long Remaining(IsoBmffBox box) => box.PayloadLength!.Value - (_input.Offset - box.PayloadOffset);
}
