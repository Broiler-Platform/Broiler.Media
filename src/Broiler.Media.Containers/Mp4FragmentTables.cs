// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           0
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Collections.Generic;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=CF0BBA
// Hairs-Human:        PENDING
internal sealed record Mp4Initialization(List<Mp4Track> Tracks, Dictionary<uint, Mp4FragmentDefaults>? FragmentDefaults);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3833A0
// Hairs-Human:        PENDING
internal readonly record struct Mp4FragmentDefaults(uint Description, uint Duration, uint Size, uint Flags);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=4A513D
// Hairs-Human:        PENDING
internal readonly record struct Mp4FragmentSample(uint TrackId, Mp4Sample Sample);

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=20883C
// Hairs-Human:        PENDING
internal sealed partial class Mp4SampleTables
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=30D8AA
    // Hairs-Human:        PENDING
    private Dictionary<uint, Mp4FragmentDefaults> ReadFragmentDefaults(Mp4Box extends, HashSet<uint> tracks)
    {
        var defaults = new Dictionary<uint, Mp4FragmentDefaults>();
        foreach (Mp4Box box in Children(extends))
        {
            if (box.Type != FourCc.FromBytes("trex"u8))
                continue;

            Version(box, 0);
            uint id = U32(box, 4);
            if (!tracks.Contains(id) || !defaults.TryAdd(id,
                new Mp4FragmentDefaults(U32(box, 8), U32(box, 12), U32(box, 16), U32(box, 20))))
                throw Invalid(box, "Unknown or duplicate MP4 track defaults.");
        }

        if (defaults.Count != tracks.Count)
            throw Invalid(extends, "Missing MP4 fragment track defaults.");
        return defaults;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=EAF16C
    // Hairs-Human:        PENDING
    public List<Mp4FragmentSample> ReadFragment(Mp4Box fragment, long headerOffset,
        Dictionary<uint, Mp4FragmentDefaults> defaults, Dictionary<uint, long> shifts, Dictionary<uint, long> nextDecodeTimes)
    {
        List<Mp4Box> children = Children(fragment);
        Mp4Box header = Require(children, "mfhd"u8, fragment);
        Version(header, 0);
        U32(header, 4); // Sequence number. Decode times, rather than sequence numbers, define continuity.

        var output = new List<Mp4FragmentSample>();
        var trackIds = new HashSet<uint>();
        long implicitBase = headerOffset;
        foreach (Mp4Box child in children)
        {
            if (child.Type != FourCc.FromBytes("traf"u8))
                continue;

            List<Mp4Box> boxes = Children(child);
            Mp4Box tfhd = Require(boxes, "tfhd"u8, child);
            Version(tfhd, 0);
            uint trackId = U32(tfhd, 4);
            if (!defaults.TryGetValue(trackId, out Mp4FragmentDefaults values))
                throw Invalid(tfhd, "MP4 fragment refers to an unknown track.");
            if (!trackIds.Add(trackId))
                throw Mp4DemuxReader.Unsupported("Multiple track fragments for one track in a moof are unsupported.");

            int tfhdFlags = Flags(tfhd, 0x03003b);
            int field = 8;
            long dataBase = (tfhdFlags & 0x020000) != 0 ? headerOffset : implicitBase;
            if ((tfhdFlags & 1) != 0)
            {
                if ((tfhdFlags & 0x020000) != 0)
                    throw Invalid(tfhd, "Conflicting MP4 fragment base flags.");
                dataBase = ReadUnsignedOffset(tfhd, field);
                field += 8;
            }
            if ((tfhdFlags & 2) != 0)
                values = values with { Description = ReadField(tfhd, ref field) };
            if ((tfhdFlags & 8) != 0)
                values = values with { Duration = ReadField(tfhd, ref field) };
            if ((tfhdFlags & 16) != 0)
                values = values with { Size = ReadField(tfhd, ref field) };
            if ((tfhdFlags & 32) != 0)
                values = values with { Flags = ReadField(tfhd, ref field) };
            if (field != tfhd.Data.Length)
                throw Invalid(tfhd, "Invalid MP4 track fragment header length.");
            if (values.Description != 1)
                throw Mp4DemuxReader.Unsupported("MP4 fragment sample description changes are unsupported.");
            if (Find(boxes, "senc"u8) is not null)
                throw Mp4DemuxReader.Unsupported("Encrypted MP4 fragments are unsupported.");

            long dts = nextDecodeTimes.GetValueOrDefault(trackId);
            if (Find(boxes, "tfdt"u8) is { } time)
                dts = Version(time, 1) == 0 ? U32(time, 4) : ReadUnsignedOffset(time, 4);

            long position = dataBase;
            long? lastDataEnd = null;
            int first = output.Count;
            int runCount = 0;
            foreach (Mp4Box run in boxes)
            {
                if (run.Type != FourCc.FromBytes("trun"u8))
                    continue;
                runCount++;
                int samplesBeforeRun = output.Count;
                ReadFragmentRun(run, trackId, values, shifts[trackId], dataBase, ref position, ref dts, output);
                if (output.Count != samplesBeforeRun)
                    lastDataEnd = lastDataEnd.HasValue ? System.Math.Max(lastDataEnd.Value, position) : position;
            }

            if ((tfhdFlags & 0x010000) != 0 && output.Count != first)
                throw Invalid(tfhd, "An empty MP4 track fragment contains samples.");
            if (runCount == 0 && (tfhdFlags & 0x010000) == 0)
                throw Invalid(child, "Missing MP4 fragment sample run.");

            implicitBase = lastDataEnd ?? dataBase;
            nextDecodeTimes[trackId] = dts;
        }

        if (trackIds.Count == 0)
            throw Invalid(fragment, "Missing MP4 track fragment.");
        return output;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=1E1EB4
    // Hairs-Human:        PENDING
    private void ReadFragmentRun(Mp4Box run, uint trackId, Mp4FragmentDefaults defaults, long shift, long dataBase,
        ref long position, ref long dts, List<Mp4FragmentSample> output)
    {
        bool signed = Version(run, 1) == 1;
        int flags = Flags(run, 0x000f05);
        uint count = U32(run, 4);
        int offset = 8;
        if ((flags & 1) != 0)
            position = Add(dataBase, (int)ReadField(run, ref offset), run);
        if (position < 0)
            throw Invalid(run, "Negative MP4 fragment sample offset.");

        uint firstFlags = defaults.Flags;
        if ((flags & 4) != 0)
        {
            if ((flags & 0x400) != 0)
                throw Invalid(run, "Conflicting MP4 fragment sample flags.");
            firstFlags = ReadField(run, ref offset);
        }

        int width = System.Numerics.BitOperations.PopCount((uint)(flags & 0xf00)) * 4;
        if ((long)count * width != run.Data.Length - offset)
            throw Invalid(run, "Invalid MP4 fragment sample table length.");
        CountEntries(count);
        for (uint i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            uint duration = (flags & 0x100) != 0 ? ReadField(run, ref offset) : defaults.Duration;
            uint size = (flags & 0x200) != 0 ? ReadField(run, ref offset) : defaults.Size;
            uint sampleFlags = (flags & 0x400) != 0 ? ReadField(run, ref offset) : i == 0 ? firstFlags : defaults.Flags;
            uint raw = (flags & 0x800) != 0 ? ReadField(run, ref offset) : 0;
            if (size > limits.MaxPendingPacketBytes)
                throw Limit("MP4 fragment sample exceeds the configured packet-byte limit.");
            long shiftedDts = Add(dts, shift, run);
            long pts = Add(shiftedDts, signed ? (int)raw : raw, run);
            bool sync = (sampleFlags & 0x10000) == 0 && ((sampleFlags >> 24) & 3) != 1;
            output.Add(new Mp4FragmentSample(trackId, new Mp4Sample(position, (int)size, shiftedDts, pts, duration, sync)));
            position = Add(position, size, run);
            dts = Add(dts, duration, run);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=0FAAD0
    // Hairs-Human:        PENDING
    private static uint ReadField(Mp4Box box, ref int offset)
    {
        uint value = U32(box, offset);
        offset += 4;
        return value;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=C5520F
    // Hairs-Human:        PENDING
    private static int Flags(Mp4Box box, int allowed)
    {
        int flags = (int)(U32(box, 0) & 0xffffff);
        if ((flags & ~allowed) != 0)
            throw Mp4DemuxReader.Unsupported($"Unsupported {box.Type} flags.");
        return flags;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=A219BA
    // Hairs-Human:        PENDING
    private static long ReadUnsignedOffset(Mp4Box box, int offset)
    {
        ulong value = U64(box, offset);
        return value <= long.MaxValue ? (long)value : throw Invalid(box, "MP4 fragment offset or time exceeds Int64.");
    }
}
