using System;
using System.Numerics;
using System.Threading;

namespace Broiler.Media.Containers;

// Read the setup grammar through the mode table. Audio payload after the mode is opaque.
internal sealed class VorbisPacketTiming(int shortBlock, int longBlock, bool[] modes)
{
    private int _previousBlock;

    public int Duration(ReadOnlySpan<byte> packet, long offset)
    {
        var bits = new Bits(packet, offset);
        bits.Expect(1, 0);
        int mode = bits.Read(ILog(modes.Length - 1));
        if (mode >= modes.Length)
            throw Invalid(offset);
        bool isLong = modes[mode];
        int block = isLong ? longBlock : shortBlock;
        int previous = _previousBlock == 0 ? block : _previousBlock;
        if (isLong)
        {
            int signaledPrevious = bits.Read(1) == 0 ? shortBlock : longBlock;
            bits.Skip(1); // Next window size.
            if (_previousBlock == 0)
                previous = signaledPrevious;
        }

        int duration = (previous + block) / 4;
        _previousBlock = block;
        return duration;
    }

    public static VorbisPacketTiming Parse(ReadOnlySpan<byte> setup, int channels, int shortBlock, int longBlock,
        long offset, CancellationToken cancellationToken)
    {
        var bits = new Bits(setup, offset);
        int count = bits.Read(8) + 1;
        for (int i = 0; i < count; i++)
            SkipCodebook(ref bits, cancellationToken);

        count = bits.Read(6) + 1;
        for (int i = 0; i < count; i++)
            bits.Expect(16, 0);

        int floors = bits.Read(6) + 1;
        for (int i = 0; i < floors; i++)
            SkipFloor(ref bits);

        int residues = bits.Read(6) + 1;
        for (int i = 0; i < residues; i++)
            SkipResidue(ref bits);

        int mappings = bits.Read(6) + 1;
        for (int i = 0; i < mappings; i++)
            SkipMapping(ref bits, channels, floors, residues);

        var modes = new bool[bits.Read(6) + 1];
        for (int i = 0; i < modes.Length; i++)
        {
            modes[i] = bits.Read(1) != 0;
            bits.Expect(16, 0);
            bits.Expect(16, 0);
            if (bits.Read(8) >= mappings)
                throw Invalid(offset);
        }
        bits.Expect(1, 1);
        return new VorbisPacketTiming(shortBlock, longBlock, modes);
    }

    private static void SkipCodebook(ref Bits bits, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bits.Expect(24, 0x564342);
        int dimensions = bits.Read(16);
        int entries = bits.Read(24);
        if (dimensions == 0 || entries == 0)
            throw Invalid(bits.Offset);

        if (bits.Read(1) != 0)
        {
            int length = bits.Read(5) + 1;
            int remaining = entries;
            while (remaining > 0)
            {
                if (length++ > 32)
                    throw Invalid(bits.Offset);
                int run = bits.Read(ILog(remaining));
                if (run > remaining)
                    throw Invalid(bits.Offset);
                remaining -= run;
            }
        }
        else if (bits.Read(1) == 0)
        {
            bits.Skip(entries * 5L);
        }
        else
        {
            for (int i = 0; i < entries; i++)
            {
                if ((i & 4095) == 0)
                    cancellationToken.ThrowIfCancellationRequested();
                if (bits.Read(1) != 0)
                    bits.Skip(5);
            }
        }

        int lookup = bits.Read(4);
        if (lookup > 2)
            throw Invalid(bits.Offset);
        if (lookup == 0)
            return;

        bits.Skip(64);
        int valueBits = bits.Read(4) + 1;
        bits.Skip(1);
        long values = lookup == 1 ? LookupValues(entries, dimensions) : (long)entries * dimensions;
        bits.Skip(values * valueBits);
    }

    private static int LookupValues(int entries, int dimensions)
    {
        int low = 1, high = entries;
        while (low < high)
        {
            int middle = low + (high - low + 1) / 2;
            long power = middle;
            for (int i = 1; i < dimensions && power <= entries; i++)
                power *= middle;
            if (power <= entries)
                low = middle;
            else
                high = middle - 1;
        }
        return low;
    }

    private static void SkipFloor(ref Bits bits)
    {
        int type = bits.Read(16);
        if (type == 0)
        {
            bits.Skip(54);
            bits.Skip((bits.Read(4) + 1) * 8);
            return;
        }
        if (type != 1)
            throw Invalid(bits.Offset);

        Span<int> partitions = stackalloc int[31];
        Span<int> sizes = stackalloc int[16];
        int count = bits.Read(5);
        int highest = -1;
        for (int i = 0; i < count; i++)
        {
            partitions[i] = bits.Read(4);
            highest = Math.Max(highest, partitions[i]);
        }
        for (int i = 0; i <= highest; i++)
        {
            sizes[i] = bits.Read(3) + 1;
            int subclasses = bits.Read(2);
            if (subclasses != 0)
                bits.Skip(8);
            bits.Skip(8 << subclasses);
        }
        bits.Skip(2);
        int rangeBits = bits.Read(4);
        for (int i = 0; i < count; i++)
            bits.Skip(sizes[partitions[i]] * rangeBits);
    }

    private static void SkipResidue(ref Bits bits)
    {
        if (bits.Read(16) > 2)
            throw Invalid(bits.Offset);
        bits.Skip(72);
        int count = bits.Read(6) + 1;
        bits.Skip(8);
        int books = 0;
        for (int i = 0; i < count; i++)
        {
            int mask = bits.Read(3);
            if (bits.Read(1) != 0)
                mask |= bits.Read(5) << 3;
            books += BitOperations.PopCount((uint)mask);
        }
        bits.Skip(books * 8);
    }

    private static void SkipMapping(ref Bits bits, int channels, int floors, int residues)
    {
        bits.Expect(16, 0);
        int submaps = bits.Read(1) != 0 ? bits.Read(4) + 1 : 1;
        if (bits.Read(1) != 0)
        {
            int steps = bits.Read(8) + 1;
            int width = ILog(channels - 1);
            for (int i = 0; i < steps; i++)
            {
                int magnitude = bits.Read(width);
                int angle = bits.Read(width);
                if (magnitude == angle || magnitude >= channels || angle >= channels)
                    throw Invalid(bits.Offset);
            }
        }
        bits.Expect(2, 0);
        if (submaps > 1)
        {
            for (int i = 0; i < channels; i++)
                if (bits.Read(4) >= submaps)
                    throw Invalid(bits.Offset);
        }
        for (int i = 0; i < submaps; i++)
        {
            bits.Skip(8);
            if (bits.Read(8) >= floors || bits.Read(8) >= residues)
                throw Invalid(bits.Offset);
        }
    }

    private static int ILog(int value) => 32 - BitOperations.LeadingZeroCount((uint)value);

    private static MediaException Invalid(long offset) => ContainerStream.Invalid("Invalid Vorbis mode or setup data.", offset);

    private ref struct Bits(ReadOnlySpan<byte> data, long offset)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private long _position;
        public readonly long Offset => offset;

        public int Read(int count)
        {
            long start = _position;
            Skip(count);
            int value = 0;
            for (int bit = 0; bit < count; bit++, start++)
                value |= ((_data[(int)(start / 8)] >> (int)(start % 8)) & 1) << bit;
            return value;
        }

        public void Skip(long count)
        {
            if (count > _data.Length * 8L - _position)
                throw Invalid(offset);
            _position += count;
        }

        public void Expect(int count, int expected)
        {
            if (Read(count) != expected)
                throw Invalid(offset);
        }
    }
}
