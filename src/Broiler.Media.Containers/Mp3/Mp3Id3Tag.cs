// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        7/7
// Exempt:           2
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Containers.Mp3;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=A99FD1
// Hairs-Human:        PENDING
internal readonly record struct Mp3Id3Tag(int BodyLength, bool HasFooter)
{
    public const int HeaderSize = 10;
    public const int Id3v1Size = 128;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=FA7485
    // Hairs-Human:        PENDING
    public int TotalLength => HeaderSize + BodyLength + (HasFooter ? HeaderSize : 0);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=62C295
    // Hairs-Human:        PENDING
    public static bool StartsId3v2(ReadOnlySpan<byte> bytes) => bytes.StartsWith("ID3"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=CD2B88
    // Hairs-Human:        PENDING
    public static bool StartsId3v1(ReadOnlySpan<byte> bytes) => bytes.StartsWith("TAG"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=717777
    // Hairs-Human:        PENDING
    public static bool StartsTrailingTag(ReadOnlySpan<byte> bytes) => StartsId3v1(bytes) || StartsId3v2(bytes);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=DC4886
    // Hairs-Human:        PENDING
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

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=F26B8C
    // Hairs-Human:        PENDING
    public static bool FooterMatches(ReadOnlySpan<byte> header, ReadOnlySpan<byte> footer) =>
        footer.StartsWith("3DI"u8) && footer[3..].SequenceEqual(header[3..]);
}
