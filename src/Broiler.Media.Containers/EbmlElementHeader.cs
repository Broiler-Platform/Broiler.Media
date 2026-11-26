using System;

namespace Broiler.Media.Containers;

/// <summary>An EBML element header with a marker-preserving ID and optional payload length.</summary>
public readonly record struct EbmlElementHeader(uint Id, int HeaderLength, long? PayloadLength)
{
    /// <summary>Parses an ID of up to four bytes and a size of up to eight bytes from a bounded prefix.</summary>
    /// <remarks>A null size represents an unknown-length element. Only the format schema can validate its placement.</remarks>
    public static bool TryParse(ReadOnlySpan<byte> prefix, out EbmlElementHeader header)
    {
        header = default;
        if (!TryReadVint(prefix, 4, out ulong idValue, out int idWidth) ||
            idValue == MaxValue(idWidth) || (idWidth > 1 && idValue < MaxValue(idWidth - 1)) ||
            !TryReadVint(prefix[idWidth..], 8, out ulong size, out int sizeWidth))
            return false;

        uint id = (uint)((1UL << (idWidth * 7)) | idValue);
        header = new EbmlElementHeader(id, idWidth + sizeWidth, size == MaxValue(sizeWidth) ? null : (long)size);
        return true;
    }

    private static ulong MaxValue(int width) => (1UL << (width * 7)) - 1;

    internal static bool TryReadVint(ReadOnlySpan<byte> bytes, int maxWidth, out ulong value, out int width)
    {
        value = 0;
        width = 0;
        if (bytes.IsEmpty || bytes[0] == 0)
            return false;

        byte marker = 0x80;
        width = 1;
        while ((bytes[0] & marker) == 0)
        {
            marker >>= 1;
            width++;
        }

        if (width > maxWidth || width > bytes.Length)
            return false;

        value = (ulong)(bytes[0] & (marker - 1));
        for (int i = 1; i < width; i++)
            value = (value << 8) | bytes[i];

        return true;
    }
}
