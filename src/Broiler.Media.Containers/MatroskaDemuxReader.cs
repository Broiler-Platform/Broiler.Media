// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        12/12
// Exempt:           15
// Human-reviewed:   0/12
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Broiler.Media.Containers.MatroskaMetadata;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=303C57
// Hairs-Human:        PENDING
internal sealed class MatroskaDemuxReader(MatroskaEbmlReader input, DemuxLimits limits, bool webm, MatroskaElement segment,
    bool collectCues, int initialMetadataBytes) : IDemuxReader
{
    private Dictionary<uint, MatroskaTrack>? _tracks;
    private long _scale = DefaultTimestampScale;
    private bool _hasInfo;
    private int _metadataBytes = initialMetadataBytes;
    private MatroskaElement? _cluster;
    private MatroskaElement? _pendingElement;
    private long? _clusterTime;
    private ulong _blockNumber;
    private bool _ended;
    private byte[] _block = [];
    private long _blockPayload;
    private MatroskaPacket[] _packets = [];
    private int _packetIndex;

    public IReadOnlyList<DemuxTrack> Tracks { get; private set; } = [];
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B5B5F4
    // Hairs-Human:        PENDING
    internal Dictionary<uint, MatroskaTrack> TrackMap => _tracks!;
    internal List<MatroskaCue> CueEntries { get; } = [];
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DD3D34
    // Hairs-Human:        PENDING
    internal long TimestampScale => _scale;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=6C7457
    // Hairs-Human:        PENDING
    public static async ValueTask<IDemuxReader> OpenAsync(Stream stream, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        DemuxLimits limits = demuxLimits ?? DemuxLimits.Default;
        bool indexed = stream.CanSeek;
        long origin = indexed ? stream.Position : 0;
        var input = new MatroskaEbmlReader(stream, mediaLimits);
        if (await input.ReadElementAsync(null, cancellationToken).ConfigureAwait(false) is not { Id: Header } header)
            throw Unsupported("Matroska requires an EBML header.", 0);
        byte[] headerBytes = await input.ReadPayloadAsync(header, limits.MaxMetadataBytes, cancellationToken).ConfigureAwait(false);
        bool webm = ParseHeader(headerBytes, header, limits, cancellationToken);
        MatroskaElement? element;
        do
        {
            element = await input.ReadElementAsync(null, cancellationToken).ConfigureAwait(false);
            if (element is { Id: 0xec } padding)
                await input.SkipAsync(padding, cancellationToken).ConfigureAwait(false);
        } while (element is { Id: 0xec });

        if (element is not { Id: Segment } media)
            throw Invalid("Missing Matroska Segment.", input.Offset);
        var reader = new MatroskaDemuxReader(input, limits, webm, media, indexed, headerBytes.Length);
        while (reader._tracks is null && !reader._ended)
            await reader.AdvanceAsync(cancellationToken).ConfigureAwait(false);
        if (reader._tracks is null)
            throw Unsupported("Matroska contains no tracks.", media.Offset);
        if (!indexed)
            return reader;
        return await IndexedMatroskaReader.OpenAsync(stream, origin, reader, limits, cancellationToken).ConfigureAwait(false);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3F8D52
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        if (await ReadPacketIndexAsync(cancellationToken).ConfigureAwait(false) is not { } packet)
            return null;

        return packet.ToPacket(TrackMap[packet.Track], _block.AsMemory((int)(packet.Offset - _blockPayload), packet.Size));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=29D61A
    // Hairs-Human:        PENDING
    internal async ValueTask<MatroskaPacket?> ReadPacketIndexAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        while (_packetIndex == _packets.Length && !_ended)
        {
            _block = [];
            _packets = [];
            _packetIndex = 0;
            await AdvanceAsync(cancellationToken).ConfigureAwait(false);
        }
        return _packetIndex != _packets.Length ? _packets[_packetIndex++] : null;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=425507
    // Hairs-Human:        PENDING
    private async ValueTask AdvanceAsync(CancellationToken ct)
    {
        MatroskaElement? next = _pendingElement ??
            await input.ReadElementAsync(_cluster?.End ?? segment.End, ct).ConfigureAwait(false);
        _pendingElement = null;
        if (_cluster is { } cluster)
        {
            bool sibling = next is { } child && IsSegmentChild(child.Id);
            if (sibling && cluster.End is not null)
                throw Invalid("Segment-level element inside a finite Matroska Cluster.", next!.Value.Offset);
            if (next is null || sibling)
            {
                if (_clusterTime is null)
                    throw Invalid("Matroska Cluster has no timestamp.", cluster.Offset);
                _cluster = null;
                _pendingElement = next;
                return;
            }

            await ReadClusterChildAsync(next.Value, cluster, ct).ConfigureAwait(false);
            return;
        }

        if (next is not { } element)
        {
            _ended = true;
            return;
        }
        switch (element.Id)
        {
            case Info:
                if (_hasInfo)
                    throw Invalid("Duplicate Matroska Info element.", element.Offset);
                _scale = ParseScale(await ReadMetadataAsync(element, ct).ConfigureAwait(false), element, limits, ct);
                _hasInfo = true;
                break;
            case MatroskaMetadata.Tracks:
                if (_tracks is not null)
                    throw Invalid("Duplicate Matroska Tracks element.", element.Offset);
                _tracks = ParseTracks(await ReadMetadataAsync(element, ct).ConfigureAwait(false), element, webm, limits, ct);
                Tracks = Array.AsReadOnly(_tracks.Values.Select(track => track.Descriptor).ToArray());
                break;
            case Cues when collectCues:
                ParseCues(await ReadMetadataAsync(element, ct).ConfigureAwait(false), element, segment.Payload, CueEntries, limits, ct);
                break;
            case Cluster:
                if (_tracks is null || !_hasInfo)
                    throw Unsupported("Matroska streaming requires Info and Tracks before Clusters.", element.Offset);
                RequireDepth(2, element.Offset);
                _cluster = element;
                _clusterTime = null;
                _blockNumber = 0;
                break;
            case Header or Segment:
                throw Unsupported("Multiple Matroska segments are unsupported.", element.Offset);
            default:
                await input.SkipAsync(element, ct).ConfigureAwait(false);
                break;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4EB0AE
    // Hairs-Human:        PENDING
    private async ValueTask ReadClusterChildAsync(MatroskaElement element, MatroskaElement cluster, CancellationToken ct)
    {
        RequireDepth(3, element.Offset);
        if (element.Id == Timestamp)
        {
            if (_clusterTime is not null)
                throw Invalid("Duplicate Matroska Cluster timestamp.", element.Offset);
            _clusterTime = ToLong(await input.ReadUnsignedAsync(element, ct).ConfigureAwait(false), element.Offset);
        }
        else if (element.Id is SimpleBlock or BlockGroup)
        {
            if (_clusterTime is null)
                throw Unsupported("A Matroska Cluster timestamp must precede its blocks.", element.Offset);
            _blockNumber++;
            if (element.Id == SimpleBlock)
            {
                byte[] bytes = await input.ReadPayloadAsync(element, limits.MaxPendingPacketBytes, ct).ConfigureAwait(false);
                LoadBlock(bytes, element, cluster, element.Offset, null, null, 0);
            }
            else
            {
                await ReadBlockGroupAsync(element, cluster, ct).ConfigureAwait(false);
            }
        }
        else if (element.Id == 0xaf)
        {
            throw Unsupported("Encrypted Matroska blocks are unsupported.", element.Offset);
        }
        else
        {
            await input.SkipAsync(element, ct).ConfigureAwait(false);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=BFF1D5
    // Hairs-Human:        PENDING
    private async ValueTask ReadBlockGroupAsync(MatroskaElement group, MatroskaElement cluster, CancellationToken ct)
    {
        long end = group.End ?? throw Invalid("Matroska BlockGroup requires a finite size.", group.Offset);
        MatroskaElement block = default;
        byte[]? bytes = null;
        bool sync = true;
        long? duration = null;
        long? padding = null;
        while (await input.ReadElementAsync(end, ct).ConfigureAwait(false) is { } element)
        {
            RequireDepth(4, element.Offset);
            switch (element.Id)
            {
                case 0xa1 when bytes is null:
                    block = element;
                    bytes = await input.ReadPayloadAsync(element, limits.MaxPendingPacketBytes, ct).ConfigureAwait(false);
                    break;
                case 0x9b when duration is null:
                    duration = ToLong(await input.ReadUnsignedAsync(element, ct).ConfigureAwait(false), element.Offset);
                    break;
                case 0x75a2 when padding is null:
                    padding = await input.ReadSignedAsync(element, ct).ConfigureAwait(false);
                    break;
                case 0xfb:
                    await input.ReadSignedAsync(element, ct).ConfigureAwait(false);
                    sync = false;
                    break;
                case 0xa1 or 0x9b or 0x75a2:
                    throw Invalid("Duplicate Matroska BlockGroup field.", element.Offset);
                case 0xa4 or 0x75a1:
                    throw Unsupported("Matroska in-band codec state and supplemental block payloads are unsupported.",
                        element.Offset);
                default:
                    await input.SkipAsync(element, ct).ConfigureAwait(false);
                    break;
            }
        }
        if (bytes is null)
            throw Invalid("Matroska BlockGroup contains no block.", group.Offset);
        LoadBlock(bytes, block, cluster, group.Offset, sync, duration, padding ?? 0);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=ED9F8F
    // Hairs-Human:        PENDING
    private void LoadBlock(byte[] bytes, MatroskaElement element, MatroskaElement cluster, long blockOffset,
        bool? sync, long? duration, long padding)
    {
        _block = bytes;
        _blockPayload = element.Payload;
        _packets = MatroskaBlock.Parse(bytes, element, cluster, blockOffset, _blockNumber,
            _clusterTime!.Value, _scale, TrackMap, sync, duration, padding);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2EA3D2
    // Hairs-Human:        PENDING
    private async ValueTask<byte[]> ReadMetadataAsync(MatroskaElement element, CancellationToken ct)
    {
        byte[] bytes = await input.ReadPayloadAsync(element, limits.MaxMetadataBytes - _metadataBytes, ct).ConfigureAwait(false);
        _metadataBytes += bytes.Length;
        return bytes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=770092
    // Hairs-Human:        PENDING
    private void RequireDepth(int depth, long offset)
    {
        if (depth > limits.MaxNestingDepth)
            throw Limit("Matroska nesting limit exceeded.", offset);
    }
}
