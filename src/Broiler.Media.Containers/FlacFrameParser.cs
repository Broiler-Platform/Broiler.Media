// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   23
// Annotated:        23/23
// Exempt:           2
// Human-reviewed:   0/23
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       23
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Threading;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=58A278
// Hairs-Human:        PENDING
internal readonly record struct FlacFrameLayout(long Number, bool VariableBlockSize, int Samples, int Length);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=957792
// Hairs-Human:        PENDING
internal sealed class FlacIncompleteException : Exception;

// RFC 9639 frame grammar. Walking the subframes locates the footer without
// treating sync-shaped bytes in residuals as the start of another frame.
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=F8DBA3
// Hairs-Human:        PENDING
internal static class FlacFrameParser
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=74F976
    // Hairs-Human:        PENDING
    public static FlacFrameLayout Parse(ReadOnlySpan<byte> data, FlacStreamInfo stream, long offset, CancellationToken ct,
        long[][]? samples = null)
    {
        if (data.Length < 4)
            throw new FlacIncompleteException();
        byte mode = data[1];
        int blockCode = data[2] >> 4, rateCode = data[2] & 15, assignment = data[3] >> 4;
        int channels = assignment < 8 ? assignment + 1 : 2;
        int depth = ((data[3] >> 1) & 7) switch
        {
            0 => stream.BitsPerSample, 1 => 8, 2 => 12, 4 => 16, 5 => 20, 6 => 24, 7 => 32, _ => 0,
        };
        if (data[0] != 0xff || (mode & 0xfe) != 0xf8 || (data[3] & 1) != 0 || blockCode == 0 ||
            rateCode == 15 || assignment > 10 || channels != stream.Channels || depth != stream.BitsPerSample)
            throw Invalid("Invalid FLAC frame header.", offset);

        var bits = new FrameBits(data, 32, offset, ct);
        bool variable = (mode & 1) != 0;
        long number = ReadNumber(ref bits, variable);
        int block = blockCode switch
        {
            1 => 192,
            >= 2 and <= 5 => 576 << (blockCode - 2),
            6 => (int)bits.Read(8) + 1,
            7 => (int)bits.Read(16) + 1,
            _ => 256 << (blockCode - 8),
        };
        int rate = rateCode switch
        {
            0 => stream.SampleRate, 1 => 88_200, 2 => 176_400, 3 => 192_000, 4 => 8_000, 5 => 16_000,
            6 => 22_050, 7 => 24_000, 8 => 32_000, 9 => 44_100, 10 => 48_000, 11 => 96_000,
            12 => (int)bits.Read(8) * 1000, 13 => (int)bits.Read(16), _ => (int)bits.Read(16) * 10,
        };
        int crcOffset = bits.BytePosition;
        byte headerCrc = (byte)bits.Read(8);
        if (block > stream.MaximumBlockSize || rate != stream.SampleRate || Crc(data[..crcOffset], 8, 7, ct) != headerCrc)
            throw Invalid("Invalid FLAC block size, sample rate, or header CRC.", offset);

        for (int channel = 0; channel < channels; channel++)
        {
            ct.ThrowIfCancellationRequested();
            int channelDepth = depth + (assignment == 9 && channel == 0 || assignment is 8 or 10 && channel == 1 ? 1 : 0);
            long[]? output = samples is null ? null : samples[channel];
            ReadSubframe(ref bits, block, channelDepth, output);
        }

        bits.Align();
        crcOffset = bits.BytePosition;
        uint expected = (uint)bits.Read(16);
        if (Crc(data[..crcOffset], 16, 0x8005, ct) != expected)
            throw Invalid("FLAC frame CRC does not match.", offset);
        int length = bits.BytePosition;
        if (stream.MaximumFrameSize != 0 && length > stream.MaximumFrameSize ||
            stream.MinimumFrameSize != 0 && length < stream.MinimumFrameSize)
            throw Invalid("FLAC frame length disagrees with STREAMINFO.", offset);

        if (samples is not null && assignment >= 8)
            Decorrelate(samples, block, assignment, depth, offset, ct);
        return new FlacFrameLayout(number, variable, block, length);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=215968
    // Hairs-Human:        PENDING
    public static FlacFrameLayout ParsePacket(ReadOnlySpan<byte> data, FlacStreamInfo stream, long offset,
        CancellationToken ct, long[][]? samples = null)
    {
        try
        {
            FlacFrameLayout frame = Parse(data, stream, offset, ct, samples);
            if (frame.Length != data.Length)
                throw Invalid("FLAC packet contains trailing data.", offset + frame.Length);
            return frame;
        }
        catch (FlacIncompleteException)
        {
            throw Invalid("Truncated FLAC frame.", offset);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DB62C6
    // Hairs-Human:        PENDING
    private static long ReadNumber(ref FrameBits bits, bool variable)
    {
        int first = (int)bits.Read(8);
        if (first < 128)
            return first;
        int leading = 0;
        for (int mask = 0x80; (first & mask) != 0; mask >>= 1)
            leading++;
        if (leading is < 2 or > 7 || (!variable && leading > 6))
            throw Invalid("Invalid FLAC frame or sample number.", bits.Offset);
        long value = first & (0x7f >> leading);
        for (int i = 1; i < leading; i++)
        {
            int next = (int)bits.Read(8);
            if ((next & 0xc0) != 0x80)
                throw Invalid("Invalid FLAC frame or sample number continuation.", bits.Offset);
            value = (value << 6) | (uint)(next & 63);
        }
        int previousBits = leading == 2 ? 7 : leading * 5 - 4;
        if (value < (1L << previousBits))
            throw Invalid("Overlong FLAC frame or sample number.", bits.Offset);
        return value;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=595AC4
    // Hairs-Falsified-If: malformed or truncated input to ReadSubframe(ref FrameBits, int, int, long[]?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static void ReadSubframe(ref FrameBits bits, int block, int depth, long[]? output)
    {
        if (bits.Read(1) != 0)
            throw Invalid("Invalid FLAC subframe padding.", bits.Offset);
        int type = (int)bits.Read(6);
        int wasted = bits.Read(1) == 0 ? 0 : (int)bits.Unary((uint)depth) + 1;
        int effective = depth - wasted;
        if (effective <= 0)
            throw Invalid("Invalid FLAC wasted bits.", bits.Offset);

        if (type == 0)
        {
            long value = bits.Signed(effective) << wasted;
            if (output is not null)
                output.AsSpan(0, block).Fill(value);
            return;
        }
        if (type == 1)
        {
            if (output is null)
                bits.Skip((long)block * effective);
            else
            {
                for (int i = 0; i < block; i++)
                    output[i] = bits.Signed(effective) << wasted;
            }
            return;
        }

        bool fixedPredictor = type is >= 8 and <= 12;
        if (!fixedPredictor && type < 32)
            throw Invalid("Reserved FLAC subframe type.", bits.Offset);
        int order = fixedPredictor ? type - 8 : type - 31;
        if (order >= block)
            throw Invalid("FLAC predictor exceeds its block length.", bits.Offset);

        for (int i = 0; i < order; i++)
        {
            long sample = bits.Signed(effective);
            if (output is not null)
                output[i] = sample;
        }

        Span<int> coefficients = stackalloc int[32];
        int shift = 0;
        if (fixedPredictor)
        {
            ReadOnlySpan<int> fixedCoefficients = order switch
            {
                0 => [], 1 => [1], 2 => [2, -1], 3 => [3, -3, 1], _ => [4, -6, 4, -1],
            };
            fixedCoefficients.CopyTo(coefficients);
        }
        else
        {
            int precision = (int)bits.Read(4) + 1;
            shift = (int)bits.Signed(5);
            if (precision == 16 || shift < 0)
                throw Invalid("Invalid FLAC LPC coefficient precision or shift.", bits.Offset);
            for (int i = 0; i < order; i++)
                coefficients[i] = (int)bits.Signed(precision);
        }

        ReadResidual(ref bits, block, order, coefficients[..order], shift, effective, output);
        if (output is not null && wasted != 0)
        {
            for (int i = 0; i < block; i++)
                output[i] <<= wasted;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=20E9A9
    // Hairs-Human:        PENDING
    private static void ReadResidual(ref FrameBits bits, int block, int order, scoped ReadOnlySpan<int> coefficients,
        int shift, int depth, long[]? output)
    {
        int method = (int)bits.Read(2);
        int partitions = 1 << (int)bits.Read(4);
        int partitionSize = block / partitions;
        if (method > 1 || block % partitions != 0 || partitionSize <= order)
            throw Invalid("Invalid FLAC residual partition.", bits.Offset);

        int width = method + 4, maximum = (1 << width) - 1;
        int index = order;
        for (int part = 0; part < partitions; part++)
        {
            int count = partitionSize - (part == 0 ? order : 0);
            int parameter = (int)bits.Read(width);
            bool escape = parameter == maximum;
            int rawBits = escape ? (int)bits.Read(5) : 0;
            if (escape && output is null)
            {
                bits.Skip((long)count * rawBits);
                continue;
            }
            for (int i = 0; i < count; i++)
            {
                if ((i & 1023) == 0)
                    bits.CheckCancellation();
                long residual;
                if (escape)
                    residual = bits.Signed(rawBits);
                else
                {
                    ulong folded = (bits.Unary(uint.MaxValue >> parameter) << parameter) | bits.Read(parameter);
                    if (folded == uint.MaxValue)
                        throw Invalid("FLAC residual exceeds its signed range.", bits.Offset);
                    residual = (long)(folded >> 1) ^ -(long)(folded & 1);
                }
                if (output is null)
                    continue;

                long predicted = 0;
                for (int j = 0; j < order; j++)
                    predicted += (long)coefficients[j] * output[index - j - 1];
                long sample = residual + (predicted >> shift);
                RequireDepth(sample, depth, bits.Offset);
                output[index++] = sample;
            }
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=6B6D93
    // Hairs-Human:        PENDING
    private static void Decorrelate(long[][] samples, int block, int assignment, int depth, long offset, CancellationToken ct)
    {
        for (int i = 0; i < block; i++)
        {
            if ((i & 1023) == 0)
                ct.ThrowIfCancellationRequested();
            long left = samples[0][i], right = samples[1][i];
            if (assignment == 8)
                right = left - right;
            else if (assignment == 9)
                left += right;
            else
            {
                long side = right;
                long mid = (left << 1) | (side & 1);
                left = (mid + side) >> 1;
                right = (mid - side) >> 1;
            }
            RequireDepth(left, depth, offset);
            RequireDepth(right, depth, offset);
            samples[0][i] = left;
            samples[1][i] = right;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=02D846
    // Hairs-Human:        PENDING
    private static void RequireDepth(long value, int depth, long offset)
    {
        long bound = 1L << (depth - 1);
        if (value < -bound || value >= bound)
            throw Invalid("FLAC reconstructed sample exceeds its bit depth.", offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=5EB26D
    // Hairs-Human:        PENDING
    private static uint Crc(ReadOnlySpan<byte> data, int width, uint polynomial, CancellationToken ct)
    {
        uint crc = 0, high = 1u << (width - 1), mask = (high << 1) - 1;
        for (int i = 0; i < data.Length; i++)
        {
            if ((i & 4095) == 0)
                ct.ThrowIfCancellationRequested();
            crc ^= (uint)data[i] << (width - 8);
            for (int bit = 0; bit < 8; bit++)
                crc = ((crc << 1) ^ ((crc & high) != 0 ? polynomial : 0)) & mask;
        }
        return crc;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9929F0
    // Hairs-Human:        PENDING
    internal static MediaException Invalid(string message, long offset) => ContainerStream.Invalid(message, offset);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B3F431
    // Hairs-Human:        PENDING
    internal static MediaException Limit(string message, long offset) =>
        new(new MediaError(MediaErrorCode.LimitExceeded, message, byteOffset: offset));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=790649
    // Hairs-Human:        PENDING
    private ref struct FrameBits(ReadOnlySpan<byte> data, long start, long offset, CancellationToken ct)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private long _position = start;
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=5FB446
        // Hairs-Human:        PENDING
        public readonly int BytePosition => (int)(_position / 8);
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9C94C8
        // Hairs-Human:        PENDING
        public readonly long Offset => offset + BytePosition;
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DE666C
        // Hairs-Human:        PENDING
        public readonly void CheckCancellation() => ct.ThrowIfCancellationRequested();

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F222EC
        // Hairs-Human:        PENDING
        public ulong Read(int count)
        {
            Require(count);
            ulong result = 0;
            while (count != 0)
            {
                int available = 8 - (int)(_position & 7);
                int take = Math.Min(available, count);
                uint value = (uint)_data[BytePosition] >> (available - take);
                result = (result << take) | (value & ((1u << take) - 1));
                _position += take;
                count -= take;
            }
            return result;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=821DE8
        // Hairs-Human:        PENDING
        public long Signed(int count)
        {
            if (count == 0)
                return 0;
            ulong value = Read(count), sign = 1UL << (count - 1);
            return (long)(value ^ sign) - (long)sign;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=029211
        // Hairs-Human:        PENDING
        public ulong Unary(uint maximum)
        {
            ulong zeros = 0;
            while (true)
            {
                Require(1);
                int available = 8 - (int)(_position & 7);
                uint value = (uint)_data[BytePosition] & ((1u << available) - 1);
                if (value != 0)
                {
                    int leading = System.Numerics.BitOperations.LeadingZeroCount(value) - (32 - available);
                    zeros += (uint)leading;
                    _position += leading + 1;
                    break;
                }
                _position += available;
                zeros += (uint)available;
                if ((BytePosition & 4095) == 0)
                    CheckCancellation();
                if (zeros > maximum)
                    throw Invalid("FLAC unary code exceeds its range.", Offset);
            }
            return zeros <= maximum ? zeros : throw Invalid("FLAC unary code exceeds its range.", Offset);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=51C847
        // Hairs-Human:        PENDING
        public void Skip(long count)
        {
            Require(count);
            _position += count;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=90E3C9
        // Hairs-Human:        PENDING
        public void Align()
        {
            int padding = (int)((8 - (_position & 7)) & 7);
            if (Read(padding) != 0)
                throw Invalid("Invalid FLAC frame padding.", Offset);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4E13B6
        // Hairs-Human:        PENDING
        private readonly void Require(long count)
        {
            if (count > _data.Length * 8L - _position)
                throw new FlacIncompleteException();
        }
    }
}
