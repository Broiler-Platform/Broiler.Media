// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        7/7
// Exempt:           3
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;

namespace Broiler.Media.Containers.Mp3;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=97B6D9
// Hairs-Human:        PENDING
internal readonly record struct Mp3Metadata(bool IsTagFrame, uint AudioFrames, uint EncodedBytes, int StartTrim, int EndTrim,
    string? SeekHeader = null, ReadOnlyMemory<byte> XingSeekTable = default)
{
    // The Layer III synthesis path has a 528-sample delay. The LAME
    // convention adds one sample when locating the first retained sample.
    private const int DecoderDelay = 529;
    private const int LameTagLength = 36;
    private const int VbriOffset = Mp3FrameHeader.Size + 32;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=0E076A
    // Hairs-Human:        PENDING
    public static Mp3Metadata Read(Mp3Frame frame, bool includeSeekTable = false)
    {
        Mp3FrameHeader header = frame.Header;
        int xingOffset = Mp3FrameHeader.Size + header.SideInformationLength;
        if (TryReadXing(frame, xingOffset, includeSeekTable, out Mp3Metadata metadata) ||
            (header.HasCrc && TryReadXing(frame, header.MainDataOffset, includeSeekTable, out metadata)))
        {
            return metadata;
        }

        ReadOnlySpan<byte> data = frame.Bytes.Span;
        if (!HasTagAt(frame, VbriOffset, "VBRI"u8))
            return default;

        ReadOnlySpan<byte> vbri = data[VbriOffset..];
        if (vbri.Length < 26 || BinaryPrimitives.ReadUInt16BigEndian(vbri[4..]) != 1)
            return new(true, 0, 0, 0, 0);

        int tocEntries = BinaryPrimitives.ReadUInt16BigEndian(vbri[18..]);
        int entrySize = BinaryPrimitives.ReadUInt16BigEndian(vbri[22..]);
        if (tocEntries != 0 && (entrySize is < 1 or > 4 || tocEntries * entrySize > vbri.Length - 26))
            return new(true, 0, 0, 0, 0);

        return new(true, BinaryPrimitives.ReadUInt32BigEndian(vbri[14..]),
            BinaryPrimitives.ReadUInt32BigEndian(vbri[10..]), 0, 0, "VBRI");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=BEDA8E
    // Hairs-Human:        PENDING
    public long? GetDeclaredSampleFrames(Mp3Frame tag, Mp3FrameHeader audio, MediaLimits limits)
    {
        long byteBudget = limits.MaxEncodedBytes - tag.Offset;
        if (EncodedBytes != 0)
        {
            if (EncodedBytes > byteBudget)
                return null;

            byteBudget = EncodedBytes;
        }

        int smallestFrame = Mp3FrameHeader.Size + audio.SideInformationLength;
        if (AudioFrames == 0 || AudioFrames > (byteBudget - tag.Bytes.Length) / smallestFrame)
            return null;

        return (long)AudioFrames * audio.SamplesPerFrame - StartTrim - EndTrim;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=1D0925
    // Hairs-Human:        PENDING
    private static bool TryReadXing(Mp3Frame frame, int offset, bool includeSeekTable, out Mp3Metadata metadata)
    {
        metadata = default;
        if (!HasTagAt(frame, offset, "Xing"u8) && !HasTagAt(frame, offset, "Info"u8))
            return false;

        ReadOnlySpan<byte> data = frame.Bytes.Span;
        ReadOnlySpan<byte> xing = data[offset..];
        metadata = new(true, 0, 0, 0, 0);
        if (xing.Length < 8)
            return true;

        uint flags = BinaryPrimitives.ReadUInt32BigEndian(xing[4..]);
        if ((flags & ~15u) != 0)
            return true;

        int cursor = 8;
        uint frames = 0, bytes = 0;
        if (((flags & 1) != 0 && !ReadField(xing, ref cursor, out frames)) ||
            ((flags & 2) != 0 && !ReadField(xing, ref cursor, out bytes)))
        {
            return true;
        }

        int tocOffset = cursor;
        cursor += (flags & 4) != 0 ? 100 : 0;
        cursor += (flags & 8) != 0 ? 4 : 0;
        if (cursor > xing.Length)
            return true;

        int startTrim = 0, endTrim = 0;
        if (frames != 0 && xing.Length - cursor >= LameTagLength)
        {
            ReadOnlySpan<byte> extension = xing.Slice(cursor, LameTagLength);
            if ((extension.StartsWith("LAME"u8) || extension.StartsWith("Lavf"u8) || extension.StartsWith("Lavc"u8)) &&
                (extension[9] >> 4) == 0 &&
                HasValidTagCrc(data[..(offset + cursor + LameTagLength)]))
            {
                int encoderDelay = (extension[21] << 4) | (extension[22] >> 4);
                int encoderPadding = ((extension[22] & 15) << 8) | extension[23];
                if (encoderPadding >= DecoderDelay &&
                    encoderDelay + encoderPadding < (long)frames * frame.Header.SamplesPerFrame)
                {
                    startTrim = encoderDelay + DecoderDelay;
                    endTrim = encoderPadding - DecoderDelay;
                }
            }
        }

        ReadOnlyMemory<byte> toc = includeSeekTable && (flags & 4) != 0
            ? frame.Bytes.Slice(offset + tocOffset, 100) : default;
        metadata = new(true, frames, bytes, startTrim, endTrim, xing.StartsWith("Info"u8) ? "Info" : "Xing", toc);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=7B96D0
    // Hairs-Human:        PENDING
    private static bool HasTagAt(Mp3Frame frame, int offset, ReadOnlySpan<byte> signature)
    {
        ReadOnlySpan<byte> data = frame.Bytes.Span;
        if (data.Length - offset < signature.Length || !data[offset..].StartsWith(signature))
            return false;

        // Xing, Info and VBRI live in an empty first MPEG frame. In some
        // protected frames their fixed position overlaps the last side-info
        // bytes. Check the side-information prefix before the tag.
        int sideStart = frame.Header.SideInformationOffset;
        int sideEnd = Math.Min(offset, frame.Header.MainDataOffset);
        return data[sideStart..sideEnd].IndexOfAnyExcept((byte)0) < 0;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=D8DAED
    // Hairs-Human:        PENDING
    private static bool ReadField(ReadOnlySpan<byte> bytes, ref int offset, out uint value)
    {
        value = 0;
        if (bytes.Length - offset < sizeof(uint))
            return false;

        value = BinaryPrimitives.ReadUInt32BigEndian(bytes[offset..]);
        offset += sizeof(uint);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=64008E
    // Hairs-Human:        PENDING
    private static bool HasValidTagCrc(ReadOnlySpan<byte> data)
    {
        // The LAME tag checksum uses reflected CRC-16, independent of the
        // MPEG frame's protection checksum.
        int crc = 0;
        foreach (byte value in data[..^2])
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xa001 : 0);
        }

        return crc == BinaryPrimitives.ReadUInt16BigEndian(data[^2..]);
    }
}
