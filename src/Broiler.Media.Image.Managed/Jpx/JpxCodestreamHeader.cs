// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           7
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using Broiler.Media.Containers;
using System.Globalization;
using System.Text;

namespace Broiler.Media.Image.Managed.Jpx;

/// <summary>
/// What a JPEG 2000 codestream's headers declare, read without decoding it.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=7379A2
// Hairs-Human:        PENDING
public readonly record struct JpxCodestreamHeader(
    int Capability,
    int Width,
    int Height,
    int Components,
    int BitDepth,
    bool Signed,
    bool Subsampled,
    int TileWidth,
    int TileHeight,
    int DecompositionLevels,
    int Layers,
    bool MultipleComponentTransform,
    bool ReversibleTransform,
    bool HasCodingStyle,
    bool IsJp2Container)
{
    /// <summary>True when <c>Rsiz</c> names only Part 1 capabilities.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D02F24
    // Hairs-Human:        PENDING
    public bool IsPartOneCore => Capability is 0 or 1 or 2;

    /// <summary>The tuple as one phrase, for a diagnostic.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=983272
    // Hairs-Human:        PENDING
    public string Describe()
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture,
            $"{Width}x{Height}, {Components} component{(Components == 1 ? string.Empty : "s")}, {BitDepth}-bit {(Signed ? "signed" : "unsigned")}");

        if (Subsampled)
            text.Append(", with subsampled components");

        text.Append(CultureInfo.InvariantCulture, $", tiles of {TileWidth}x{TileHeight}");

        if (HasCodingStyle)
        {
            text.Append(CultureInfo.InvariantCulture,
                $", {DecompositionLevels} decomposition level{(DecompositionLevels == 1 ? string.Empty : "s")}");
            text.Append(ReversibleTransform ? ", 5/3 reversible wavelet" : ", 9/7 irreversible wavelet");
            text.Append(CultureInfo.InvariantCulture, $", {Layers} quality layer{(Layers == 1 ? string.Empty : "s")}");
            if (MultipleComponentTransform)
                text.Append(", component transform applied");
        }

        text.Append(CultureInfo.InvariantCulture, $", Rsiz {Capability}");
        return text.ToString();
    }
}

/// <summary>
/// Reads the marker segments at the head of a JPEG 2000 codestream, and the JP2
/// box structure that may wrap one.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=A3AC41
// Hairs-Human:        PENDING
public static class JpxCodestreamReader
{
    /// <summary>Start of codestream.</summary>
    public const ushort MarkerSoc = 0xFF4F;

    /// <summary>Image and tile size.</summary>
    public const ushort MarkerSiz = 0xFF51;

    /// <summary>Coding style default.</summary>
    public const ushort MarkerCod = 0xFF52;

    /// <summary>Start of tile-part: everything this reader wants is above it.</summary>
    public const ushort MarkerSot = 0xFF90;

    /// <summary>End of codestream.</summary>
    public const ushort MarkerEoc = 0xFFD9;

    private const int MaxBoxes = 64;
    private const int MaxSegments = 256;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=4AEBFF
    // Hairs-Human:        PENDING
    public static ReadOnlySpan<byte> Jp2Signature => [0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20, 0x0D, 0x0A, 0x87, 0x0A];

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=588E91
    // Hairs-Human:        PENDING
    public static bool TryRead(ReadOnlySpan<byte> data, out JpxCodestreamHeader header, out string? error)
    {
        header = default;

        bool container = false;
        if (data.Length >= Jp2Signature.Length && data[..Jp2Signature.Length].SequenceEqual(Jp2Signature))
        {
            container = true;
            if (!TryFindCodestream(data, out data, out error))
                return false;
        }

        if (data.Length < 4 || ReadUInt16(data, 0) != MarkerSoc)
        {
            error = "The stream does not begin with a JPEG 2000 codestream or JP2 signature.";
            return false;
        }

        return TryReadMarkers(data, container, out header, out error);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=0AD4DB
    // Hairs-Human:        PENDING
    private static bool TryFindCodestream(ReadOnlySpan<byte> data, out ReadOnlySpan<byte> codestream, out string? error)
    {
        codestream = default;
        int position = 0;

        for (int box = 0; box < MaxBoxes; box++)
        {
            if (data.Length - position < 8)
            {
                error = "The JP2 container holds no contiguous codestream box.";
                return false;
            }

            ulong size = ReadUInt32(data, position);
            bool extendsToEnd = size == 0;
            uint type = ReadUInt32(data, position + 4);
            int headerLength = 8;

            if (size == 1)
            {
                if (data.Length - position < 16)
                {
                    error = "A JP2 box declares an extended length that does not fit the stream.";
                    return false;
                }

                size = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(position + 8, 8));
                headerLength = 16;
            }
            if (!MediaBoxLayout.TryResolve(size, extendsToEnd, headerLength, data.Length - position, out long? length))
            {
                error = "A JP2 box declares a length that does not fit the stream.";
                return false;
            }

            if (type == 0x6A703263u) // 'jp2c'
            {
                codestream = data.Slice(position + headerLength, (int)length!.Value - headerLength);
                error = null;
                return true;
            }

            position += (int)length!.Value;
        }

        error = "The JP2 container nests further than this reader will walk.";
        return false;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=947F6F
    // Hairs-Human:        PENDING
    private static bool TryReadMarkers(
        ReadOnlySpan<byte> data,
        bool container,
        out JpxCodestreamHeader header,
        out string? error)
    {
        header = default;

        int capability = 0, width = 0, height = 0, components = 0, bitDepth = 0;
        int tileWidth = 0, tileHeight = 0, levels = 0, layers = 0;
        bool signed = false, subsampled = false, mct = false, reversible = false;
        bool haveSiz = false, haveCod = false;

        int position = 2;
        for (int segment = 0; segment < MaxSegments; segment++)
        {
            if (position + 2 > data.Length)
                break;

            ushort marker = ReadUInt16(data, position);
            position += 2;

            if (marker is MarkerSot or MarkerEoc)
                break;

            if (marker < 0xFF00)
            {
                error = "The codestream holds a marker segment that is not a marker.";
                return false;
            }

            if (position + 2 > data.Length)
                break;

            int length = ReadUInt16(data, position);
            if (length < 2 || position + length > data.Length)
            {
                error = "A codestream marker segment declares a length that does not fit the stream.";
                return false;
            }

            ReadOnlySpan<byte> body = data.Slice(position + 2, length - 2);

            if (marker == MarkerSiz)
            {
                if (body.Length < 36)
                {
                    error = "The SIZ marker segment is too short to describe an image.";
                    return false;
                }

                capability = ReadUInt16(body, 0);
                long right = ReadUInt32(body, 2);
                long bottom = ReadUInt32(body, 6);
                long left = ReadUInt32(body, 10);
                long top = ReadUInt32(body, 14);
                tileWidth = (int)Math.Min(int.MaxValue, ReadUInt32(body, 18));
                tileHeight = (int)Math.Min(int.MaxValue, ReadUInt32(body, 22));
                components = ReadUInt16(body, 34);

                width = (int)Math.Max(0, right - left);
                height = (int)Math.Max(0, bottom - top);

                if (components <= 0 || body.Length < 36 + (components * 3))
                {
                    error = "The SIZ marker segment declares more components than it describes.";
                    return false;
                }

                bitDepth = (body[36] & 0x7F) + 1;
                signed = (body[36] & 0x80) != 0;
                for (int c = 0; c < components; c++)
                {
                    if (body[36 + (c * 3) + 1] != 1 || body[36 + (c * 3) + 2] != 1)
                        subsampled = true;
                }

                haveSiz = true;
            }
            else if (marker == MarkerCod && body.Length >= 10)
            {
                int codingStyle = body[0];
                layers = ReadUInt16(body, 2);
                mct = body[4] != 0;
                levels = body[5];
                reversible = body[9] != 0;
                haveCod = true;
                _ = codingStyle;
            }

            position += length;
        }

        if (!haveSiz)
        {
            error = "The codestream carries no SIZ marker, so its size is unknown.";
            return false;
        }

        if (width <= 0 || height <= 0)
        {
            error = "The codestream declares an empty image.";
            return false;
        }

        header = new JpxCodestreamHeader(
            capability, width, height, components, bitDepth, signed, subsampled,
            tileWidth, tileHeight, levels, layers, mct, reversible, haveCod, container);
        error = null;
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=90AF7E
    // Hairs-Human:        PENDING
    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=89BA45
    // Hairs-Human:        PENDING
    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
}
