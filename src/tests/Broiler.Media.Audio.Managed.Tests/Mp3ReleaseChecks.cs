using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3ReleaseChecks
{
    private const double Pcm16PeakLimit = 1.0 / 32768;
    private static readonly double SweepRmsLimit = Math.ScaleB(1, -15) / Math.Sqrt(12);
    private static readonly AudioDecodeOptions FloatOutput = new(AudioSampleFormat.Float32Interleaved);

    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args is ["--mp3-conformance", string directory])
                await CompareVectorsAsync(directory).ConfigureAwait(false);
            else if (args is ["--mp3-benchmark"])
                await MeasureStreamingAsync().ConfigureAwait(false);
            else
                throw new ArgumentException("Use --mp3-conformance VECTOR_DIRECTORY or --mp3-benchmark.");

            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static async Task CompareVectorsAsync(string directory)
    {
        // Each suffix is the complete PCM after the end of the reference.
        // An expected failure retains output from the valid frames before it.
        (string Name, int Channels, int SuffixFrames, long? ErrorOffset, MediaErrorCode Error)[] vectors =
        [
            ("compl", 1, 0, 41_472, MediaErrorCode.InvalidData),
            ("he_32khz", 1, 1152, null, default),
            ("he_44khz", 1, 1152, null, default),
            ("he_48khz", 1, 1152, null, default),
            ("he_free", 2, 1152, null, default),
            ("he_mode", 1, 0, 4_179, MediaErrorCode.UnsupportedFormat),
            ("hecommon", 2, 0, 4_179, MediaErrorCode.InvalidData),
            ("si", 1, 1152, null, default),
            ("si_block", 1, 1152, null, default),
            ("si_huff", 1, 1152, null, default),
            ("sin1k0db", 2, 0, 132_708, MediaErrorCode.InvalidData),
        ];

        var codec = new Mp3AudioCodec();
        foreach (var (name, channels, suffixFrames, errorOffset, errorCode) in vectors)
        {
            using var source = new MediaInput(File.OpenRead(Path.Combine(directory, name + ".bit")), leaveOpen: false);
            var output = new PcmCollector(channels);
            if (errorOffset is long expectedOffset)
            {
                MediaException failure = await Assert.ThrowsAsync<MediaException>(() =>
                    codec.DecodeAsync(source, output, FloatOutput).AsTask()).ConfigureAwait(false);
                Assert.Equal(errorCode, failure.Error.Code, name);
                Assert.Equal<long?>(expectedOffset, failure.Error.ByteOffset, name);
                Assert.Equal(errorCode, output.Failure?.Code, name);
                Assert.False(output.Completed, name);
            }
            else
            {
                await codec.DecodeAsync(source, output, FloatOutput).ConfigureAwait(false);
                Assert.True(output.Completed, name);
            }

            float[] reference = ReadSamples(Path.Combine(directory, name + ".pcm"), sizeof(short));
            float[] decoded = output.Samples.ToArray();
            bool prefixOnly = name is "he_mode" or "hecommon";
            int count = prefixOnly ? 10 * 1152 * channels : reference.Length;
            Assert.Equal(count + suffixFrames * channels, decoded.Length, name);
            float[] clipped = Array.ConvertAll(decoded[..count],
                sample => Math.Clamp(MathF.Round(sample * 32768), -32768, 32767) / 32768);
            PcmComparisonResult pcm = Compare(name, reference.AsSpan(0, count), clipped, channels,
                Pcm16PeakLimit, SweepRmsLimit);

            Console.Write(FormattableString.Invariant(
                $"{name,-12} {count / channels,7} frames, offset 0, S16 peak {pcm.PeakError:G7}, RMS {pcm.WorstChannelRmsError:G7}"));
            if (errorOffset.HasValue)
                Console.Write($", {errorCode} at byte {errorOffset}");

            string floatPath = Path.Combine(directory, name + ".f32");
            if (File.Exists(floatPath))
            {
                float[] floatReference = ReadSamples(floatPath, sizeof(float));
                Assert.Equal(count, Math.Min(count, floatReference.Length), name);
                PcmComparisonResult differential = Compare(name, floatReference.AsSpan(0, count),
                    decoded.AsSpan(0, count), channels, Mp3ReferenceTests.MaxPeakError, Mp3ReferenceTests.MaxChannelRmsError);
                Console.Write(FormattableString.Invariant(
                    $", float peak {differential.PeakError:G7}, RMS {differential.WorstChannelRmsError:G7}"));
            }

            Console.WriteLine();
        }
    }

    private static PcmComparisonResult Compare(string name, ReadOnlySpan<float> reference, ReadOnlySpan<float> decoded,
        int channels, double peakLimit, double rmsLimit)
    {
        Assert.Equal(0, PcmComparison.FindBestFrameOffset(reference, decoded, channels, 4), name);
        PcmComparisonResult result = PcmComparison.Compare(reference, decoded, channels);
        Assert.True(result.PeakError <= peakLimit && result.WorstChannelRmsError < rmsLimit, $"{name}: {result}");
        return result;
    }

    private static float[] ReadSamples(string path, int sampleBytes)
    {
        byte[] data = File.ReadAllBytes(path);
        Assert.Equal(0, data.Length % sampleBytes, path);
        var samples = new float[data.Length / sampleBytes];
        for (int index = 0; index < samples.Length; index++)
        {
            ReadOnlySpan<byte> source = data.AsSpan(index * sampleBytes);
            samples[index] = sampleBytes == sizeof(short)
                ? BinaryPrimitives.ReadInt16LittleEndian(source) / 32768f
                : BinaryPrimitives.ReadSingleLittleEndian(source);
        }

        return samples;
    }

    private static async Task MeasureStreamingAsync()
    {
        using var archive = ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "m4-vectors.zip"));
        ZipArchiveEntry entry = archive.GetEntry("48000-joint.mp3") ?? throw new AssertException("Missing benchmark vector.");
        var bytes = new byte[checked((int)entry.Length)];
        using (Stream input = entry.Open())
            await input.ReadExactlyAsync(bytes).ConfigureAwait(false);

        var codec = new Mp3AudioCodec();
        await DecodeRepeatedAsync(codec, bytes, 40).ConfigureAwait(false);
        foreach (int repetitions in new[] { 200, 1800 })
        {
            long liveBefore = GC.GetTotalMemory(forceFullCollection: true);
            long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
            var elapsed = Stopwatch.StartNew();
            var (frames, _) = await DecodeRepeatedAsync(codec, bytes, repetitions).ConfigureAwait(false);
            elapsed.Stop();
            long allocations = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
            long liveDelta = GC.GetTotalMemory(forceFullCollection: true) - liveBefore;
            double audioSeconds = frames / 48_000.0;
            Console.WriteLine(FormattableString.Invariant(
                $"{frames} stereo frames, {audioSeconds:F1} audio s, {elapsed.Elapsed.TotalSeconds:F3} wall s, {audioSeconds / elapsed.Elapsed.TotalSeconds:F1}x real time, {allocations:N0} bytes allocated, {liveDelta:N0} post-GC bytes delta."));
        }

        long baseline = GC.GetTotalMemory(forceFullCollection: true);
        var (_, peakLive) = await DecodeRepeatedAsync(codec, bytes, 1800, monitorHeap: true).ConfigureAwait(false);
        Console.WriteLine(FormattableString.Invariant(
            $"Peak live heap above baseline during decoder activity, sampled every 30 audio seconds after GC: {Math.Max(0, peakLive - baseline):N0} bytes."));
    }

    private static async Task<(long Frames, long PeakLive)> DecodeRepeatedAsync(Mp3AudioCodec codec, byte[] bytes, int repetitions, bool monitorHeap = false)
    {
        using var source = new MediaInput(new RepeatedStream(bytes, repetitions), leaveOpen: false);
        var output = new CountingOutput(monitorHeap);
        await codec.DecodeAsync(source, output, FloatOutput).ConfigureAwait(false);
        Assert.Equal(8064L * repetitions, output.Frames);
        return (output.Frames, output.PeakLive);
    }

    private sealed class PcmCollector(int channels) : IAudioOutput
    {
        public bool Completed { get; private set; }
        public MediaError? Failure { get; private set; }
        public List<float> Samples { get; } = [];

        public ValueTask WriteAsync(AudioBuffer buffer, CancellationToken cancellationToken = default)
        {
            Assert.Equal(channels, buffer.Channels);
            ReadOnlySpan<byte> data = buffer.Samples.Span;
            for (int offset = 0; offset < data.Length; offset += sizeof(float))
                Samples.Add(BinaryPrimitives.ReadSingleLittleEndian(data[offset..]));

            return ValueTask.CompletedTask;
        }

        public ValueTask CompleteAsync(CancellationToken cancellationToken = default)
        {
            Completed = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask FailAsync(MediaError error, CancellationToken cancellationToken = default)
        {
            Failure = error;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class CountingOutput(bool monitorHeap) : IAudioOutput
    {
        private long _nextSample = 30 * 48_000;
        public long Frames { get; private set; }
        public long PeakLive { get; private set; }

        public ValueTask WriteAsync(AudioBuffer buffer, CancellationToken cancellationToken = default)
        {
            Assert.Equal(2, buffer.Channels);
            Frames += buffer.FrameCount;
            if (monitorHeap && Frames >= _nextSample)
            {
                PeakLive = Math.Max(PeakLive, GC.GetTotalMemory(forceFullCollection: true));
                _nextSample += 30 * 48_000;
            }
            return ValueTask.CompletedTask;
        }

        public ValueTask CompleteAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
        public ValueTask FailAsync(MediaError error, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }

    private sealed class RepeatedStream(byte[] unit, int repetitions) : Stream
    {
        private long _remaining = (long)unit.Length * repetitions;
        private int _position;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }

        public override int Read(Span<byte> buffer)
        {
            int count = (int)Math.Min(Math.Min(buffer.Length, unit.Length - _position), _remaining);
            unit.AsSpan(_position, count).CopyTo(buffer);
            _position = (_position + count) % unit.Length;
            _remaining -= count;
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
