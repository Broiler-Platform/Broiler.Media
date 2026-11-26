using System;
using System.IO;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3SynthesisTests
{
    public static ValueTask RequantizesAndReducesAliases()
    {
        Assert.True(Mp3FrameHeader.TryParse([0xff, 0xfb, 0x50, 0xc0], out Mp3FrameHeader header));
        var coefficients = new short[576];
        var factors = new byte[22];
        coefficients[0] = 8;
        coefficients[62] = -8; // The start of long scalefactor band 11.
        factors[0] = 1;
        factors[11] = 2;
        Mp3GranuleInfo info = default;
        info = info with { GlobalGain = 214 };
        var scalefactors = new Mp3Scalefactors(factors, null, 22, preflag: true, intensityScale: false);
        var spectrum = new double[576];

        Mp3HybridSynthesis.Requantize(header, new(info, scalefactors, coefficients), spectrum);
        Near(16 * Math.Sqrt(2), spectrum[0]);
        Near(-16 / Math.Sqrt(2), spectrum[62]);
        Assert.Equal(0d, spectrum[63]);

        Mp3HybridSynthesis.Requantize(header,
            new(info with { ScalefactorScale = true }, scalefactors, coefficients), spectrum);
        Near(16, spectrum[0]);
        Near(-4, spectrum[62]);

        Array.Clear(spectrum);
        spectrum[17] = 1;
        spectrum[18] = 2;
        Mp3HybridSynthesis.ReduceAliases(spectrum);
        double normalization = 1 / Math.Sqrt(1.36);
        Near(2.2 * normalization, spectrum[17]);
        Near(1.4 * normalization, spectrum[18]);
        Assert.Equal(0d, spectrum[16]);
        Assert.Equal(0d, spectrum[19]);
        return ValueTask.CompletedTask;
    }

    public static ValueTask IsolatedLinePreservesWindowAndOverlap()
    {
        const int band = 1;
        const int line = 3;
        const int subbandStart = band * 18;
        var hybrid = new Mp3HybridSynthesis();
        var spectrum = new double[576];
        spectrum[subbandStart + line] = 1;
        hybrid.Transform(spectrum);
        for (int index = 0; index < spectrum.Length; index++)
        {
            int sample = index - subbandStart;
            double expected = sample is >= 0 and < 18 ? IsolatedLineSample(sample, line) : 0;
            Near(expected, spectrum[index]);
        }

        Array.Clear(spectrum);
        hybrid.Transform(spectrum);
        for (int sample = 0; sample < 18; sample++)
            Near(IsolatedLineSample(sample + 18, line), spectrum[subbandStart + sample]);

        Array.Clear(spectrum);
        hybrid.Transform(spectrum);
        Assert.True(spectrum.AsSpan().IndexOfAnyExcept(0d) < 0);
        return ValueTask.CompletedTask;
    }

    public static ValueTask PolyphaseImpulseUsesWindowAndClearsHistory()
    {
        var filter = new Mp3PolyphaseSynthesis();
        var subband = new double[576];
        var pcm = new float[576];
        filter.Synthesize(subband, pcm);
        Assert.True(pcm.AsSpan().IndexOfAnyExcept(0f) < 0, "Zero subbands must produce silence.");

        subband[0] = 1;
        filter.Synthesize(subband, pcm);
        Near(-Math.Cos(17 * Math.PI / 64) / 65536, pcm[1], 5e-8);
        Near(-29 * Math.Cos(48 * Math.PI / 64) / 65536, pcm[32], 5e-8);
        Near(75038 * Math.Cos(Math.PI / 4) / 65536, pcm[256], 5e-8);
        Near(Math.Cos(79 * Math.PI / 64) / 65536, pcm[511], 5e-8);
        Assert.True(pcm.AsSpan(512).IndexOfAnyExcept(0f) < 0, "The impulse must expire after 16 slots.");

        Array.Clear(subband);
        subband[17] = 1;
        filter.Synthesize(subband, pcm);
        filter.Reset();
        Array.Clear(subband);
        filter.Synthesize(subband, pcm);
        Assert.True(pcm.AsSpan().IndexOfAnyExcept(0f) < 0, "Reset must discard pending synthesis history.");
        return ValueTask.CompletedTask;
    }

    public static async ValueTask PcmDecoderResetsAtDiscontinuity()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "mpeg1-mono-long.mp3");
        using FileStream source = File.OpenRead(path);
        var reader = new Mp3FrameReader(source, MediaLimits.Default);
        Mp3Frame first = await reader.ReadFrameAsync().ConfigureAwait(false) ?? throw new AssertException("Missing first frame.");
        Mp3Frame second = await reader.ReadFrameAsync().ConfigureAwait(false) ?? throw new AssertException("Missing second frame.");
        var decoder = new Mp3PcmDecoder();
        DecodeRequired(decoder, first);
        float[] contiguous = DecodeRequired(decoder, second);

        var atNewOffset = new Mp3Frame(second.Offset + second.Bytes.Length + 1, second.Header, second.Bytes.ToArray());
        float[] afterGap = DecodeRequired(decoder, atNewOffset);
        float[] fresh = DecodeRequired(new Mp3PcmDecoder(), second);
        Assert.False(contiguous.AsSpan().SequenceEqual(fresh), "Contiguous frames must retain state.");
        Assert.True(afterGap.AsSpan().SequenceEqual(fresh), "A discontinuity must start with fresh state.");
    }

    public static ValueTask MixedStartAndStopKeepTwoNormalWindows()
    {
        foreach (Mp3BlockType transition in new[] { Mp3BlockType.Start, Mp3BlockType.Stop })
        {
            var ordinary = new Mp3HybridSynthesis();
            var mixed = new Mp3HybridSynthesis();
            var reference = new double[576];
            var spectrum = new double[576];
            reference[0] = reference[18] = spectrum[0] = spectrum[18] = spectrum[36] = 1;
            ordinary.Transform(reference);
            mixed.Transform(spectrum, transition, longSubbands: 2);
            Assert.True(reference.AsSpan(0, 36).SequenceEqual(spectrum.AsSpan(0, 36)));
            Array.Clear(reference);
            Array.Clear(spectrum);
            ordinary.Transform(reference);
            mixed.Transform(spectrum);
            Assert.True(reference.AsSpan(0, 36).SequenceEqual(spectrum.AsSpan(0, 36)));
        }

        return ValueTask.CompletedTask;
    }

    private static float[] DecodeRequired(Mp3PcmDecoder decoder, Mp3Frame frame) =>
        decoder.Decode(frame) ?? throw new AssertException("Expected a PCM frame.");

    private static double IsolatedLineSample(int sample, int line)
    {
        double imdct = Math.Cos(Math.PI / 18 * (sample + 9.5) * (line + 0.5));
        double window = Math.Sin(Math.PI / 36 * (sample + 0.5));
        return (sample % 2 == 0 ? 1 : -1) * imdct * window;
    }

    private static void Near(double expected, double actual, double tolerance = 1e-12) =>
        Assert.True(Math.Abs(expected - actual) <= tolerance, $"Expected {expected:R} within {tolerance:G}, got {actual:R}.");
}
