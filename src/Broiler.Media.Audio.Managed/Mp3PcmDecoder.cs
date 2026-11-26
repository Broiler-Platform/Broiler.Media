using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Broiler-AI:           Origin=AI; IP=Low; Security=Medium; Resources=ISO/IEC-11172-3,ISO/IEC-13818-3; Fingerprint=TBF
// Broiler-Falsified-If: frame boundaries insert samples, discard overlap, or mix synthesis history between channels
// Broiler-Human:        PENDING
internal sealed class Mp3PcmDecoder
{
    private readonly Mp3MainDataDecoder _mainData = new();
    private readonly Mp3HybridSynthesis[] _hybrid = [new(), new()];
    private readonly Mp3PolyphaseSynthesis[] _polyphase = [new(), new()];

    private long? _nextOffset;
    private Mp3FrameHeader _previousHeader;

    public void Reset()
    {
        _mainData.Reset();
        ResetChannel(0);
        ResetChannel(1);
        _nextOffset = null;
    }

    // Returns one untrimmed interleaved PCM frame, or null while the reservoir is priming.
    public float[]? Decode(Mp3Frame frame)
    {
        Mp3FrameHeader header = frame.Header;
        if (_nextOffset != frame.Offset || !_previousHeader.IsCompatibleWith(header))
            Reset();
        else if (header.Channels != _previousHeader.Channels)
            ResetChannel(1);

        Mp3SpectralFrame? spectral;
        try
        {
            spectral = _mainData.Decode(frame);
            if (spectral is not null && header.ChannelMode == Mp3ChannelMode.JointStereo && header.ModeExtension != 0)
                ValidateJointStereoBlocks(spectral, frame.Offset);
        }
        catch (MediaException)
        {
            Reset();
            throw;
        }

        _nextOffset = checked(frame.Offset + frame.Bytes.Length);
        _previousHeader = header;
        if (spectral is null)
            return null;

        const int lines = Mp3GranuleInfo.SpectralLines;
        Span<double> left = stackalloc double[lines];
        Span<double> right = stackalloc double[lines];
        var pcm = new float[header.SamplesPerFrame * header.Channels];
        for (int index = 0; index < spectral.GranuleCount; index++)
        {
            Span<float> output = pcm.AsSpan(index * lines * header.Channels, lines * header.Channels);
            Mp3SpectralGranule leftGranule = spectral.GetGranule(index, 0);
            Mp3HybridSynthesis.Requantize(header, leftGranule, left);
            if (header.Channels == 2)
            {
                Mp3SpectralGranule rightGranule = spectral.GetGranule(index, 1);
                Mp3HybridSynthesis.Requantize(header, rightGranule, right);
                Mp3Stereo.Reconstruct(header, rightGranule, left, right);
                SynthesizeChannel(header, rightGranule, right, output[1..], 1);
            }

            SynthesizeChannel(header, leftGranule, left, output, 0);
        }

        return pcm;
    }

    private void SynthesizeChannel(Mp3FrameHeader header, Mp3SpectralGranule granule,
        Span<double> spectrum, Span<float> output, int channel)
    {
        int longSubbands = Mp3HybridSynthesis.ReorderShort(header, granule, spectrum);
        Mp3HybridSynthesis.ReduceAliases(spectrum, longSubbands);
        // Mixed start and stop blocks keep normal windows in the low subbands.
        int normalWindowSubbands = granule.Info.BlockType == Mp3BlockType.Short
            ? longSubbands
            : granule.Info.MixedBlock ? (header.SampleRate == 8_000 ? 4 : 2) : 0;
        _hybrid[channel].Transform(spectrum, granule.Info.BlockType, normalWindowSubbands);
        _polyphase[channel].Synthesize(spectrum, output, header.Channels);
    }

    private void ResetChannel(int channel)
    {
        _hybrid[channel].Reset();
        _polyphase[channel].Reset();
    }

    private static void ValidateJointStereoBlocks(Mp3SpectralFrame spectral, long offset)
    {
        for (int index = 0; index < spectral.GranuleCount; index++)
        {
            Mp3GranuleInfo left = spectral.GetGranule(index, 0).Info;
            Mp3GranuleInfo right = spectral.GetGranule(index, 1).Info;
            if (left.BlockType != right.BlockType || left.IsMixedShort != right.IsMixedShort)
                throw new MediaException(new MediaError(MediaErrorCode.InvalidData,
                    "MP3 joint stereo channels have incompatible block layouts.", byteOffset: offset));
        }
    }
}
