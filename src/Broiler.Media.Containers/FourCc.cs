// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;

namespace Broiler.Media.Containers;

/// <summary>A four-byte identifier in byte order, independent of the container's size encoding.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=AC3C84
// Hairs-Human:        PENDING
public readonly record struct FourCc(uint Value)
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=188875
    // Hairs-Human:        PENDING
    public static FourCc FromBytes(ReadOnlySpan<byte> bytes) => new(BinaryPrimitives.ReadUInt32BigEndian(bytes));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=959065
    // Hairs-Human:        PENDING
    public override string ToString() => string.Create(4, Value, static (chars, value) =>
    {
        chars[0] = (char)(value >> 24);
        chars[1] = (char)((value >> 16) & 0xff);
        chars[2] = (char)((value >> 8) & 0xff);
        chars[3] = (char)(value & 0xff);
    });
}
