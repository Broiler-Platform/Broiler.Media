using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class DemuxReleaseChecks
{
    // Regression gates for M6.2 streaming resource bounds.
    private const long MaxStreamingLiveHeapDeltaBytes = 4L * 1024 * 1024;
    private const long MaxPostGcHeapRetentionBytes = 512L * 1024;

    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("Demux streaming keeps heap bounded and meets throughput gates", StreamingResourceGate));
    }

    public static async Task<int> RunAsync(string[] args)
    {
        if (args is not ["--demux-benchmark"])
        {
            Console.Error.WriteLine("Use --demux-benchmark.");
            return 1;
        }

        Console.WriteLine("Running M6.2 demuxer and muxer performance measurements...\n");
        await MeasureFixtureAsync("MP4 (reordered-av)", "reordered-av.mp4", seekable: true, scaleMb: 1).ConfigureAwait(false);
        await MeasureFixtureAsync("fMP4 (seekable)", "fragmented-av.mp4", seekable: true, scaleMb: 2).ConfigureAwait(false);
        await MeasureFixtureAsync("fMP4 (forward-only)", "fragmented-av.mp4", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureFixtureAsync("Ogg Opus (forward-only)", "continued-opus.ogg", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureFixtureAsync("Ogg Vorbis (forward-only)", "timed-vorbis.ogg", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureFixtureAsync("WebM (seekable)", "interleaved.webm", seekable: true, scaleMb: 1).ConfigureAwait(false);
        await MeasureFixtureAsync("WebM (forward-only)", "interleaved.webm", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureFixtureAsync("Matroska (forward-only)", "laced-opus.mkv", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureFixtureAsync("Native FLAC (forward-only)", "stereo.flac", seekable: false, scaleMb: 4).ConfigureAwait(false);
        await MeasureMuxerAsync().ConfigureAwait(false);
        return 0;
    }

    private static async ValueTask StreamingResourceGate()
    {
        // Warm up JIT before sampling memory and timing.
        foreach (string fixture in new[] { "fragmented-av.mp4", "continued-opus.ogg", "interleaved.webm", "stereo.flac" })
        {
            (byte[] sample, _) = DemuxFixtureReference.Load(fixture);
            await DrainOnceAsync(new MemoryStream(sample)).ConfigureAwait(false);
        }

        // Verify streaming Ogg chaining (multi-MB forward-only input) stays within live-heap budget.
        (byte[] oggBytes, _) = DemuxFixtureReference.Load("continued-opus.ogg");
        int repeats = Math.Max(100, (2 * 1024 * 1024) / oggBytes.Length);
        var limitSettings = new MediaLimits(maxEncodedBytes: (long)oggBytes.Length * repeats + 1024);
        var demuxLimits = new DemuxLimits(maxLogicalStreams: repeats * 2 + 16);

        long baseline = GC.GetTotalMemory(forceFullCollection: true);
        var sw = Stopwatch.StartNew();
        long packets = 0;
        long peakLive = baseline;
        using (var stream = new ChainedOggStream(oggBytes, repeats))
        using (var input = new MediaInput(stream, leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input, limitSettings, demuxLimits).ConfigureAwait(false);
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null)
            {
                packets++;
                if ((packets & 255) == 0)
                    peakLive = Math.Max(peakLive, GC.GetTotalMemory(forceFullCollection: true));
            }
        }
        sw.Stop();
        long afterGc = GC.GetTotalMemory(forceFullCollection: true);

        Assert.True(packets == repeats * 8L);
        Assert.True(peakLive - baseline <= MaxStreamingLiveHeapDeltaBytes,
            $"Peak live heap delta {peakLive - baseline} exceeded {MaxStreamingLiveHeapDeltaBytes}.");
        Assert.True(afterGc - baseline <= MaxPostGcHeapRetentionBytes,
            $"Post-GC retained heap delta {afterGc - baseline} exceeded {MaxPostGcHeapRetentionBytes}.");
        double mbPerSecond = (oggBytes.Length * (double)repeats / (1024 * 1024)) / Math.Max(0.0001, sw.Elapsed.TotalSeconds);
        Assert.True(mbPerSecond >= 5.0, $"Streaming Ogg throughput {mbPerSecond:F2} MB/s fell below 5 MB/s gate.");
    }

    private static async Task MeasureFixtureAsync(string label, string fixtureName, bool seekable, int scaleMb)
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load(fixtureName);
        await DrainOnceAsync(new MemoryStream(bytes)).ConfigureAwait(false);

        int iterations = Math.Max(1, (scaleMb * 1024 * 1024) / bytes.Length);
        if (seekable)
            iterations = Math.Max(20, iterations);

        long totalBytes = (long)bytes.Length * iterations;
        long packets = 0;
        double totalTtfpMs = 0;

        long baseline = GC.GetTotalMemory(forceFullCollection: true);
        long allocBefore = GC.GetTotalAllocatedBytes(precise: true);
        var totalWatch = Stopwatch.StartNew();

        if (!seekable && fixtureName == "continued-opus.ogg")
        {
            var ttfpWatch = Stopwatch.StartNew();
            using var stream = new ChainedOggStream(bytes, iterations);
            using var input = new MediaInput(stream, leaveOpen: false);
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input,
                new MediaLimits(maxEncodedBytes: totalBytes + 1024),
                new DemuxLimits(maxLogicalStreams: iterations * 2 + 16)).ConfigureAwait(false);
            DemuxPacket? first = await reader.ReadPacketAsync().ConfigureAwait(false);
            ttfpWatch.Stop();
            totalTtfpMs = ttfpWatch.Elapsed.TotalMilliseconds;
            if (first is not null)
                packets++;
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null)
                packets++;
        }
        else
        {
            for (int i = 0; i < iterations; i++)
            {
                using Stream stream = seekable ? new MemoryStream(bytes) : new ForwardStream(bytes);
                using var input = new MediaInput(stream, leaveOpen: false);
                var ttfpWatch = Stopwatch.StartNew();
                IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
                DemuxPacket? first = await reader.ReadPacketAsync().ConfigureAwait(false);
                ttfpWatch.Stop();
                if (i == 0)
                    totalTtfpMs = ttfpWatch.Elapsed.TotalMilliseconds;
                if (first is not null)
                    packets++;
                while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null)
                    packets++;
            }
        }

        totalWatch.Stop();
        long allocated = GC.GetTotalAllocatedBytes(precise: true) - allocBefore;
        long afterGc = GC.GetTotalMemory(forceFullCollection: true);
        double mb = totalBytes / (1024.0 * 1024.0);
        double seconds = Math.Max(0.0001, totalWatch.Elapsed.TotalSeconds);
        Console.WriteLine(FormattableString.Invariant(
            $"{label,-28} TTFP {totalTtfpMs,6:F3} ms | {mb / seconds,7:F1} MB/s | {packets / seconds,9:F0} pkt/s | alloc {allocated / mb,9:N0} B/MB | post-GC delta {Math.Max(0, afterGc - baseline),6:N0} B"));
    }

    private static async Task MeasureMuxerAsync()
    {
        (byte[] webm, _) = DemuxFixtureReference.Load("interleaved.webm");
        var packets = new List<DemuxPacket>();
        IReadOnlyList<DemuxTrack> tracks;
        using (var input = new MediaInput(new MemoryStream(webm), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
            tracks = reader.Tracks;
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } p)
                packets.Add(p);
        }

        var muxTracks = new MuxTrackDefinition[tracks.Count];
        for (int i = 0; i < tracks.Count; i++)
            muxTracks[i] = MuxTrackDefinition.FromDemuxTrack(tracks[i]);

        const int repeats = 200;
        long totalPayloadBytes = 0;
        foreach (DemuxPacket p in packets)
            totalPayloadBytes += p.Payload.Length;
        totalPayloadBytes *= repeats;

        long baseline = GC.GetTotalMemory(forceFullCollection: true);
        long allocBefore = GC.GetTotalAllocatedBytes(precise: true);
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < repeats; i++)
        {
            using var output = new MemoryStream(webm.Length);
            await using MatroskaMuxWriter writer = await MatroskaMuxWriter
                .CreateAsync(output, muxTracks, new MuxOptions(MediaContainerFormat.WebM)).ConfigureAwait(false);
            foreach (DemuxPacket packet in packets)
                await writer.WritePacketAsync(packet).ConfigureAwait(false);
            await writer.CompleteAsync().ConfigureAwait(false);
        }
        sw.Stop();
        long allocated = GC.GetTotalAllocatedBytes(precise: true) - allocBefore;
        long afterGc = GC.GetTotalMemory(forceFullCollection: true);
        double mb = totalPayloadBytes / (1024.0 * 1024.0);
        double seconds = Math.Max(0.0001, sw.Elapsed.TotalSeconds);
        Console.WriteLine(FormattableString.Invariant(
            $"{"WebM Muxer (seekable)",-28} {"n/a",11} | {mb / seconds,7:F1} MB/s | {(long)packets.Count * repeats / seconds,9:F0} pkt/s | alloc {allocated / mb,9:N0} B/MB | post-GC delta {Math.Max(0, afterGc - baseline),6:N0} B"));
    }

    private static async ValueTask DrainOnceAsync(Stream stream)
    {
        using var input = new MediaInput(stream, leaveOpen: false);
        IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
        while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null) { }
    }

    private sealed class ForwardStream(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    }

    private sealed class ChainedOggStream(byte[] unit, int repeats) : Stream
    {
        private int _iteration;
        private int _offset;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(Span<byte> buffer)
        {
            if (_iteration >= repeats)
                return 0;

            int count = Math.Min(buffer.Length, unit.Length - _offset);
            unit.AsSpan(_offset, count).CopyTo(buffer);
            _offset += count;
            if (_offset == unit.Length)
            {
                _offset = 0;
                _iteration++;
            }
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
