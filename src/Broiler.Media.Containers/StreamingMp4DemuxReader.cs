// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           10
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=4F4B55
// Hairs-Human:        PENDING
internal sealed class StreamingMp4DemuxReader : IDemuxReader
{
    private readonly IsoBmffReader _reader;
    private readonly DemuxLimits _limits;
    private readonly Dictionary<uint, Mp4FragmentDefaults> _defaults;
    private readonly Dictionary<uint, long> _shifts = new();
    private readonly Dictionary<uint, long> _nextDecodeTimes = new();
    private Mp4FragmentSample[] _samples = [];
    private int _index;
    private long? _dataEnd;
    private bool _eof;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=DD454A
    // Hairs-Human:        PENDING
    private StreamingMp4DemuxReader(IsoBmffReader reader, DemuxLimits limits, Mp4Initialization initialization)
    {
        _reader = reader;
        _limits = limits;
        _defaults = initialization.FragmentDefaults!;
        var descriptors = new DemuxTrack[initialization.Tracks.Count];
        for (int i = 0; i < descriptors.Length; i++)
        {
            Mp4Track track = initialization.Tracks[i];
            descriptors[i] = track.Descriptor;
            _shifts.Add(track.Descriptor.Id.NativeId, track.TimelineShift);
        }
        Tracks = Array.AsReadOnly(descriptors);
    }

    public IReadOnlyList<DemuxTrack> Tracks { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E69AEF
    // Hairs-Human:        PENDING
    internal static async ValueTask<StreamingMp4DemuxReader> OpenAsync(IsoBmffReader reader, DemuxLimits limits,
        CancellationToken cancellationToken)
    {
        var parser = new Mp4SampleTables(limits, [], cancellationToken);
        while (await reader.ReadBoxAsync(cancellationToken).ConfigureAwait(false) is { } box)
        {
            parser.CountEntries(1);
            if (box.Type == Mp4DemuxReader.Fragment)
                throw ContainerStream.Invalid("MP4 fragment precedes its initialization.", box.HeaderOffset);
            if (box.Type == Mp4DemuxReader.MediaData)
                throw Mp4DemuxReader.Unsupported("Forward-only MP4 requires initialization before media data.");
            if (box.Type != Mp4DemuxReader.Movie)
                continue;

            Mp4Box movie = await Mp4DemuxReader.ReadMetadataAsync(reader, box, limits, cancellationToken).ConfigureAwait(false);
            Mp4Initialization initialization = parser.Parse(movie);
            if (initialization.FragmentDefaults is null)
                throw Mp4DemuxReader.Unsupported("Ordinary MP4 demuxing requires seekable input.");
            return new StreamingMp4DemuxReader(reader, limits, initialization);
        }
        throw Mp4DemuxReader.Unsupported("An MP4 initialization movie box is required.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=C164A8
    // Hairs-Falsified-If: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        while (!_eof)
        {
            if (_index < _samples.Length && _dataEnd is long end && _samples[_index].Sample.Offset < end)
            {
                Mp4FragmentSample entry = _samples[_index];
                Mp4Sample sample = entry.Sample;
                if (sample.Offset < _reader.Offset || sample.Size > end - sample.Offset)
                    throw ContainerStream.Invalid("MP4 fragment sample crosses its mdat payload boundary.", sample.Offset);

                await _reader.SkipPayloadAsync(sample.Offset - _reader.Offset, cancellationToken).ConfigureAwait(false);
                var bytes = new byte[sample.Size];
                await _reader.ReadPayloadAsync(bytes, cancellationToken).ConfigureAwait(false);
                _index++;
                return new DemuxPacket(new DemuxTrackId(entry.TrackId), sample.Dts, sample.Pts, sample.Duration,
                    sample.IsSync, bytes);
            }

            _dataEnd = null;
            IsoBmffBox? next = await _reader.ReadBoxAsync(cancellationToken).ConfigureAwait(false);
            if (next is not { } box)
            {
                RequireCompleteFragment(_reader.Offset);
                _eof = true;
            }
            else if (box.Type == Mp4DemuxReader.Fragment)
            {
                RequireCompleteFragment(box.HeaderOffset);
                _samples = [];
                _index = 0;
                await BeginFragmentAsync(box, cancellationToken).ConfigureAwait(false);
            }
            else if (box.Type == Mp4DemuxReader.MediaData && _index < _samples.Length)
            {
                if (box.PayloadLength is not long length)
                    throw Mp4DemuxReader.Unsupported("Forward-only fragmented MP4 requires finite media-data boxes.");
                if (_samples[_index].Sample.Offset < box.PayloadOffset)
                    throw ContainerStream.Invalid("MP4 fragment sample points before its mdat payload.", _samples[_index].Sample.Offset);
                _dataEnd = box.PayloadOffset + length;
            }
            else if (box.Type == Mp4DemuxReader.Movie)
            {
                throw ContainerStream.Invalid("Multiple MP4 initialization boxes.", box.HeaderOffset);
            }
        }
        return null;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=433D85
    // Hairs-Human:        PENDING
    private async ValueTask BeginFragmentAsync(IsoBmffBox box, CancellationToken cancellationToken)
    {
        Mp4Box fragment = await Mp4DemuxReader.ReadMetadataAsync(_reader, box, _limits, cancellationToken).ConfigureAwait(false);
        var parser = new Mp4SampleTables(_limits, [], cancellationToken);
        List<Mp4FragmentSample> samples = parser.ReadFragment(fragment, box.HeaderOffset, _defaults, _shifts, _nextDecodeTimes);
        var trackEnds = new Dictionary<uint, long>();
        foreach (Mp4FragmentSample entry in samples)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Sample.Offset < _reader.Offset)
                throw ContainerStream.Invalid("MP4 fragment sample points before its media data.", entry.Sample.Offset);
            if (entry.Sample.Offset < trackEnds.GetValueOrDefault(entry.TrackId))
                throw Mp4DemuxReader.Unsupported("Forward-only MP4 requires samples in decode order within each track.");
            trackEnds[entry.TrackId] = entry.Sample.Offset + entry.Sample.Size;
        }
        _samples = samples.OrderBy(entry => entry.Sample.Offset).ToArray();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=6CA691
    // Hairs-Human:        PENDING
    private void RequireCompleteFragment(long offset)
    {
        if (_index != _samples.Length)
            throw ContainerStream.Invalid("MP4 fragment ended before all samples were available.", offset);
    }
}
