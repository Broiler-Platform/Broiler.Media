# Broiler.Media Code Assurance

GENERATED - DO NOT EDIT MANUALLY. Regenerate with
`dotnet tool run hairs -- assurance generate --root .`, which rewrites this file,
`HUMAN_REVIEW.md`, `hairs.manifest.json` and every generated source header from the
product tree.

**No code unit in this component carries a decision on its human line yet.** This report
records that absence precisely. It is not a claim that the code is reviewed, assured or safe,
and the figures below are the measurement of how far from that claim the per-unit record is.

## Summary

| Metric | Value |
|---|---:|
| Files scanned | 180 |
| Files not covered | 0 |
| Files carrying an annotation | 166 |
| Code units | 2516 |
| Relevant | 1496 |
| Exempt by predicate | 1020 |
| Annotated | 1496 of 1496 (100%) |
| Human reviewed | 0 of 1496 (0%) |
| Unverified | 1496 |

## Review states

| State | Count |
|---|---:|
| NEW | 0 |
| AI_ASSESSED | 0 |
| HUMAN_PENDING | 1496 |
| HUMAN_APPROVED_PENDING_FINGERPRINT | 0 |
| VERIFIED | 0 |
| STALE | 0 |
| EXEMPT | 1020 |

## IP risk

| Value | Units |
|---|---:|
| None | 64 |
| Low | 1416 |
| Medium | 0 |
| High | 16 |
| Unknown | 0 |
| *not annotated* | 0 |

## Security risk

| Value | Units |
|---|---:|
| None | 0 |
| Low | 903 |
| Medium | 343 |
| High | 248 |
| Critical | 2 |
| *not annotated* | 0 |

## Resource impact

| Metric | Value |
|---|---:|
| Maximum | 10 / 10 |
| Average over annotated units | 1.1 / 10 |
| Units scored | 1496 |

## High-security review areas

- `Broiler.Media.Audio.Managed.FlacAudioCodec.FlacPacketDecoder.DecodeFrameAsync(ReadOnlyMemory<byte>, long, IAudioOutput, CancellationToken, int?)` in `src/Broiler.Media.Audio.Managed/FlacAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder.DecodeGranules(Mp3Frame, Mp3SideInformation, ReadOnlySpan<byte>)` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder.DecodeCoefficients(ref Mp3BitReader, Mp3GranuleInfo)` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3PcmDecoder.Decode(Mp3Frame)` in `src/Broiler.Media.Audio.Managed/Mp3PcmDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3PcmOutput.ConvertSamples(ReadOnlySpan<float>, AudioSampleFormat)` in `src/Broiler.Media.Audio.Managed/Mp3PcmOutput.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3PolyphaseSynthesis.Synthesize(ReadOnlySpan<double>, Span<float>, int)` in `src/Broiler.Media.Audio.Managed/Mp3PolyphaseSynthesis.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3ScalefactorDecoder.Read(ref Mp3BitReader, Mp3FrameHeader, Mp3GranuleInfo, int, int, Mp3Scalefactors?, long)` in `src/Broiler.Media.Audio.Managed/Mp3ScalefactorDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3ScalefactorDecoder.ReadLsf(ref Mp3BitReader, Mp3GranuleInfo, byte[], byte[]?)` in `src/Broiler.Media.Audio.Managed/Mp3ScalefactorDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3SideInformation.Parse(Mp3Frame)` in `src/Broiler.Media.Audio.Managed/Mp3SideInformation.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.Mp3Stereo.Reconstruct(Mp3FrameHeader, Mp3SpectralGranule, Span<double>, Span<double>)` in `src/Broiler.Media.Audio.Managed/Mp3Stereo.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec.GetInfoAsync(MediaInput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec.DecodeAsync(MediaInput, IAudioOutput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ConvertSamples(ReadOnlySpan<byte>, WaveFormat, AudioSampleFormat, int)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ReadPcmSample(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioBuffer` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioBuffer.AudioBuffer(ReadOnlyMemory<byte>, AudioSampleFormat, int, int, int, TimeSpan, TimeSpan)` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioBuffer.BytesPerSample(AudioSampleFormat)` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioCodec` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioCodec.GetInfoAsync(MediaInput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioCodec.DecodeAsync(MediaInput, IAudioOutput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioDecodeOptions` in `src/Broiler.Media.Audio/AudioDecodeOptions.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.AudioDecodeOptions.AudioDecodeOptions(AudioSampleFormat, int, MediaLimits?)` in `src/Broiler.Media.Audio/AudioDecodeOptions.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.IAudioOutput` in `src/Broiler.Media.Audio/IAudioOutput.cs` - Security=High, human line PENDING
- `Broiler.Media.Audio.IAudioOutput.WriteAsync(AudioBuffer, CancellationToken)` in `src/Broiler.Media.Audio/IAudioOutput.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.ContainerStream.ReadUpToAsync(Memory<byte>, CancellationToken)` in `src/Broiler.Media.Containers/ContainerStream.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.FlacFrameParser.ReadSubframe(ref FrameBits, int, int, long[]?)` in `src/Broiler.Media.Containers/FlacFrameParser.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.FlacMetadataReader.OpenAsync(Stream, MediaLimits?, CancellationToken)` in `src/Broiler.Media.Containers/FlacMetadataReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.FlacStreamMetadata.ReadAsync(FlacMetadataReader, DemuxLimits, CancellationToken)` in `src/Broiler.Media.Containers/FlacStreamMetadata.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.FlacStreamMetadata.ParseComments(ReadOnlySpan<byte>, int, long, CancellationToken)` in `src/Broiler.Media.Containers/FlacStreamMetadata.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.IndexedMatroskaReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/IndexedMatroskaReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.MatroskaBlock.Parse(byte[], MatroskaElement, MatroskaElement, long, ulong, long, long, Dictionary<uint, MatroskaTrack>, bool?, long?, long)` in `src/Broiler.Media.Containers/MatroskaBlock.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.MatroskaEbmlReader.ReadPayloadAsync(MatroskaElement, int, CancellationToken)` in `src/Broiler.Media.Containers/MatroskaEbmlReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.MatroskaMuxWriter.CreateAsync(Stream, IReadOnlyList<MuxTrackDefinition>, MuxOptions?, CancellationToken)` in `src/Broiler.Media.Containers/MatroskaMuxWriter.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.MediaDemuxer.InspectCapabilities(MediaContainerFormat, IDemuxReader, MediaCodecCatalog?)` in `src/Broiler.Media.Containers/MediaDemuxer.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp3.Mp3FrameHeader.TryParse(ReadOnlySpan<byte>, out Mp3FrameHeader)` in `src/Broiler.Media.Containers/Mp3/Mp3FrameHeader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp3.Mp3FrameProbe.Probe(ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/Mp3/Mp3FrameProbe.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp3.Mp3FrameReader` in `src/Broiler.Media.Containers/Mp3/Mp3FrameReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp3.Mp3Id3Text.Deunsynchronize(ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/Mp3/Mp3Inspection.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp4DemuxReader.ReadMetadataAsync(IsoBmffReader, IsoBmffBox, DemuxLimits, CancellationToken)` in `src/Broiler.Media.Containers/Mp4DemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp4DemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/Mp4DemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp4SampleTables.ReadSamples(Mp4Box, List<Mp4Box>, Mp4Edit)` in `src/Broiler.Media.Containers/Mp4SampleTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.Mp4DemuxReader.Seek(DemuxTrackId, long, CancellationToken)` in `src/Broiler.Media.Containers/Mp4SeekIndex.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.OggDemuxReader.Complete(LogicalStream, ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/OggDemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.OggPageReader.ReadPageAsync(CancellationToken)` in `src/Broiler.Media.Containers/OggPageReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.RiffReader.OpenAsync(Stream, MediaLimits?, CancellationToken)` in `src/Broiler.Media.Containers/RiffReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.RiffReader.OpenRf64Async(ContainerStream, byte[], FourCc, CancellationToken)` in `src/Broiler.Media.Containers/RiffReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.StreamingMp4DemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/StreamingMp4DemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.VorbisPacketTiming.Parse(ReadOnlySpan<byte>, int, int, int, long, CancellationToken)` in `src/Broiler.Media.Containers/VorbisPacketTiming.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.WaveDemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/WaveDemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Containers.WaveDemuxReader.ReadFormatAsync(RiffReader, RiffChunk, CancellationToken)` in `src/Broiler.Media.Containers/WaveDemuxReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.IsBmp(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.BmpImageCodec` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.BmpImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.BmpImageCodec.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.BmpImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.BmpImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Decode(ReadOnlySpan<byte>, in CcittFaxOptions, long)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.SkipFill(BitReader, in CcittFaxOptions)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.DecodeOneDimensionalLine(BitReader, List<int>, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.DecodeTwoDimensionalLine(BitReader, List<int>, List<int>, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Transitions(List<int>, int, bool, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadRun(BitReader, bool, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadMode(BitReader, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadCode(BitReader, IReadOnlyDictionary<int, int>, int, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Paint(List<byte>, List<int>, int, int, bool)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.HasMore` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.TryReadBit(out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.AlignToByte()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.TryPeekEndOfLine()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.SkipEndOfLine()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.WhiteCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.BlackCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.ExtendedCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.ModeCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.Key(int, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.Build((int Code, int Length, int Run)[], (int Code, int Length, int Run)[])` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.BuildModes()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Compression.LzwDecoder` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Compression.LzwDecoder.Decode(ReadOnlySpan<byte>, int, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Compression.LzwDecoder.TryWrite(MemoryStream, long, int[], byte[], byte[], int, out byte, out bool)` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Compression.PackBitsDecoder` in `src/Broiler.Media.Image.Managed/Compression/PackBitsDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Compression.PackBitsDecoder.Decode(ReadOnlySpan<byte>, long)` in `src/Broiler.Media.Image.Managed/Compression/PackBitsDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.States` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.MqDecoder(ReadOnlyMemory<byte>)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.Decode(MqContexts, int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.Renormalize()` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.ByteIn()` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.ByteAt(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqContexts` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqContexts.MqContexts(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqContexts.State(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqContexts.Mps(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqStates` in `src/Broiler.Media.Image.Managed/Entropy/MqStates.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Entropy.MqStates.All` in `src/Broiler.Media.Image.Managed/Entropy/MqStates.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.IsGif(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Parse(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadImage(ReadOnlySpan<byte>, ref int, byte[]?, GraphicControl)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadGraphicControl(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadApplicationExtension(ReadOnlySpan<byte>, ref int, GifData)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Composite(GifData)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DrawFrame(byte[], int, GifFrame)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DecodeLzw(ReadOnlySpan<byte>, int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Deinterlace(byte[], int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadPalette(ReadOnlySpan<byte>, ref int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.SkipSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.SkipFixedExtensionAndSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadUInt16(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.BitReader` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.BitReader.Read(int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Gif.GifDecoder.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.GifImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.ImageDecodeParallelism` in `src/Broiler.Media.Image.Managed/ImageDecodeParallelism.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.ImageDecodeParallelism.For(int, int, int, Action<int, int>)` in `src/Broiler.Media.Image.Managed/ImageDecodeParallelism.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.Jbig2Bitmap(int, int, byte[])` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.Blank(int, int, byte)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.At(int, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.FileHeader` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.IsJbig2(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Decode(ReadOnlySpan<byte>, ReadOnlySpan<byte>, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Unsupported(List<Jbig2Segment>, List<Jbig2Segment>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Compose(ReadOnlyMemory<byte>, List<Jbig2Segment>, ReadOnlyMemory<byte>, List<Jbig2Segment>, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Size(ReadOnlySpan<byte>, List<Jbig2Segment>, (ReadOnlyMemory<byte> Buffer, List<Jbig2Segment> Segments)[])` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadDictionary(ReadOnlyMemory<byte>, in Jbig2Segment, Dictionary<uint, Jbig2Bitmap[]>, List<Jbig2Segment>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadTextRegion(ReadOnlyMemory<byte>, in Jbig2Segment, Dictionary<uint, Jbig2Bitmap[]>, List<Jbig2Segment>, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadRefinementRegion(ReadOnlyMemory<byte>, in Jbig2Segment, List<Jbig2Segment>, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadGenericRegion(ReadOnlyMemory<byte>, in Jbig2Segment, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Templates` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.AdaptiveOrder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Decode(ReadOnlyMemory<byte>, int, int, int, bool, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Decode(MqDecoder, MqContexts, int, int, int, bool, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Nominal(int, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.Decode(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2IntegerDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2IntegerDecoder.Decode(MqDecoder, out int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder.Jbig2SymbolIdDecoder(int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder.Decode(MqDecoder)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Limits` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Limits.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Coding0` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Reference0` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Coding1` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Reference1` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Decode(MqDecoder, MqContexts, int, int, int, bool, Jbig2Bitmap, int, int, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsStructural` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsGenericRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsSymbolDictionary` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsImmediateRefinementRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsRefinementRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsImmediateTextRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryRead(ReadOnlySpan<byte>, out List<Jbig2Segment>, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadRegionInfo(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2RegionInfo)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadRefinementRegion(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2RefinementRegion, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadGenericRegion(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2GenericRegion, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadPageSize(ReadOnlySpan<byte>, in Jbig2Segment, out int, out int, out byte)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.ReadUInt32(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Decode(ReadOnlyMemory<byte>, IReadOnlyList<Jbig2Bitmap>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Export(MqDecoder, Jbig2IntegerDecoder, IReadOnlyList<Jbig2Bitmap>, Jbig2Bitmap[], long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Jbig2SymbolRefinement` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Jbig2SymbolRefinement.Decode(MqDecoder, int, int, IReadOnlyList<Jbig2Bitmap>, Jbig2Bitmap[], int, out byte[]?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Decode(ReadOnlyMemory<byte>, IReadOnlyList<Jbig2Bitmap>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.CodeLength(int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Draw(Jbig2Bitmap, Jbig2Bitmap, long, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Jbig2TextRefinement` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Jbig2TextRefinement.TryApply(MqDecoder, ref Jbig2Bitmap, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.JpegBitReader(byte[], int, int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.ReadBit()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.ReadBits(int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.FillByte()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.SkipToRestart()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDct` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.M` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.BuildBasis()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.Inverse(double[])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.Inverse(double[], double[])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.Decode(ReadOnlySpan<byte>, JpegColorTransform, MediaLimits?)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.Reconstruct(Component[], int[][])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadQuantTables(ReadOnlySpan<byte>, int[][])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadFrameHeader(ReadOnlySpan<byte>, out int, out int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadScanHeader(ReadOnlySpan<byte>, Component[], bool, out int, out int, out int, out int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegHuffmanTable.Build(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegHuffmanTable.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegOptimalHuffman.Generate(ReadOnlySpan<int>)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegOptimalHuffman.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpeg.JpegTables.BuildQuantTable(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegTables.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpx.JpxBlockDecoder.Decode(ReadOnlyMemory<byte>, int, int, int, int, int, JpxSubband)` in `src/Broiler.Media.Image.Managed/Jpx/JpxBlockDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.ReadSiz(ReadOnlySpan<byte>, Image)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.Reconstruct(Image, ReadOnlySpan<byte>, long)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.Concatenate(ReadOnlySpan<byte>, List<JpxBlockContribution>)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Png.PngDecoder.DecodeImageData(MemoryStream, in ImageContext, int)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Png.PngDecoder.DecodeAdam7(MemoryStream, byte[], ImageContext, int, int)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Png.PngDecoder.AsciiType(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Png.PngEncoder.WriteChunk(Stream, string, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Png/PngEncoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.SvgImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/SvgImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodeLzw(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodePackBits(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpDecoder.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpEncoder.WriteRiff(IReadOnlyList<RiffChunk>)` in `src/Broiler.Media.Image.Managed/Webp/WebpEncoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpEncoder.WriteChunk(Stream, string, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpEncoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpHuffmanCode.Read(ref WebpBitReader, int)` in `src/Broiler.Media.Image.Managed/Webp/WebpHuffmanCode.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpLossless.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpLossless.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpLossless.DecodeImageData(ref WebpBitReader, int, int, bool)` in `src/Broiler.Media.Image.Managed/Webp/WebpLossless.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.DecodeWindows(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.TryConvertAndCopy(WicNative.IWICFormatConverter, WicNative.IWICBitmapFrameDecode, Guid, Guid, bool)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CopyPixels(WicNative.IWICFormatConverter, int, byte[])` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=Critical, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.WrapVp8Payload(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.InitializeComForCurrentThread()` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CreateFactory()` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CreateComStream(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=Critical, human line PENDING
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.Release(object?)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.ImageCodec.InspectAsync(MediaInput, CancellationToken)` in `src/Broiler.Media.Image/ImageCodec.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.ImageSampleConverter.UnpackToRgba(ReadOnlySpan<byte>, int, int, int, SampleColorSpace, byte[]?, double[]?)` in `src/Broiler.Media.Image/ImageSampleConverter.cs` - Security=High, human line PENDING
- `Broiler.Media.Image.SvgViewBox.TryParse(ReadOnlySpan<char>, out RectangleF)` in `src/Broiler.Media.Image/SvgViewBox.cs` - Security=High, human line PENDING
- `Broiler.Media.Video.MediaFoundation.MediaFoundationPlatformScope.MediaFoundationPlatformScope()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationLifetime.cs` - Security=High, human line PENDING
- `Broiler.Media.Video.MediaFoundation.MediaFoundationPlatformScope.Dispose()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationLifetime.cs` - Security=High, human line PENDING
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Create(nint?, VideoSessionOptions)` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, human line PENDING
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Shutdown()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, human line PENDING
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Dispose()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, human line PENDING
- `Broiler.Media.MediaInput.ReadProbePrefixAsync(int, CancellationToken)` in `src/Broiler.Media/MediaInput.cs` - Security=High, human line PENDING

## Falsification criteria

| Metric | Value |
|---|---:|
| Units carrying a criterion | 250 |
| Units required to carry one | 250 |
| Required and missing | 0 |

A `// Hairs-Falsified-If:` line states, at the declaration, the observation that would make
the unit wrong. `Security=High` says a unit is risky, which is a set and not a test; the
criterion is the test. It is required where `Security` is `High` or `Critical` and written
nowhere else: `dotnet tool run hairs -- assurance check --root .` names every unit that owes one and carries none, and
every unit below `High` that carries one.

The line is a comment, so it is outside every fingerprint by construction: rewording a
criterion moves no recorded value here, in a file header or in
`hairs.manifest.json`, and invalidates nothing. That is the intended reading - a
criterion is an instruction to whoever reads the unit, not part of what a review is bound to.

## Exemption

Exemption is decided by one predicate in `CSharpAssuranceScanner`, not per unit, so
that the rule is reviewable in one place rather than in several hundred.

| Case | Units |
|---|---:|
| TrivialPropertyOrAccessor | 266 |
| ParameterAssigningConstructor | 13 |
| TrivialExpressionBodiedMember | 11 |
| CompilerSuppliedRecordOrEnumMember | 18 |
| DelegatingOverrideOrOperator | 3 |
| InsideAssemblyMarker | 0 |
| FieldDeclaringStorage | 376 |
| EnumMemberOfADeclaredVocabulary | 140 |
| NamedValue | 193 |
| DeclaredInSource | 0 |

`NamedValue` is this component's choice (`"namedValues": "watched"`): a `const`
field, an enum declaration and a `static readonly` `Guid`, `IntPtr`, `UIntPtr`, `nint` or `nuint`
stated by literals alone is a value with a name and carries no decision to assess, so it
carries no annotation. It is still a unit with an entry in `hairs.manifest.json`, so a
change to its value moves a fingerprint the check compares.

## Per-unit exemptions

| Metric | Value |
|---|---:|
| Per-unit exemptions | 0 |

A per-unit `EXEMPT=<reason>` line exempts one unit by a reason a human wrote, for what the
predicate cannot see. Nothing mechanical checks that the reason is true, that it describes
the unit it sits on, or that it says anything at all, so every use is counted and named
here.

No unit in this component states a per-unit exemption.

## Files not covered

No file under a covered project's directory, and no file a covered project compiles in
through a `<Compile Include>` it states, is left out of the record.

## Change detection

`hairs.manifest.json` lists **every** code unit in the 10 covered assemblies -
2516 of them, exempt and relevant alike - with the fingerprint of its declaration.
This manifest is a change-detection record, not a review. A unit listed there is watched, not reviewed:
the entry records what the declaration's tokens hashed to when the generator last ran, and
nothing else. What the manifest adds is that a unit the exemption predicate treats as
trivial is no longer invisible: a semantic change to one moves a value in a generated file
the check compares byte for byte. `dotnet tool run hairs -- assurance check --root .` holds the manifest to the tree.

Beside the units it lists **every covered file** - 180 of them - with a
fingerprint over the complete token stream of its compilation unit. A unit entry exists only
for a declaration kind the scanner enumerates, and an enumeration is a whitelist: an
`[assembly: ...]` attribute is a member of nothing and can be in no unit at all.
Nothing in a covered file can change without something moving here, whatever kind of declaration it is. Comments are outside the stream, because a token's
text is its own characters, so the generated header above and the annotation lines below move
no file fingerprint - which is what lets one generation be a fixed point.

## Verification

The generator and the check are one computation: `dotnet tool run hairs -- assurance check --root .` works out what the
generator would write and compares it with the tree byte for byte, so a record edited by
hand, or left behind by code that moved, is reported rather than trusted.

| Mode | Command | Effect |
|---|---|---|
| Generate | `dotnet tool run hairs -- assurance generate --root .` | Fills every `Fingerprint=TBF`, refreshes a decision the code has outrun into `STALE; Previous=...`, rewrites the generated headers, `HUMAN_REVIEW.md`, `hairs.manifest.json` and this file. |
| Check | `dotnet tool run hairs -- assurance check --root .` | Reports every generated artefact that is not byte-identical to what the generator would produce, every relevant unit with no annotation, every annotation this system cannot read, every fingerprint out of date and every unit at the top of the security vocabulary without a criterion, or below it with one. |
| Release | `dotnet tool run hairs -- assurance check --root . --release` | The check, and additionally every relevant unit left in a state that blocks a release. |

The fingerprint is six hex characters - 24 bits - of SHA-256 over the declaration's token
texts, joined by single spaces. Trivia is excluded because a token's text is its own
characters and never the comments or whitespace around it, so `dotnet format` moves no
fingerprint and an annotation is never part of what it describes. The value answers whether a
unit changed since it was reviewed. It is not a collision-free identifier across units and it
is not a cryptographic commitment.
