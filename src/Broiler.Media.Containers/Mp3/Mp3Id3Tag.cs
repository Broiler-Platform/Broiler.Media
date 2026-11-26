using System;

namespace Broiler.Media.Containers.Mp3;

internal readonly record struct Mp3Id3Tag(int BodyLength, bool HasFooter)
{
    public const int HeaderSize = 10;
    public const int Id3v1Size = 128;

    public int TotalLength => HeaderSize + BodyLength + (HasFooter ? HeaderSize : 0);

    public static bool StartsId3v2(ReadOnlySpan<byte> bytes) => bytes.StartsWith("ID3"u8);
    public static bool StartsId3v1(ReadOnlySpan<byte> bytes) => bytes.StartsWith("TAG"u8);
    public static bool StartsTrailingTag(ReadOnlySpan<byte> bytes) => StartsId3v1(bytes) || StartsId3v2(bytes);

    public static bool TryParse(ReadOnlySpan<byte> bytes, out Mp3Id3Tag tag)
    {
        tag = default;
        if (bytes.Length < HeaderSize || !StartsId3v2(bytes) || bytes[4] == 255)
            return false;

        int allowedFlags = bytes[3] switch { 2 => 0xc0, 3 => 0xe0, 4 => 0xf0, _ => 0 };
        if (allowedFlags == 0 || (bytes[5] & ~allowedFlags) != 0)
            return false;

        int length = 0;
        foreach (byte part in bytes[6..HeaderSize])
        {
            if (part > 127)
                return false;

            length = (length << 7) | part;
        }

        tag = new Mp3Id3Tag(length, bytes[3] == 4 && (bytes[5] & 0x10) != 0);
        return true;
    }

    public static bool FooterMatches(ReadOnlySpan<byte> header, ReadOnlySpan<byte> footer) =>
        footer.StartsWith("3DI"u8) && footer[3..].SequenceEqual(header[3..]);
}
