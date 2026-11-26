using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3ReferenceTests
{
    private const int PcmFrames = 5 * 1152;
    internal const double MaxPeakError = 2.0 / 32768;
    internal const double MaxChannelRmsError = 1.0 / 32768;

    public static ValueTask FixtureMatchesManifest()
    {
        byte[] mp3 = ReadFixture("mpeg1-mono-long.mp3");
        int[] frameOffsets = [0, 208, 417, 626, 835, 1044];
        Assert.Equal(frameOffsets[^1], mp3.Length);
        for (int frame = 0; frame < frameOffsets.Length - 1; frame++)
        {
            uint expectedHeader = frame == 0 ? 0xfffb50c4u : 0xfffb52c4u;
            ReadOnlySpan<byte> data = mp3.AsSpan(frameOffsets[frame], frameOffsets[frame + 1] - frameOffsets[frame]);
            Assert.Equal(expectedHeader, BinaryPrimitives.ReadUInt32BigEndian(data));
            ReadOnlySpan<byte> sideInfo = data.Slice(4, 17);
            Assert.Equal(0, (sideInfo[0] << 1) | (sideInfo[1] >> 7), "Expected an empty reservoir reference.");
            Assert.Equal(0, sideInfo[6] & 0x10, "Expected a long block in the first granule.");
            Assert.Equal(0, sideInfo[13] & 0x02, "Expected a long block in the second granule.");
        }

        float[] reference = ReadReference();
        PcmComparisonResult exact = PcmComparison.Compare(reference, reference, 1);
        Assert.Equal(PcmFrames, exact.ExpectedFrames);
        Assert.Equal(0d, exact.PeakError);
        Assert.Equal(0d, exact.WorstChannelRmsError);

        var quantizedPcm = new float[reference.Length];
        float peak = 0;
        for (int sample = 0; sample < reference.Length; sample++)
        {
            peak = Math.Max(peak, Math.Abs(reference[sample]));
            quantizedPcm[sample] = MathF.Round(reference[sample] * 32768) / 32768;
        }

        Assert.True(peak is > 0.4f and < 0.45f, "Expected an audible, unclipped signal.");
        PcmComparisonResult quantized = PcmComparison.Compare(reference, quantizedPcm, 1);
        Assert.True(quantized.MeetsTolerance(MaxPeakError, MaxChannelRmsError), $"Quantized PCM: {quantized}");
        return ValueTask.CompletedTask;
    }

    public static ValueTask ComparatorDetectsShiftGainAndWrongLength()
    {
        float[] reference = ReadReference();
        var delayed = new float[reference.Length];
        reference.AsSpan(0, reference.Length - 1).CopyTo(delayed.AsSpan(1));
        PcmComparisonResult shifted = PcmComparison.Compare(reference, delayed, 1);
        Assert.False(shifted.MeetsTolerance(MaxPeakError, MaxChannelRmsError));
        Assert.Equal(1, PcmComparison.FindBestFrameOffset(reference, delayed, 1, 4));
        Assert.Equal(-1, PcmComparison.FindBestFrameOffset(delayed, reference, 1, 4));
        Assert.Equal(0, PcmComparison.FindBestFrameOffset(reference, reference, 1, 4));

        float[] attenuated = Array.ConvertAll(reference, sample => sample * 0.75f);
        PcmComparisonResult gain = PcmComparison.Compare(reference, attenuated, 1);
        Assert.True(gain.PeakError > MaxPeakError);
        Assert.True(gain.WorstChannelRmsError > MaxChannelRmsError);
        Assert.False(gain.MeetsTolerance(MaxPeakError, MaxChannelRmsError));

        PcmComparisonResult shortOutput = PcmComparison.Compare(reference, reference.AsSpan(1), 1);
        Assert.Equal(PcmFrames - 1, shortOutput.ActualFrames);
        Assert.False(shortOutput.MeetsTolerance(MaxPeakError, MaxChannelRmsError));

        float[] invalidPcm = (float[])reference.Clone();
        invalidPcm[0] = float.NaN;
        Assert.False(PcmComparison.Compare(reference, invalidPcm, 1).MeetsTolerance(MaxPeakError, MaxChannelRmsError));
        return ValueTask.CompletedTask;
    }

    public static ValueTask ComparatorDetectsChannelSwap()
    {
        float[] asymmetricStereo = [0.125f, -0.375f, -0.25f, 0.5f, 0.375f, 0.125f, -0.5f, -0.125f];
        float[] swappedStereo = [-0.375f, 0.125f, 0.5f, -0.25f, 0.125f, 0.375f, -0.125f, -0.5f];
        Assert.True(PcmComparison.Compare(asymmetricStereo, asymmetricStereo, 2).MeetsTolerance(0, 0));
        PcmComparisonResult swapped = PcmComparison.Compare(asymmetricStereo, swappedStereo, 2);
        Assert.Equal(4, swapped.ActualFrames);
        Assert.Equal(0.75, swapped.PeakError);
        Assert.False(swapped.MeetsTolerance(MaxPeakError, MaxChannelRmsError));
        return ValueTask.CompletedTask;
    }

    public static async ValueTask DecodesFixtureToUntrimmedPcm()
    {
        using var stream = new MemoryStream(ReadFixture("mpeg1-mono-long.mp3"));
        var reader = new Mp3FrameReader(stream, MediaLimits.Default);
        var decoder = new Mp3PcmDecoder();
        var actual = new float[PcmFrames];
        int offset = 0;

        while (await reader.ReadFrameAsync().ConfigureAwait(false) is Mp3Frame frame)
        {
            float[] pcm = decoder.Decode(frame) ?? throw new AssertException("Expected a complete PCM frame.");
            Assert.Equal(1152, pcm.Length);
            Assert.True(offset + pcm.Length <= actual.Length, "Unexpected trailing PCM frame.");
            pcm.CopyTo(actual.AsSpan(offset));
            offset += pcm.Length;
        }

        Assert.Equal(PcmFrames, offset);
        float[] reference = ReadReference();
        PcmComparisonResult result = PcmComparison.Compare(reference, actual, 1);
        int alignment = PcmComparison.FindBestFrameOffset(reference, actual, 1, 4);
        Assert.Equal(0, alignment, $"PCM alignment differed by {alignment} frames. {result}");
        Assert.True(result.MeetsTolerance(MaxPeakError, MaxChannelRmsError), $"Decoded PCM did not match: {result}");
        Console.WriteLine(FormattableString.Invariant(
            $"         PCM errors relative to full scale: peak {result.PeakError:G5}, RMS {result.WorstChannelRmsError:G5}."));
    }

    private static float[] ReadReference()
    {
        byte[] pcm = ReadFixture("mpeg1-mono-long.f32le");
        Assert.Equal(PcmFrames * sizeof(float), pcm.Length);
        var samples = new float[PcmFrames];
        for (int sample = 0; sample < samples.Length; sample++)
            samples[sample] = BinaryPrimitives.ReadSingleLittleEndian(pcm.AsSpan(sample * sizeof(float), sizeof(float)));

        return samples;
    }

    private static byte[] ReadFixture(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", name));
}
