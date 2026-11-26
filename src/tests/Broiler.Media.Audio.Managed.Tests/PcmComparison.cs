using System;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class PcmComparison
{
    public static PcmComparisonResult Compare(ReadOnlySpan<float> reference, ReadOnlySpan<float> actual, int channels)
    {
        int expectedFrames = GetFrameCount(reference, channels);
        int actualFrames = GetFrameCount(actual, channels);
        if (expectedFrames != actualFrames)
            return new(expectedFrames, actualFrames, double.PositiveInfinity, double.PositiveInfinity);

        double peakError = 0;
        double worstChannelRmsError = 0;
        for (int channel = 0; channel < channels; channel++)
        {
            double squaredError = 0;
            for (int sample = channel; sample < reference.Length; sample += channels)
            {
                double delta = (double)actual[sample] - reference[sample];
                if (!double.IsFinite(delta))
                    return new(expectedFrames, actualFrames, double.PositiveInfinity, double.PositiveInfinity);

                peakError = Math.Max(peakError, Math.Abs(delta));
                squaredError += delta * delta;
            }

            worstChannelRmsError = Math.Max(worstChannelRmsError, Math.Sqrt(squaredError / expectedFrames));
        }

        return new(expectedFrames, actualFrames, peakError, worstChannelRmsError);
    }

    // A positive offset means the actual signal arrives late. Use the same
    // reference frames and a shared offset for every channel at each candidate.
    public static int FindBestFrameOffset(ReadOnlySpan<float> reference, ReadOnlySpan<float> actual,
        int channels, int maxOffset)
    {
        int referenceFrames = GetFrameCount(reference, channels);
        int actualFrames = GetFrameCount(actual, channels);
        ArgumentOutOfRangeException.ThrowIfNegative(maxOffset);

        int frames = Math.Min(referenceFrames, actualFrames);
        if (maxOffset > (frames - 1) / 2)
            throw new ArgumentOutOfRangeException(nameof(maxOffset));

        int bestOffset = 0;
        double bestError = AlignmentError(reference, actual, channels, frames, maxOffset, bestOffset);
        for (int distance = 1; distance <= maxOffset; distance++)
        {
            double leadError = AlignmentError(reference, actual, channels, frames, maxOffset, -distance);
            if (leadError < bestError)
            {
                bestOffset = -distance;
                bestError = leadError;
            }

            double lagError = AlignmentError(reference, actual, channels, frames, maxOffset, distance);
            if (lagError < bestError)
            {
                bestOffset = distance;
                bestError = lagError;
            }
        }

        return bestOffset;
    }

    private static double AlignmentError(ReadOnlySpan<float> reference, ReadOnlySpan<float> actual,
        int channels, int frames, int margin, int offset)
    {
        double squaredError = 0;
        int end = (frames - margin) * channels;
        int sampleOffset = offset * channels;
        for (int sample = margin * channels; sample < end; sample++)
        {
            double delta = (double)actual[sample + sampleOffset] - reference[sample];
            squaredError += delta * delta;
        }

        return squaredError;
    }

    private static int GetFrameCount(ReadOnlySpan<float> pcm, int channels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        if (pcm.IsEmpty || pcm.Length % channels != 0)
            throw new ArgumentException("PCM must contain at least one complete interleaved frame.", nameof(pcm));

        return pcm.Length / channels;
    }
}

internal readonly record struct PcmComparisonResult(
    int ExpectedFrames, int ActualFrames, double PeakError, double WorstChannelRmsError)
{
    public bool MeetsTolerance(double maxPeakError, double maxChannelRmsError) =>
        ExpectedFrames == ActualFrames && double.IsFinite(PeakError) &&
        PeakError <= maxPeakError && WorstChannelRmsError <= maxChannelRmsError;
}
