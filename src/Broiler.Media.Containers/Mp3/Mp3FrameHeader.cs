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
public readonly struct Mp3FrameHeader
{
    public const int Size = 4;

    private readonly uint _bits;

    private Mp3FrameHeader(uint bits) => _bits = bits;

    public Mp3Version Version => (Mp3Version)((_bits >> 19) & 3);
    public int Layer => 3;
    public int BitrateIndex => (int)((_bits >> 12) & 15);
    public int SampleRateIndex => (int)((_bits >> 10) & 3);
    public int Padding => (int)((_bits >> 9) & 1);
    public bool HasCrc => (_bits & 0x10000) == 0;
    public Mp3ChannelMode ChannelMode => (Mp3ChannelMode)((_bits >> 6) & 3);
    public int ModeExtension => (int)((_bits >> 4) & 3);
    public int Channels => ChannelMode == Mp3ChannelMode.Mono ? 1 : 2;
    public bool IsFreeFormat => BitrateIndex == 0;
    public int SamplesPerFrame => Version == Mp3Version.Mpeg1 ? 1152 : 576;

    public int SampleRate
    {
        get
        {
            ReadOnlySpan<int> mpeg1Rates = [44_100, 48_000, 32_000];
            int divisor = Version == Mp3Version.Mpeg1 ? 1 : Version == Mp3Version.Mpeg2 ? 2 : 4;
            return mpeg1Rates[SampleRateIndex] / divisor;
        }
    }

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

    public int? FrameLength => BitrateKbps is int bitrate
        ? SamplesPerFrame / 8 * bitrate * 1000 / SampleRate + Padding
        : null;

    public int SideInformationOffset => Size + (HasCrc ? 2 : 0);
    public int SideInformationLength => Version == Mp3Version.Mpeg1
        ? (Channels == 1 ? 17 : 32)
        : (Channels == 1 ? 9 : 17);
    public int MainDataOffset => SideInformationOffset + SideInformationLength;

    public bool IsCompatibleWith(Mp3FrameHeader next) =>
        Version == next.Version && SampleRateIndex == next.SampleRateIndex && IsFreeFormat == next.IsFreeFormat;

    // Broiler-AI:           Origin=AI; IP=Low; Security=High; Resources=ISO/IEC-11172-3,ISO/IEC-13818-3; Fingerprint=TBF
    // Broiler-Falsified-If: reserved MPEG version, layer, bitrate, sample rate or emphasis bits pass validation
    // Broiler-Human:        PENDING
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
    public ReadOnlyMemory<byte> SideInformation => Bytes.Slice(Header.SideInformationOffset, Header.SideInformationLength);
    public ReadOnlyMemory<byte> MainData => Bytes[Header.MainDataOffset..];
}
