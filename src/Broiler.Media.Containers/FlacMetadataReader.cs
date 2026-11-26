using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>A native FLAC metadata block with offsets relative to the start of the input.</summary>
public readonly record struct FlacMetadataBlock(byte Type, bool IsLast, long PayloadOffset, int PayloadLength);

/// <summary>Reads native FLAC metadata and leaves the stream positioned at the frame data after the last block.</summary>
/// <remarks>The caller owns the stream. Complete each operation before starting another.</remarks>
public sealed class FlacMetadataReader
{
    private const int StreamInfoLength = 34;
    private readonly ContainerStream _input;
    private readonly byte[] _header;
    private FlacMetadataBlock? _current;
    private bool _atEnd;
    internal ContainerStream Input => _input;

    private FlacMetadataReader(ContainerStream input, byte[] header)
    {
        _input = input;
        _header = header;
    }

    internal static bool HasInitialHeader(ReadOnlySpan<byte> prefix) =>
        prefix.Length >= 8 && prefix.StartsWith("fLaC"u8) &&
        (prefix[4] & 0x7f) == 0 && ReadLength(prefix[4..]) == StreamInfoLength;

    public static async ValueTask<FlacMetadataReader> OpenAsync(Stream stream, MediaLimits? limits = null,
        CancellationToken cancellationToken = default)
    {
        var input = new ContainerStream(stream, limits);
        var header = new byte[4];
        await input.ReadExactlyAsync(header, "FLAC signature", cancellationToken).ConfigureAwait(false);
        if (!header.AsSpan().SequenceEqual("fLaC"u8))
            throw ContainerStream.Invalid("Invalid native FLAC signature.", 0);

        return new FlacMetadataReader(input, header);
    }

    /// <summary>Skips unread metadata and reads the next block header, stopping before the frame data.</summary>
    public async ValueTask<FlacMetadataBlock?> ReadBlockAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_atEnd)
            return null;

        bool first = _current is null;
        if (_current is { } previous)
        {
            await _input.SkipAsync(Remaining(previous), "FLAC metadata block", cancellationToken).ConfigureAwait(false);
            if (previous.IsLast)
            {
                _current = null;
                _atEnd = true;
                return null;
            }
        }

        long offset = _input.Offset;
        await _input.ReadExactlyAsync(_header, "FLAC metadata header", cancellationToken).ConfigureAwait(false);
        byte type = (byte)(_header[0] & 0x7f);
        int length = ReadLength(_header);
        bool isStreamInfo = type == 0;
        if (type == 127 || first != isStreamInfo || (isStreamInfo && length != StreamInfoLength))
            throw ContainerStream.Invalid("Invalid FLAC metadata block header.", offset);

        _input.RequireBudget(length);
        var block = new FlacMetadataBlock(type, (_header[0] & 0x80) != 0, _input.Offset, length);
        _current = block;
        return block;
    }

    /// <summary>Reads exactly the requested bytes within the current metadata block.</summary>
    public ValueTask ReadPayloadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        FlacMetadataBlock block = _current ?? throw new InvalidOperationException("Read a FLAC metadata block header first.");
        if (buffer.Length > Remaining(block))
            throw new ArgumentOutOfRangeException(nameof(buffer), "The buffer extends past the current FLAC block.");

        return _input.ReadExactlyAsync(buffer, "FLAC metadata block", cancellationToken);
    }

    private long Remaining(FlacMetadataBlock block) => block.PayloadLength - (_input.Offset - block.PayloadOffset);

    private static int ReadLength(ReadOnlySpan<byte> header) => (header[1] << 16) | (header[2] << 8) | header[3];
}
