// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   22
// Annotated:        22/22
// Exempt:           17
// Human-reviewed:   0/22
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  0/10 max
// Unverified:       22
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;

namespace Broiler.Media.Containers.Mp3;

public enum Mp3Version
{
    Mpeg25 = 0,
    Mpeg2 = 2,
    Mpeg1 = 3,
}

public enum Mp3ChannelMode
{
    Stereo,
    JointStereo,
    DualChannel,
    Mono,
}

/// <summary>A parsed MPEG Layer III frame header.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=2B5D49
// Hairs-Human:        PENDING
public readonly struct Mp3FrameHeader
{
    public const int Size = 4;

    private readonly uint _bits;

    private Mp3FrameHeader(uint bits) => _bits = bits;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=909FFF
    // Hairs-Human:        PENDING
    public Mp3Version Version => (Mp3Version)((_bits >> 19) & 3);
    public int Layer => 3;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=5D6AF6
    // Hairs-Human:        PENDING
    public int BitrateIndex => (int)((_bits >> 12) & 15);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F4FADB
    // Hairs-Human:        PENDING
    public int SampleRateIndex => (int)((_bits >> 10) & 3);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D1ACEB
    // Hairs-Human:        PENDING
    public int Padding => (int)((_bits >> 9) & 1);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3BA1E8
    // Hairs-Human:        PENDING
    public bool HasCrc => (_bits & 0x10000) == 0;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=7B55B5
    // Hairs-Human:        PENDING
    public Mp3ChannelMode ChannelMode => (Mp3ChannelMode)((_bits >> 6) & 3);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=45CEA4
    // Hairs-Human:        PENDING
    public int ModeExtension => (int)((_bits >> 4) & 3);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=4D430D
    // Hairs-Human:        PENDING
    public int Channels => ChannelMode == Mp3ChannelMode.Mono ? 1 : 2;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D7DAC5
    // Hairs-Human:        PENDING
    public bool IsFreeFormat => BitrateIndex == 0;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=DB20F6
    // Hairs-Human:        PENDING
    public int SamplesPerFrame => Version == Mp3Version.Mpeg1 ? 1152 : 576;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=370A67
    // Hairs-Human:        PENDING
    public int SampleRate
    {
        get
        {
            ReadOnlySpan<int> mpeg1Rates = [44_100, 48_000, 32_000];
            int divisor = Version == Mp3Version.Mpeg1 ? 1 : Version == Mp3Version.Mpeg2 ? 2 : 4;
            return mpeg1Rates[SampleRateIndex] / divisor;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D177D3
    // Hairs-Human:        PENDING
    public int? BitrateKbps
    {
        get
        {
            ReadOnlySpan<int> mpeg1 = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320];
            ReadOnlySpan<int> mpeg2 = [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160];
            if (IsFreeFormat)
                return null;

            return (Version == Mp3Version.Mpeg1 ? mpeg1 : mpeg2)[BitrateIndex];
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F92878
    // Hairs-Human:        PENDING
    public int? FrameLength => BitrateKbps is int bitrate
        ? SamplesPerFrame / 8 * bitrate * 1000 / SampleRate + Padding
        : null;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=BBF921
    // Hairs-Human:        PENDING
    public int SideInformationOffset => Size + (HasCrc ? 2 : 0);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F1D6D9
    // Hairs-Human:        PENDING
    public int SideInformationLength => Version == Mp3Version.Mpeg1
        ? (Channels == 1 ? 17 : 32)
        : (Channels == 1 ? 9 : 17);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D254B3
    // Hairs-Human:        PENDING
    public int MainDataOffset => SideInformationOffset + SideInformationLength;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=DB368E
    // Hairs-Human:        PENDING
    public bool IsCompatibleWith(Mp3FrameHeader next) =>
        Version == next.Version && SampleRateIndex == next.SampleRateIndex && IsFreeFormat == next.IsFreeFormat;

    // Hairs-AI:           Origin=AI; Spec=ISO/IEC-11172-3,ISO/IEC-13818-3; IP=Low; Security=High; Resources=0; CS=9; CL=2; Fingerprint=FA54D9
    // Hairs-Falsified-If: reserved MPEG version, layer, bitrate, sample rate or emphasis bits pass validation
    // Hairs-Human:        PENDING
    public static bool TryParse(ReadOnlySpan<byte> bytes, out Mp3FrameHeader header)
    {
        header = default;
        if (bytes.Length < Size)
            return false;

        uint bits = BinaryPrimitives.ReadUInt32BigEndian(bytes);
        if ((bits & 0xffe00000) != 0xffe00000 || ((bits >> 19) & 3) == 1 ||
            ((bits >> 17) & 3) != 1 || ((bits >> 12) & 15) == 15 ||
            ((bits >> 10) & 3) == 3 || (bits & 3) == 2)
        {
            return false;
        }

        var candidate = new Mp3FrameHeader(bits);
        if (candidate.FrameLength is int length && length < candidate.MainDataOffset)
            return false;

        header = candidate;
        return true;
    }
}

/// <summary>An encoded MPEG Layer III frame with independently owned bytes.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=01A396
// Hairs-Human:        PENDING
public sealed class Mp3Frame
{
    internal Mp3Frame(long offset, Mp3FrameHeader header, byte[] bytes)
    {
        Offset = offset;
        Header = header;
        Bytes = bytes;
    }

    /// <summary>Byte offset from the start of input, including skipped tags.</summary>
    public long Offset { get; }
    public Mp3FrameHeader Header { get; }
    public ReadOnlyMemory<byte> Bytes { get; }
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=C3CE66
    // Hairs-Human:        PENDING
    public ReadOnlyMemory<byte> SideInformation => Bytes.Slice(Header.SideInformationOffset, Header.SideInformationLength);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3E34FD
    // Hairs-Human:        PENDING
    public ReadOnlyMemory<byte> MainData => Bytes[Header.MainDataOffset..];
}
