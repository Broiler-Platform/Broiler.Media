using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3AudioCodecTests
{
    public static async ValueTask SelectsAndStreamsFromSeekableAndForwardOnlyInputs()
    {
        byte[] encoded = ReadFixture("mpeg1-mono-long.mp3");
        float[] reference = ReadFloatPcm(ReadFixture("mpeg1-mono-long.f32le"));
        var options = new AudioDecodeOptions(AudioSampleFormat.Float32Interleaved, maxFramesPerBuffer: 127);
        var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());
        foreach (bool seekable in new[] { true, false })
        {
            using Stream stream = seekable ? new MemoryStream(encoded) : new ShortStream(encoded);
            using var input = new MediaInput(stream);
            MediaCodecMatch? match = await catalog.SelectAsync(MediaKind.Audio, input).ConfigureAwait(false);
            Assert.True(match?.Codec is Mp3AudioCodec);
            Assert.Equal(MediaProbeConfidence.High, match!.Result.Confidence);
            var codec = (Mp3AudioCodec)match.Codec;
            if (seekable)
            {
                Assert.Equal(0L, stream.Position);
                AudioStreamInfo info = await codec.GetInfoAsync(input, options).ConfigureAwait(false);
                AssertInfo(info, 44_100, 1, AudioSampleFormat.Float32Interleaved, reference.Length);
                Assert.Equal(0L, stream.Position);
            }
            else
            {
                // Probe the already-replayed prefix again before decoding.
                MediaCodecMatch? smaller = await catalog.SelectAsync(MediaKind.Audio, input,
                    new MediaProbeOptions(new MediaLimits(maxProbeBytes: 22))).ConfigureAwait(false);
                Assert.True(smaller?.Codec is Mp3AudioCodec);
            }

            var output = new RecordingOutput();
            await codec.DecodeAsync(input, output, options).ConfigureAwait(false);
            AssertOutput(output, 44_100, 1, 127, reference.Length, options.OutputSampleFormat);
            AssertPcm(reference, ReadFloatPcm(OutputBytes(output)), 1);
        }

        using var forwardInfo = new MediaInput(new ShortStream(encoded));
        AudioStreamInfo streaming = await new Mp3AudioCodec().GetInfoAsync(forwardInfo).ConfigureAwait(false);
        AssertInfo(streaming, 44_100, 1, AudioSampleFormat.PcmS16Interleaved, null);
    }

    public static async ValueTask PreservesCancelledProbeAndHandlesLargeId3()
    {
        byte[] encoded = ReadFixture("mpeg1-mono-long.mp3");
        const int tagSize = 5_000;
        var tagged = new byte[10 + tagSize + encoded.Length];
        "ID3"u8.CopyTo(tagged);
        tagged[3] = 3;
        tagged[8] = tagSize >> 7;
        tagged[9] = tagSize & 127;
        encoded.CopyTo(tagged, 10 + tagSize);

        var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());
        using var cancellation = new CancellationTokenSource();
        using var stream = new ShortStream(tagged, cancellation);
        using var input = new MediaInput(stream, new MediaSourceHints(fileExtension: ".mp3"));
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            catalog.SelectAsync(MediaKind.Audio, input, cancellationToken: cancellation.Token).AsTask()).ConfigureAwait(false);
        Assert.Equal(14, stream.BytesRead);

        MediaCodecMatch? match = await catalog.SelectAsync(MediaKind.Audio, input).ConfigureAwait(false);
        Assert.True(match?.Codec is Mp3AudioCodec);
        Assert.Equal(MediaProbeConfidence.Low, match!.Result.Confidence);
        var output = new RecordingOutput();
        await ((Mp3AudioCodec)match.Codec).DecodeAsync(input, output).ConfigureAwait(false);
        AssertOutput(output, 44_100, 1, 4096, 5760, AudioSampleFormat.PcmS16Interleaved);
        Assert.Equal(tagged.Length, stream.BytesRead);
    }

    public static async ValueTask MatchesGaplessLameReferencesAndStereoOrder()
    {
        using ZipArchive vectors = ZipFile.OpenRead(FixturePath("m5-gapless.zip"));
        var codec = new Mp3AudioCodec();
        foreach (var (name, rate, channels, frames) in new[]
        {
            ("info-44100-mono", 44_100, 1, 6174),
            ("xing-22050-stereo", 22_050, 2, 3087),
        })
        {
            byte[] encoded = ReadEntry(vectors, name + ".mp3");
            float[] reference = ReadFloatPcm(ReadEntry(vectors, name + ".f32le"));
            foreach (bool seekable in new[] { true, false })
            {
                AudioSampleFormat format = seekable ? AudioSampleFormat.Float32Interleaved : AudioSampleFormat.PcmS16Interleaved;
                var options = new AudioDecodeOptions(format, maxFramesPerBuffer: 73);
                using var infoInput = new MediaInput(seekable ? new MemoryStream(encoded) : new ShortStream(encoded), leaveOpen: false);
                AudioStreamInfo info = await codec.GetInfoAsync(infoInput, options).ConfigureAwait(false);
                AssertInfo(info, rate, channels, format, frames);

                using var input = new MediaInput(seekable ? new MemoryStream(encoded) : new ShortStream(encoded), leaveOpen: false);
                var output = new RecordingOutput();
                await codec.DecodeAsync(input, output, options).ConfigureAwait(false);
                AssertOutput(output, rate, channels, 73, frames, format);
                byte[] bytes = OutputBytes(output);
                float[] actual = format == AudioSampleFormat.Float32Interleaved ? ReadFloatPcm(bytes) : ReadIntegerPcm(bytes);
                AssertPcm(reference, actual, channels);
            }
        }

        float[] clipping = [-1.5f, -1f, 0f, 0.5f, 1f, 1.5f];
        byte[] pcm16 = Mp3PcmOutput.ConvertSamples(clipping, AudioSampleFormat.PcmS16Interleaved);
        short[] expected = [-32768, -32768, 0, 16384, 32767, 32767];
        for (int i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], BinaryPrimitives.ReadInt16LittleEndian(pcm16.AsSpan(i * 2)));
        Assert.SequenceEqual(clipping, ReadFloatPcm(Mp3PcmOutput.ConvertSamples(clipping, AudioSampleFormat.Float32Interleaved)));
    }

    public static async ValueTask PacketRoundTripPreservesGapless()
    {
        using ZipArchive vectors = ZipFile.OpenRead(FixturePath("m5-gapless.zip"));
        byte[] source = ReadEntry(vectors, "xing-22050-stereo.mp3");
        byte[] tag = [.. "ID3"u8, 4, 0, 0, 0, 0, 0, 17, .. "TIT2"u8, 0, 0, 0, 7, 0, 0, 3, .. "Packet"u8];
        byte[] tagged = [.. tag, .. source];
        using var inspect = new MemoryStream(tagged);
        Mp3Inspection inspection = await Mp3Inspection.ReadAsync(inspect).ConfigureAwait(false);
        Assert.Equal(0L, inspect.Position);
        Assert.Equal("Packet", inspection.Id3.Title);
        Assert.Equal("Xing", inspection.Seek!.Header);
        Assert.Equal(100, inspection.Seek.XingTable.Length);
        Assert.True(inspection.Seek.StartTrim > 0 && inspection.Seek.EndTrim > 0);

        using var stream = new ShortStream(tagged);
        var adapter = await Mp3DemuxReader.OpenAsync(stream).ConfigureAwait(false);
        using var rebuilt = new MemoryStream();
        rebuilt.Write(adapter.MetadataFrame!.Bytes.Span);
        long position = 0;
        bool usesReservoir = false;
        while (await adapter.ReadPacketAsync().ConfigureAwait(false) is { } packet)
        {
            Assert.Equal<long?>(position, packet.PresentationTimestamp);
            position += packet.Duration!.Value;
            Assert.True(Mp3FrameHeader.TryParse(packet.Payload.Span, out Mp3FrameHeader header));
            usesReservoir |= packet.Payload.Span[header.SideInformationOffset] != 0;
            rebuilt.Write(packet.Payload.Span);
        }
        Assert.True(usesReservoir);
        rebuilt.Position = 0;
        var output = new RecordingOutput();
        var options = new AudioDecodeOptions(AudioSampleFormat.Float32Interleaved, maxFramesPerBuffer: 73);
        using var input = new MediaInput(rebuilt);
        await new Mp3AudioCodec().DecodeAsync(input, output, options).ConfigureAwait(false);
        AssertOutput(output, 22_050, 2, 73, 3087, AudioSampleFormat.Float32Interleaved);
        AssertPcm(ReadFloatPcm(ReadEntry(vectors, "xing-22050-stereo.f32le")), ReadFloatPcm(OutputBytes(output)), 2);
    }

    public static async ValueTask HandlesVbriAndInvalidLameChecksum()
    {
        byte[] audio = ReadFixture("mpeg1-mono-long.mp3");
        var tag = new byte[208];
        audio.AsSpan(0, 4).CopyTo(tag);
        "VBRI"u8.CopyTo(tag.AsSpan(36));
        BinaryPrimitives.WriteUInt16BigEndian(tag.AsSpan(40), 1);
        BinaryPrimitives.WriteInt32BigEndian(tag.AsSpan(46), audio.Length + tag.Length);
        BinaryPrimitives.WriteInt32BigEndian(tag.AsSpan(50), 5);
        byte[] encoded = [.. tag, .. audio];
        var codec = new Mp3AudioCodec();
        var options = new AudioDecodeOptions(AudioSampleFormat.Float32Interleaved);
        using var forward = new MediaInput(new ShortStream(encoded));
        AssertInfo(await codec.GetInfoAsync(forward, options).ConfigureAwait(false), 44_100, 1, options.OutputSampleFormat, 5760);

        var output = new RecordingOutput();
        using var vbriInput = new MediaInput(new MemoryStream(encoded), leaveOpen: false);
        await codec.DecodeAsync(vbriInput, output, options).ConfigureAwait(false);
        AssertOutput(output, 44_100, 1, 4096, 5760, options.OutputSampleFormat);
        AssertPcm(ReadFloatPcm(ReadFixture("mpeg1-mono-long.f32le")), ReadFloatPcm(OutputBytes(output)), 1);

        // Seekable info counts the actual audio frames even if a VBRI count is stale.
        BinaryPrimitives.WriteInt32BigEndian(encoded.AsSpan(50), 2);
        using var seekable = new MediaInput(new MemoryStream(encoded));
        AssertInfo(await codec.GetInfoAsync(seekable, options).ConfigureAwait(false), 44_100, 1, options.OutputSampleFormat, 5760);

        using ZipArchive vectors = ZipFile.OpenRead(FixturePath("m5-gapless.zip"));
        byte[] badTag = ReadEntry(vectors, "info-44100-mono.mp3");
        badTag[21 + 120 + 35] ^= 1; // Keep Info, but invalidate the LAME tag checksum.
        using var bad = new MediaInput(new MemoryStream(badTag));
        AssertInfo(await codec.GetInfoAsync(bad, options).ConfigureAwait(false), 44_100, 1, options.OutputSampleFormat, 7 * 1152);
        output = new RecordingOutput();
        await codec.DecodeAsync(bad, output, options).ConfigureAwait(false);
        AssertOutput(output, 44_100, 1, 4096, 7 * 1152, options.OutputSampleFormat);
    }

    public static async ValueTask EnforcesEncodedAndDecodedLimits()
    {
        using ZipArchive vectors = ZipFile.OpenRead(FixturePath("m5-gapless.zip"));
        byte[] encoded = ReadEntry(vectors, "xing-22050-stereo.mp3");
        const int pcmFrames = 3087;
        const int channels = 2;
        var codec = new Mp3AudioCodec();
        var limits = new MediaLimits(maxEncodedBytes: encoded.Length, maxDecodedSamples: pcmFrames * channels,
            maxDecodedBytes: pcmFrames * channels * sizeof(float));
        var output = new RecordingOutput();
        using var stream = new ShortStream(encoded);
        using var input = new MediaInput(stream);
        await codec.DecodeAsync(input, output, new(AudioSampleFormat.Float32Interleaved, limits: limits)).ConfigureAwait(false);
        AssertOutput(output, 22_050, channels, 4096, pcmFrames, AudioSampleFormat.Float32Interleaved);
        Assert.Equal(encoded.Length, stream.BytesRead);

        await VerifyLimitFailure(encoded, new MediaLimits(maxEncodedBytes: encoded.Length - 1), true).ConfigureAwait(false);
        await VerifyLimitFailure(encoded, new MediaLimits(maxEncodedBytes: encoded.Length - 1), false).ConfigureAwait(false);
        await VerifyLimitFailure(encoded, new MediaLimits(maxDecodedSamples: pcmFrames * channels - 1), false).ConfigureAwait(false);
        await VerifyLimitFailure(encoded, new MediaLimits(maxDecodedBytes: pcmFrames * channels * sizeof(float) - 1), false).ConfigureAwait(false);

        static async ValueTask VerifyLimitFailure(byte[] data, MediaLimits settings, bool seekable)
        {
            using Stream source = seekable ? new MemoryStream(data) : new ShortStream(data);
            using var media = new MediaInput(source);
            var sink = new RecordingOutput();
            var codec = new Mp3AudioCodec();
            MediaException error = await Assert.ThrowsAsync<MediaException>(() =>
                codec.DecodeAsync(media, sink, new(AudioSampleFormat.Float32Interleaved, limits: settings)).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.LimitExceeded, error.Error.Code);
            Assert.Equal(Mp3AudioCodec.CodecDescriptor.Id, error.Error.CodecId);
            Assert.Equal(0, sink.Completed);
            Assert.Equal(1, sink.Failures);
            Assert.Equal(error.Error, sink.Error);
            Assert.True(sink.Buffers.Sum(buffer => (long)buffer.FrameCount * buffer.Channels) <= settings.MaxDecodedSamples);
            Assert.True(sink.Buffers.Sum(buffer => (long)buffer.Samples.Length) <= settings.MaxDecodedBytes);
            if (seekable)
                Assert.Equal(0L, source.Position);
        }
    }

    public static async ValueTask ObservesBackpressureCancellationAndFailures()
    {
        byte[] encoded = ReadFixture("mpeg1-mono-long.mp3");
        var codec = new Mp3AudioCodec();
        using (var cancellation = new CancellationTokenSource())
        using (var stream = new ShortStream(encoded))
        using (var input = new MediaInput(stream))
        {
            var output = new RecordingOutput(gate: true);
            Task decode = codec.DecodeAsync(input, output, cancellationToken: cancellation.Token).AsTask();
            await output.FirstWrite.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            Assert.Equal(212, stream.BytesRead);
            Assert.Equal(0, output.Buffers.Count);
            Assert.False(decode.IsCompleted);
            cancellation.Cancel();
            await Assert.ThrowsAsync<OperationCanceledException>(() => decode).ConfigureAwait(false);
            Assert.Equal(0, output.Completed);
            Assert.Equal(0, output.Failures);
            Assert.Equal(212, stream.BytesRead);
        }

        using (var input = new MediaInput(new MemoryStream(encoded)))
        {
            var output = new RecordingOutput(gate: true);
            Task decode = codec.DecodeAsync(input, output).AsTask();
            await output.FirstWrite.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            Assert.False(decode.IsCompleted);
            output.Release.TrySetResult();
            await decode.ConfigureAwait(false);
            AssertOutput(output, 44_100, 1, 4096, 5760, AudioSampleFormat.PcmS16Interleaved);
        }

        using (var truncated = new MediaInput(new MemoryStream(encoded[..^1])))
        {
            var output = new RecordingOutput();
            MediaException error = await Assert.ThrowsAsync<MediaException>(() => codec.DecodeAsync(truncated, output).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
            Assert.Equal(0, output.Completed);
            Assert.Equal(1, output.Failures);
        }

        foreach (bool failureDuringWrite in new[] { true, false })
        {
            using var input = new MediaInput(new MemoryStream(encoded));
            var output = new RecordingOutput(throwOnWrite: failureDuringWrite, throwOnComplete: !failureDuringWrite);
            MediaException error = await Assert.ThrowsAsync<MediaException>(() => codec.DecodeAsync(input, output).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.OutputFailed, error.Error.Code);
            Assert.True(error.InnerException is InvalidOperationException);
            Assert.Equal(0, output.Completed);
            Assert.Equal(1, output.Failures);
        }
    }

    public static async ValueTask RejectsCleanBoundaryTruncationWithValidGaplessTag()
    {
        using ZipArchive vectors = ZipFile.OpenRead(FixturePath("m5-gapless.zip"));
        byte[] encoded = ReadEntry(vectors, "info-44100-mono.mp3");
        int finalOffset = 0;
        using (var source = new MemoryStream(encoded))
        {
            var reader = new Mp3FrameReader(source, MediaLimits.Default);
            while (await reader.ReadFrameAsync().ConfigureAwait(false) is Mp3Frame frame)
                finalOffset = checked((int)frame.Offset);
        }

        Assert.True(finalOffset > 0);
        using var input = new MediaInput(new MemoryStream(encoded[..finalOffset]), leaveOpen: false);
        var codec = new Mp3AudioCodec();
        MediaException infoError = await Assert.ThrowsAsync<MediaException>(
            () => codec.GetInfoAsync(input).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, infoError.Error.Code);
        Assert.Equal(0L, input.Stream.Position);

        var output = new RecordingOutput();
        MediaException error = await Assert.ThrowsAsync<MediaException>(
            () => codec.DecodeAsync(input, output).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
        Assert.True(error.Message.Contains("gapless tag", StringComparison.Ordinal));
        Assert.Equal(0, output.Completed);
        Assert.Equal(1, output.Failures);
    }

    private static void AssertPcm(float[] reference, float[] samples, int channels)
    {
        PcmComparisonResult result = PcmComparison.Compare(reference, samples, channels);
        Assert.Equal(0, PcmComparison.FindBestFrameOffset(reference, samples, channels, 4));
        Assert.True(result.MeetsTolerance(Mp3ReferenceTests.MaxPeakError, Mp3ReferenceTests.MaxChannelRmsError),
            $"Public MP3 output differed from the reference: {result}");
    }

    private static void AssertInfo(AudioStreamInfo info, int rate, int channels, AudioSampleFormat format, long? frames)
    {
        Assert.Equal(rate, info.SampleRate);
        Assert.Equal(channels, info.Channels);
        Assert.Equal(format, info.SourceFormat);
        Assert.Equal(channels * AudioBuffer.BytesPerSample(format), info.BlockAlign);
        Assert.Equal(frames, info.TotalFrames);
        Assert.Equal(frames is long count ? TimeAt(count, rate) : (TimeSpan?)null, info.Duration);
    }

    private static void AssertOutput(RecordingOutput output, int rate, int channels, int limit, int frames, AudioSampleFormat format)
    {
        int position = 0;
        foreach (AudioBuffer buffer in output.Buffers)
        {
            Assert.True(buffer.FrameCount > 0 && buffer.FrameCount <= limit);
            Assert.Equal(rate, buffer.SampleRate);
            Assert.Equal(channels, buffer.Channels);
            Assert.Equal(format, buffer.SampleFormat);
            Assert.Equal(TimeAt(position, rate), buffer.Timestamp);
            position += buffer.FrameCount;
            Assert.Equal(TimeAt(position, rate), buffer.EndTimestamp);
        }

        Assert.Equal(frames, position);
        Assert.Equal(1, output.Completed);
        Assert.Equal(0, output.Failures);
    }

    private static TimeSpan TimeAt(long position, int rate) =>
        TimeSpan.FromTicks(position * TimeSpan.TicksPerSecond / rate);

    private static byte[] OutputBytes(RecordingOutput output)
    {
        using var destination = new MemoryStream();
        foreach (AudioBuffer buffer in output.Buffers)
            destination.Write(buffer.Samples.Span);
        return destination.ToArray();
    }

    private static float[] ReadFloatPcm(byte[] bytes)
    {
        var pcm = new float[bytes.Length / sizeof(float)];
        for (int i = 0; i < pcm.Length; i++)
            pcm[i] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(i * sizeof(float)));
        return pcm;
    }

    private static float[] ReadIntegerPcm(byte[] bytes)
    {
        var pcm = new float[bytes.Length / sizeof(short)];
        for (int i = 0; i < pcm.Length; i++)
            pcm[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * sizeof(short))) / 32768f;
        return pcm;
    }

    private static string FixturePath(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", name);
    private static byte[] ReadFixture(string name) => File.ReadAllBytes(FixturePath(name));

    private static byte[] ReadEntry(ZipArchive archive, string name)
    {
        ZipArchiveEntry entry = archive.GetEntry(name) ?? throw new AssertException($"Missing vector {name}.");
        byte[] bytes = new byte[checked((int)entry.Length)];
        using Stream source = entry.Open();
        source.ReadExactly(bytes);
        return bytes;
    }

    private sealed class RecordingOutput(bool gate = false, bool throwOnWrite = false, bool throwOnComplete = false) : IAudioOutput
    {
        public List<AudioBuffer> Buffers { get; } = [];
        public TaskCompletionSource FirstWrite { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Completed { get; private set; }
        public int Failures { get; private set; }
        public MediaError? Error { get; private set; }

        public async ValueTask WriteAsync(AudioBuffer buffer, CancellationToken cancellationToken = default)
        {
            FirstWrite.TrySetResult();
            if (gate)
                await Release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            if (throwOnWrite)
                throw new InvalidOperationException("Test output write failed.");
            Buffers.Add(buffer);
        }

        public ValueTask CompleteAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (throwOnComplete)
                throw new InvalidOperationException("Test output completion failed.");
            Completed++;
            return ValueTask.CompletedTask;
        }

        public ValueTask FailAsync(MediaError error, CancellationToken cancellationToken = default)
        {
            Failures++;
            Error = error;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ShortStream(byte[] bytes, CancellationTokenSource? interrupt = null) : Stream
    {
        public int BytesRead { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (BytesRead >= 14)
                interrupt?.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            int count = Math.Min(Math.Min(buffer.Length, 7), bytes.Length - BytesRead);
            bytes.AsSpan(BytesRead, count).CopyTo(buffer.Span);
            BytesRead += count;
            return ValueTask.FromResult(count);
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
