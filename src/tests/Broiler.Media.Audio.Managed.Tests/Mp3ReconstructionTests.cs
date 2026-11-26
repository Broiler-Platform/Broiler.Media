using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3ReconstructionTests
{
    public static async ValueTask MatchesLayerIIIReferenceVectors()
    {
        using ZipArchive vectors = OpenVectors();
        (string Name, int Rate, int Channels, int Frames)[] cases =
        [
            ("8000-crc", 8_000, 2, 4),
            ("11025-joint", 11_025, 2, 5),
            ("12000-stereo", 12_000, 2, 5),
            ("16000-mono", 16_000, 1, 6),
            ("22050-stereo", 22_050, 2, 8),
            ("24000-joint", 24_000, 2, 8),
            ("32000-vbr", 32_000, 2, 5),
            ("44100-free", 44_100, 2, 7),
            ("48000-joint", 48_000, 2, 7),
            ("44100-mixed", 44_100, 1, 3),
            ("44100-dual", 44_100, 2, 2),
            ("44100-intensity", 44_100, 2, 3),
            ("22050-combined", 22_050, 2, 6),
        ];

        var modes = new HashSet<(Mp3ChannelMode, int)>();
        var blocks = new HashSet<(Mp3BlockType, bool)>();
        var variableBitrates = new HashSet<int>();
        bool sawPadding = false, sawReservoir = false;
        double peak = 0, worstRms = 0;
        foreach (var (name, rate, channels, expectedFrames) in cases)
        {
            ZipArchiveEntry referenceEntry = GetEntry(vectors, name + ".f32le");
            byte[] referenceBytes = new byte[checked((int)referenceEntry.Length)];
            using (Stream referenceStream = referenceEntry.Open())
                await referenceStream.ReadExactlyAsync(referenceBytes).ConfigureAwait(false);

            float[] reference = new float[referenceBytes.Length / sizeof(float)];
            for (int i = 0; i < reference.Length; i++)
                reference[i] = BinaryPrimitives.ReadSingleLittleEndian(referenceBytes.AsSpan(i * sizeof(float)));

            using Stream input = GetEntry(vectors, name + ".mp3").Open();
            var reader = new Mp3FrameReader(input, MediaLimits.Default);
            var decoder = new Mp3PcmDecoder();
            var actual = new float[reference.Length];
            int offset = 0, frames = 0;
            while (await reader.ReadFrameAsync().ConfigureAwait(false) is Mp3Frame frame)
            {
                Mp3FrameHeader header = frame.Header;
                Assert.Equal(rate, header.SampleRate, name);
                Assert.Equal(channels, header.Channels, name);
                Assert.Equal(name == "8000-crc", header.HasCrc, name);
                Assert.Equal(name == "44100-free", header.IsFreeFormat, name);
                modes.Add((header.ChannelMode, header.ModeExtension));
                if (name == "32000-vbr")
                    variableBitrates.Add(header.BitrateKbps!.Value);
                sawPadding |= header.Padding != 0;

                Mp3SideInformation side = Mp3SideInformation.Parse(frame);
                sawReservoir |= side.MainDataBegin != 0;
                for (int granule = 0; granule < side.GranuleCount; granule++)
                {
                    for (int channel = 0; channel < channels; channel++)
                    {
                        Mp3GranuleInfo info = side.GetGranule(granule, channel);
                        blocks.Add((info.BlockType, info.IsMixedShort));
                    }
                }

                float[] pcm = DecodeRequired(decoder, frame);
                Assert.Equal(header.SamplesPerFrame * channels, pcm.Length, name);
                Assert.True(pcm.Length <= actual.Length - offset, $"Extra PCM for {name}.");
                pcm.CopyTo(actual.AsSpan(offset));
                offset += pcm.Length;
                frames++;
            }

            Assert.Equal(expectedFrames, frames, name);
            Assert.Equal(actual.Length, offset, name);
            PcmComparisonResult result = PcmComparison.Compare(reference, actual, channels);
            Assert.Equal(0, PcmComparison.FindBestFrameOffset(reference, actual, channels, 4), name);
            Assert.True(result.MeetsTolerance(Mp3ReferenceTests.MaxPeakError, Mp3ReferenceTests.MaxChannelRmsError),
                $"{name} differed from the reference: {result}");
            peak = Math.Max(peak, result.PeakError);
            worstRms = Math.Max(worstRms, result.WorstChannelRmsError);
        }

        Assert.True(modes.SetEquals([(Mp3ChannelMode.Mono, 0), (Mp3ChannelMode.Stereo, 0),
            (Mp3ChannelMode.DualChannel, 0), (Mp3ChannelMode.JointStereo, 1),
            (Mp3ChannelMode.JointStereo, 2), (Mp3ChannelMode.JointStereo, 3)]));
        Assert.True(blocks.SetEquals([(Mp3BlockType.Long, false), (Mp3BlockType.Start, false),
            (Mp3BlockType.Short, false), (Mp3BlockType.Short, true), (Mp3BlockType.Stop, false)]));
        Assert.True(variableBitrates.Count > 1);
        Assert.True(sawPadding);
        Assert.True(sawReservoir);
        Console.WriteLine(FormattableString.Invariant(
            $"         {cases.Length} vectors, worst peak {peak:G5}, worst channel RMS {worstRms:G5}."));
    }

    public static ValueTask MixedEightKilohertzUsesBandSplitAndWindowGain()
    {
        Assert.True(Mp3FrameHeader.TryParse([0xff, 0xe3, 0x88, 0xc0], out Mp3FrameHeader header));
        Assert.Equal(8_000, header.SampleRate);
        var coefficients = new short[576];
        coefficients[53] = coefficients[71] = coefficients[72] = coefficients[84] = coefficients[96] = 1;
        Mp3GranuleInfo info = default;
        info = info with { BlockType = Mp3BlockType.Short, MixedBlock = true, GlobalGain = 210, SubblockGain1 = 1, SubblockGain2 = 2 };
        var factors = new Mp3Scalefactors(new byte[36], null, 6, false, false);
        var granule = new Mp3SpectralGranule(info, factors, coefficients);
        Span<double> spectrum = stackalloc double[576];
        Mp3HybridSynthesis.Requantize(header, granule, spectrum);
        Assert.Equal(1d, spectrum[72]);
        Assert.Equal(0.25d, spectrum[84]);
        Assert.Equal(0.0625d, spectrum[96]);

        int longSubbands = Mp3HybridSynthesis.ReorderShort(header, granule, spectrum);
        Assert.Equal(4, longSubbands);
        Assert.Equal(1d, spectrum[72]);
        Assert.Equal(0.25d, spectrum[73]);
        Assert.Equal(0.0625d, spectrum[74]);
        Mp3HybridSynthesis.ReduceAliases(spectrum, longSubbands);
        Assert.True(spectrum[54] < 0, "Expected alias reduction at the third long-subband boundary.");
        Assert.Equal(1d, spectrum[71]);
        Assert.Equal(1d, spectrum[72]);
        return ValueTask.CompletedTask;
    }

    public static ValueTask IntensityStereoUsesEachShortWindowAndTopBand()
    {
        Assert.True(Mp3FrameHeader.TryParse([0xff, 0xfb, 0x90, 0x70], out Mp3FrameHeader header));
        var positions = new byte[39];
        positions[1] = 3;
        positions[2] = positions[35] = 6;
        Mp3GranuleInfo info = default;
        info = info with { BlockType = Mp3BlockType.Short };
        var factors = new Mp3Scalefactors(new byte[39], positions, 0, false, false);
        var granule = new Mp3SpectralGranule(info, factors, new short[576]);
        var left = new double[576];
        var right = new double[576];
        left[0] = left[4] = left[8] = left[464] = left[520] = 1;
        right[348] = 1; // Window 1 of the last transmitted short band.

        Mp3Stereo.Reconstruct(header, granule, left, right);
        Assert.Equal(0d, left[0]);
        Assert.Equal(1d, right[0]);
        Assert.Near(MathF.Sqrt(0.5f), (float)left[4]);
        Assert.Near(MathF.Sqrt(0.5f), (float)right[4]);
        Assert.Equal(1d, left[8]);
        Assert.Equal(0d, right[8]);
        Assert.Near(0.5f, (float)left[464]);
        Assert.Near(0.5f, (float)right[464]);
        Assert.Equal(1d, left[520]);
        Assert.Equal(0d, right[520]);
        return ValueTask.CompletedTask;
    }

    public static async ValueTask RejectsDamageAndClearsDecoderState()
    {
        using ZipArchive vectors = OpenVectors();
        using Stream input = GetEntry(vectors, "8000-crc.mp3").Open();
        var reader = new Mp3FrameReader(input, MediaLimits.Default);
        Mp3Frame first = await ReadRequired(reader).ConfigureAwait(false);
        Mp3Frame second = await ReadRequired(reader).ConfigureAwait(false);
        Mp3Frame third = await ReadRequired(reader).ConfigureAwait(false);
        Assert.True(Mp3SideInformation.Parse(third).MainDataBegin > 0);
        var decoder = new Mp3PcmDecoder();
        float[] initial = DecodeRequired(decoder, first);

        byte[] damagedBytes = second.Bytes.ToArray();
        damagedBytes[4] ^= 1;
        var damaged = new Mp3Frame(second.Offset, second.Header, damagedBytes);
        MediaException error = await Assert.ThrowsAsync<MediaException>(
            () => Task.FromResult(decoder.Decode(damaged))).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
        Assert.Equal<long?>(second.Offset, error.Error.ByteOffset);
        Assert.True(decoder.Decode(third) is null, "A dependent frame cannot reuse bytes from the corrupt sequence.");

        var restart = new Mp3Frame(third.Offset + third.Bytes.Length, first.Header, first.Bytes.ToArray());
        Assert.True(initial.AsSpan().SequenceEqual(DecodeRequired(decoder, restart)), "Restart must reproduce fresh filter state.");

        byte[] jointHeader = [0xff, 0xfb, 0x90, 0x60];
        Assert.True(Mp3FrameHeader.TryParse(jointHeader, out Mp3FrameHeader header));
        var mismatchedBlocks = new byte[header.FrameLength!.Value];
        jointHeader.CopyTo(mismatchedBlocks, 0);
        mismatchedBlocks[18] = 0xa0; // First right granule switches to start; left is long.
        var invalidJoint = new Mp3Frame(0, header, mismatchedBlocks);
        error = await Assert.ThrowsAsync<MediaException>(
            () => Task.FromResult(decoder.Decode(invalidJoint))).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
        Assert.True(error.Message.Contains("block layouts", StringComparison.Ordinal));
    }

    private static ZipArchive OpenVectors() =>
        ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "m4-vectors.zip"));

    private static ZipArchiveEntry GetEntry(ZipArchive archive, string name) =>
        archive.GetEntry(name) ?? throw new AssertException($"Missing reference vector {name}.");

    private static async ValueTask<Mp3Frame> ReadRequired(Mp3FrameReader reader) =>
        await reader.ReadFrameAsync().ConfigureAwait(false) ?? throw new AssertException("Expected an MP3 frame.");

    private static float[] DecodeRequired(Mp3PcmDecoder decoder, Mp3Frame frame) =>
        decoder.Decode(frame) ?? throw new AssertException("Expected a PCM frame.");
}
