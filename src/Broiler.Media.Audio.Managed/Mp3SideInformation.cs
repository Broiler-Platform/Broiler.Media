// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        12/12
// Exempt:           12
// Human-reviewed:   0/12
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  2/10 max
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

internal enum Mp3BlockType
{
    Long,
    Start,
    Short,
    Stop,
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=31A713
// Hairs-Human:        PENDING
internal readonly record struct Mp3GranuleInfo(
    int Part23Length, int BigValues, int GlobalGain, int ScalefactorCompress,
    Mp3BlockType BlockType, bool MixedBlock, int Table0, int Table1, int Table2,
    int Region1Start, int Region2Start, int SubblockGain0, int SubblockGain1,
    int SubblockGain2, bool Preflag, bool ScalefactorScale, bool Count1TableB)
{
    public const int SpectralLines = 576;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=530D51
    // Hairs-Human:        PENDING
    public bool IsMixedShort => BlockType == Mp3BlockType.Short && MixedBlock;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=644E40
    // Hairs-Human:        PENDING
    public int GetTable(int line) => line < Region1Start ? Table0 : line < Region2Start ? Table1 : Table2;
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=C28EDC
// Hairs-Human:        PENDING
internal sealed class Mp3SideInformation
{
    private readonly Mp3GranuleInfo[] _granules;
    private readonly int _channels;
    private readonly int _scfsi;

    private Mp3SideInformation(int mainDataBegin, int channels, int scfsi, Mp3GranuleInfo[] granules, int mainDataBits)
    {
        MainDataBegin = mainDataBegin;
        MainDataBits = mainDataBits;
        _channels = channels;
        _scfsi = scfsi;
        _granules = granules;
    }

    public int MainDataBegin { get; }
    public int MainDataBits { get; }
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=7C8053
    // Hairs-Human:        PENDING
    public int GranuleCount => _granules.Length / _channels;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=06BC2C
    // Hairs-Human:        PENDING
    public int GetScfsi(int channel) => (_scfsi >> (4 * (_channels - 1 - channel))) & 15;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=26B04C
    // Hairs-Human:        PENDING
    public Mp3GranuleInfo GetGranule(int granule, int channel) => _granules[granule * _channels + channel];

    // Hairs-AI:           Origin=AI; Spec=ISO/IEC-11172-3,ISO/IEC-13818-3; IP=Low; Security=High; Resources=1; Fingerprint=60B95E
    // Hairs-Falsified-If: a bad protection word, reserved Huffman selector or impossible spectral pair count yields usable side information
    // Hairs-Human:        PENDING
    public static Mp3SideInformation Parse(Mp3Frame frame)
    {
        Mp3FrameHeader header = frame.Header;
        bool mpeg1 = header.Version == Mp3Version.Mpeg1;
        if (header.HasCrc)
            ValidateCrc(frame);

        var bits = new Mp3BitReader(frame.SideInformation.Span, 0, header.SideInformationLength * 8, frame.Offset);
        int mainDataBegin = bits.Read(mpeg1 ? 9 : 8);
        int channels = header.Channels;
        int privateBits = mpeg1 ? (channels == 1 ? 5 : 3) : channels;
        bits.Read(privateBits);
        int scfsi = mpeg1 ? bits.Read(channels * 4) : 0;
        var granules = new Mp3GranuleInfo[channels * (mpeg1 ? 2 : 1)];
        int mainDataBits = 0;
        for (int index = 0; index < granules.Length; index++)
        {
            Mp3GranuleInfo granule = ReadGranule(ref bits, header, frame.Offset);
            granules[index] = granule;
            mainDataBits += granule.Part23Length;
        }

        return new(mainDataBegin, channels, scfsi, granules, mainDataBits);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=5E04D5
    // Hairs-Human:        PENDING
    private static Mp3GranuleInfo ReadGranule(ref Mp3BitReader bits, Mp3FrameHeader header, long offset)
    {
        int length = bits.Read(12);
        int bigValues = bits.Read(9);
        if (bigValues > Mp3GranuleInfo.SpectralLines / 2)
            throw Invalid("MP3 big_values exceeds the granule spectrum.", offset);

        int gain = bits.Read(8);
        bool mpeg1 = header.Version == Mp3Version.Mpeg1;
        int compress = bits.Read(mpeg1 ? 4 : 9);
        Mp3BlockType block = Mp3BlockType.Long;
        bool mixed = false;
        int table0, table1, region1Start, region2Start;
        int table2 = 0;
        int subGain0 = 0, subGain1 = 0, subGain2 = 0;
        ReadOnlySpan<byte> longBands = Mp3ScalefactorBands.GetLongWidths(header);
        if (bits.Read(1) != 0)
        {
            block = (Mp3BlockType)bits.Read(2);
            if (block == Mp3BlockType.Long)
                throw Invalid("MP3 window switching specifies a reserved block type.", offset);

            mixed = bits.Read(1) != 0;
            table0 = bits.Read(5);
            table1 = bits.Read(5);
            subGain0 = bits.Read(3);
            subGain1 = bits.Read(3);
            subGain2 = bits.Read(3);

            // MPEG-2.5 is a de facto extension. Its switched boundaries use
            // the long-band indices used by mpg123, including 8 kHz.
            region1Start = header.Version == Mp3Version.Mpeg25
                ? Mp3ScalefactorBands.Sum(longBands, block == Mp3BlockType.Short && !mixed ? 6 : 8)
                : (mpeg1 || block == Mp3BlockType.Short ? 36 : 54);
            region2Start = Mp3GranuleInfo.SpectralLines;
        }
        else
        {
            table0 = bits.Read(5);
            table1 = bits.Read(5);
            table2 = bits.Read(5);
            int firstBands = bits.Read(4) + 1;
            int secondBands = bits.Read(3) + 1;
            region1Start = Mp3ScalefactorBands.Sum(longBands, firstBands);
            // Counts can describe an empty final region. Cap its boundary at
            // the end of the spectrum before indexing the band widths.
            region2Start = Mp3ScalefactorBands.Sum(longBands, Math.Min(firstBands + secondBands, longBands.Length));
        }

        if (!Mp3Huffman.IsPairTable(table0) || !Mp3Huffman.IsPairTable(table1) || !Mp3Huffman.IsPairTable(table2))
            throw Invalid("MP3 side information selects a reserved Huffman table.", offset);

        bool preflag = mpeg1 && bits.Read(1) != 0;
        bool scale = bits.Read(1) != 0;
        bool count1TableB = bits.Read(1) != 0;
        return new(length, bigValues, gain, compress, block, mixed, table0, table1, table2,
            region1Start, region2Start, subGain0, subGain1, subGain2, preflag, scale, count1TableB);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=989B55
    // Hairs-Human:        PENDING
    private static void ValidateCrc(Mp3Frame frame)
    {
        ReadOnlySpan<byte> bytes = frame.Bytes.Span;
        ushort stored = BinaryPrimitives.ReadUInt16BigEndian(bytes[Mp3FrameHeader.Size..]);
        ushort crc = UpdateCrc(0xffff, bytes.Slice(2, 2));
        crc = UpdateCrc(crc, frame.SideInformation.Span);
        if (crc != stored)
            throw Invalid("MP3 frame CRC mismatch.", frame.Offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=E92D5F
    // Hairs-Human:        PENDING
    private static ushort UpdateCrc(ushort crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            crc ^= (ushort)(value << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x8005 : 0));
        }

        return crc;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=2774DE
    // Hairs-Human:        PENDING
    private static MediaException Invalid(string message, long offset) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, byteOffset: offset));
}
