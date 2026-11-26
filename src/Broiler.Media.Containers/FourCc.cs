using System;
using System.Buffers.Binary;

namespace Broiler.Media.Containers;

/// <summary>A four-byte identifier in byte order, independent of the container's size encoding.</summary>
public readonly record struct FourCc(uint Value)
{
    public static FourCc FromBytes(ReadOnlySpan<byte> bytes) => new(BinaryPrimitives.ReadUInt32BigEndian(bytes));

    public override string ToString() => string.Create(4, Value, static (chars, value) =>
    {
        chars[0] = (char)(value >> 24);
        chars[1] = (char)((value >> 16) & 0xff);
        chars[2] = (char)((value >> 8) & 0xff);
        chars[3] = (char)(value & 0xff);
    });
}
