// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           11
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    High
// Criteria:         3/3
// Resource impact:  3/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=840CC7
// Hairs-Human:        PENDING
internal sealed class Mp3SpectralGranule(Mp3GranuleInfo info, Mp3Scalefactors scalefactors, short[] coefficients)
{
    public Mp3GranuleInfo Info { get; } = info;
    public Mp3Scalefactors Scalefactors { get; } = scalefactors;
    public ReadOnlyMemory<short> Coefficients { get; } = coefficients;
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3F36AC
// Hairs-Human:        PENDING
internal sealed class Mp3SpectralFrame(Mp3FrameHeader header, Mp3SpectralGranule[] granules)
{
    public Mp3FrameHeader Header { get; } = header;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C86C13
    // Hairs-Human:        PENDING
    public int GranuleCount => granules.Length / Header.Channels;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=659B1D
    // Hairs-Human:        PENDING
    public Mp3SpectralGranule GetGranule(int granule, int channel) => granules[granule * Header.Channels + channel];
}

// Hairs-AI:           Origin=AI; Spec=ISO/IEC-11172-3; IP=Low; Security=High; Resources=2; CS=8; CL=4; Fingerprint=17F51A
// Hairs-Falsified-If: a granule consumes bits belonging to a subsequent granule or a bad frame is committed to the reservoir
// Hairs-Human:        PENDING
internal sealed class Mp3MainDataDecoder
{
    private const int MaxReservoir = 511;
    private readonly byte[] _history = new byte[MaxReservoir];
    private readonly byte[] _mainData = new byte[MaxReservoir + Mp3FrameReader.MaximumFreeFormatFrameLength];
    private int _historyLength;
    private long? _nextOffset;
    private Mp3FrameHeader _previousHeader;
    private bool _hasDecoded;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=FB6A83
    // Hairs-Human:        PENDING
    public void Reset()
    {
        _historyLength = 0;
        _nextOffset = null;
        _hasDecoded = false;
    }

    // A null result means that the stream started with a back-pointer to
    // unavailable history. Once a frame has decoded, the same condition is invalid.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=5B135E
    // Hairs-Human:        PENDING
    public Mp3SpectralFrame? Decode(Mp3Frame frame)
    {
        Mp3FrameHeader header = frame.Header;
        if (_nextOffset != frame.Offset || !_previousHeader.IsCompatibleWith(header))
            Reset();

        Mp3SideInformation side = Mp3SideInformation.Parse(frame);
        int back = side.MainDataBegin;
        ReadOnlySpan<byte> payload = frame.MainData.Span;
        if (side.MainDataBits > (back + payload.Length) * 8)
            throw Invalid("MP3 exceeds the available frame and reservoir bit budget.", frame.Offset);

        int copiedHistory = Math.Min(back, _historyLength);
        int missing = back - copiedHistory;
        if (missing != 0 && _hasDecoded)
            throw Invalid("MP3 frame refers to unavailable reservoir bytes.", frame.Offset);

        _history.AsSpan(_historyLength - copiedHistory, copiedHistory).CopyTo(_mainData);
        payload.CopyTo(_mainData.AsSpan(copiedHistory));
        ReadOnlySpan<byte> available = _mainData.AsSpan(0, copiedHistory + payload.Length);
        int usedBytes = (side.MainDataBits + 7) / 8;
        Mp3SpectralFrame? result = null;
        if (missing == 0)
        {
            result = DecodeGranules(frame, side, available);
            _hasDecoded = true;
        }

        // The next main-data start is byte-aligned. Keep only unused bytes
        // after the current granules and bound them to an addressable tail.
        int tailStart = Math.Max(0, usedBytes - missing);
        ReadOnlySpan<byte> tail = available[tailStart..];
        int capacity = header.Version == Mp3Version.Mpeg1 ? MaxReservoir : 255;
        _historyLength = Math.Min(tail.Length, capacity);
        tail[^_historyLength..].CopyTo(_history);
        _nextOffset = checked(frame.Offset + frame.Bytes.Length);
        _previousHeader = header;
        return result;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=2157E2
    // Hairs-Falsified-If: malformed or truncated input to DecodeGranules(Mp3Frame, Mp3SideInformation, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static Mp3SpectralFrame DecodeGranules(Mp3Frame frame, Mp3SideInformation side, ReadOnlySpan<byte> mainData)
    {
        Mp3FrameHeader header = frame.Header;
        int channels = header.Channels;
        var result = new Mp3SpectralGranule[side.GranuleCount * channels];
        int start = 0;
        for (int granule = 0; granule < side.GranuleCount; granule++)
        {
            for (int channel = 0; channel < channels; channel++)
            {
                Mp3GranuleInfo info = side.GetGranule(granule, channel);
                var bits = new Mp3BitReader(mainData, start, info.Part23Length, frame.Offset);
                Mp3Scalefactors? previous = granule == 0 ? null : result[channel].Scalefactors;
                Mp3Scalefactors factors = Mp3ScalefactorDecoder.Read(ref bits, header, info, channel,
                    granule == 0 ? 0 : side.GetScfsi(channel), previous, frame.Offset);
                short[] coefficients = DecodeCoefficients(ref bits, info);
                result[granule * channels + channel] = new(info, factors, coefficients);
                start += info.Part23Length;
            }
        }

        return new(header, result);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=BB37EA
    // Hairs-Falsified-If: malformed or truncated input to DecodeCoefficients(ref Mp3BitReader, Mp3GranuleInfo) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static short[] DecodeCoefficients(ref Mp3BitReader bits, Mp3GranuleInfo info)
    {
        var coefficients = new short[Mp3GranuleInfo.SpectralLines];
        int line = 0;
        int bigEnd = info.BigValues * 2;
        for (; line < bigEnd; line += 2)
            Mp3Huffman.ReadPair(ref bits, info.GetTable(line), out coefficients[line], out coefficients[line + 1]);

        // A final partial quadruple is stuffing. Its signs must also fit,
        // and a quad may not overrun the 576-line spectrum.
        for (; line + 4 <= coefficients.Length && bits.Remaining != 0; line += 4)
        {
            if (!Mp3Huffman.TryReadQuad(ref bits, info.Count1TableB, coefficients.AsSpan(line, 4)))
                break;
        }

        return coefficients;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2774DE
    // Hairs-Human:        PENDING
    private static MediaException Invalid(string message, long offset) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, byteOffset: offset));
}
