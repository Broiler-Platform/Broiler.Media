# Human Review: Broiler.Media

GENERATED - DO NOT EDIT MANUALLY. Regenerate with
`dotnet tool run hairs -- assurance generate --root .`, which rewrites this file,
`CODE-ASSURANCE.md`, `hairs.manifest.json` and every generated source header from the
product tree.

> **Status: PENDING.** Human-reviewed: 0 of 1496 relevant units. `dotnet tool run hairs -- assurance check --root . --release`
> fails while any relevant unit is without a decision bound to its current fingerprint.

## 1. How To Use This File

Read it; do not edit it. A decision about a code unit is the `// Hairs-Human:` line on that
unit's declaration, and every table below is read out of those lines. There is nothing here
to fill in and nothing here to leave blank.

## 2. How A Review Is Recorded

In one place: the `// Hairs-Human:` line of the assurance annotation that sits on the
declaration being read. Nothing in this file is edited by hand, no second document carries a
per-item checklist, and no list of permitted aliases exists to be added to.

```csharp
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=2; Fingerprint=4A3BFD
// Hairs-Falsified-If: a negative value reaches the running total
// Hairs-Human:        PENDING
```

The last line has four shapes. A human writes three of them; the generator writes the fourth
and may never invent an alias, which the check asserts in both directions.

| Line | Meaning |
|---|---|
| `PENDING` | Nobody has recorded a decision for this unit. The generator leaves it exactly as it stands. |
| `<alias>` | A human states their own alias and leaves the machine field to the generator, which fills it with the declaration's fingerprint at the next run. |
| `<alias>; Fingerprint=<six hex>` | A decision bound to one exact version of one declaration. |
| `STALE; Previous=<alias>@<fingerprint>` | Written by the generator when the code moved after a decision. Only a human clears it, by stating their alias again. |

A human may state their own `IP=`, `Security=`, `Resources=`, `CS=` and `CL=` assessment beside their alias,
which is how a reader disagrees with the machine assessment on the line above: an assessment is
a comment and moves no fingerprint, so there is nowhere else to say it.

**No branch, commit or tag is recorded in this file.** Each decision names the fingerprint of
the declaration it was made against, and the state machine compares that value with the
declaration as it now stands. A commit says a tree moved; a fingerprint says whether this unit
did, which is the narrower and the more useful of the two.

## 3. Summary

| Metric | Value |
|---|---:|
| Files scanned | 180 |
| Code units | 2516 |
| Relevant | 1496 |
| Exempt | 1020 |
| Assessed | 1496 of 1496 (100%) |
| Human reviewed | 0 of 1496 (0%) |
| Unverified | 1496 |
| Aliases naming a decision | 0 |

## 4. Review States

One row per state of the machine that reads the two lines. The states are computed from the
annotations and the current fingerprints; nothing stores them.

| State | Units |
|---|---:|
| NEW | 0 |
| AI_ASSESSED | 0 |
| HUMAN_PENDING | 1496 |
| HUMAN_APPROVED_PENDING_FINGERPRINT | 0 |
| VERIFIED | 0 |
| STALE | 0 |
| EXEMPT | 1020 |

## 5. Aliases In The Tree

No alias appears on a human line anywhere in the product tree. Nobody has recorded a
decision about any unit of this component.

## 6. Coverage By File

One row per covered file, carrying that file's generated header. `Unverified` counts the
relevant units in a state that blocks a release.

| File | Units | Relevant | Exempt | Unverified | IP risk | Security risk | Criteria |
|---|---:|---:|---:|---:|---|---|---:|
| `src/Broiler.Media.Audio.Managed/FlacAudioCodec.cs` | 26 | 20 | 6 | 20 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/ManagedAudioCodecs.cs` | 2 | 2 | 0 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3AudioCodec.cs` | 30 | 24 | 6 | 24 | Low | Medium | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3BitReader.cs` | 7 | 4 | 3 | 4 | Low | Low | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3Huffman.cs` | 9 | 9 | 0 | 9 | Low | Medium | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3HybridSynthesis.cs` | 24 | 18 | 6 | 18 | Low | Medium | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` | 21 | 10 | 11 | 10 | Low | High | 3/3 |
| `src/Broiler.Media.Audio.Managed/Mp3PcmDecoder.cs` | 11 | 6 | 5 | 6 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/Mp3PcmOutput.cs` | 10 | 6 | 4 | 6 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/Mp3PolyphaseSynthesis.cs` | 14 | 8 | 6 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/Mp3ScalefactorBands.cs` | 4 | 4 | 0 | 4 | Low | Medium | 0/0 |
| `src/Broiler.Media.Audio.Managed/Mp3ScalefactorDecoder.cs` | 13 | 7 | 6 | 7 | Low | High | 2/2 |
| `src/Broiler.Media.Audio.Managed/Mp3SideInformation.cs` | 24 | 12 | 12 | 12 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/Mp3Stereo.cs` | 6 | 5 | 1 | 5 | Low | High | 1/1 |
| `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` | 43 | 31 | 12 | 31 | Low | High | 6/6 |
| `src/Broiler.Media.Audio/AudioBuffer.cs` | 12 | 5 | 7 | 5 | Low | High | 3/3 |
| `src/Broiler.Media.Audio/AudioCodec.cs` | 5 | 5 | 0 | 5 | Low | High | 3/3 |
| `src/Broiler.Media.Audio/AudioDecodeOptions.cs` | 6 | 2 | 4 | 2 | Low | High | 2/2 |
| `src/Broiler.Media.Audio/AudioSampleFormat.cs` | 6 | 0 | 6 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Audio/AudioStreamInfo.cs` | 10 | 2 | 8 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media.Audio/IAudioOutput.cs` | 2 | 2 | 0 | 2 | None | High | 2/2 |
| `src/Broiler.Media.Audio/IAudioPacketDecoder.cs` | 4 | 3 | 1 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media.Containers/ContainerStream.cs` | 14 | 10 | 4 | 10 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/DemuxLimits.cs` | 8 | 2 | 6 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/DemuxReader.cs` | 14 | 10 | 4 | 10 | Low | Low | 0/0 |
| `src/Broiler.Media.Containers/EbmlElementHeader.cs` | 4 | 4 | 0 | 4 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/FlacDemuxReader.cs` | 20 | 8 | 12 | 8 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/FlacFrameParser.cs` | 25 | 23 | 2 | 23 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/FlacMetadataReader.cs` | 15 | 8 | 7 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/FlacStreamMetadata.cs` | 10 | 10 | 0 | 10 | Low | High | 2/2 |
| `src/Broiler.Media.Containers/FourCc.cs` | 3 | 3 | 0 | 3 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/IndexedMatroskaReader.cs` | 16 | 10 | 6 | 10 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/IsoBmffReader.cs` | 17 | 12 | 5 | 12 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/MatroskaBlock.cs` | 9 | 9 | 0 | 9 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/MatroskaDemuxReader.cs` | 27 | 12 | 15 | 12 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/MatroskaEbmlReader.cs` | 15 | 12 | 3 | 12 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/MatroskaMetadata.cs` | 25 | 22 | 3 | 22 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/MatroskaMuxWriter.cs` | 59 | 34 | 25 | 34 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/MediaBoxLayout.cs` | 2 | 2 | 0 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Containers/MediaContainerProbe.cs` | 20 | 6 | 14 | 6 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/MediaDemuxer.cs` | 17 | 8 | 9 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp3/Mp3DemuxReader.cs` | 8 | 4 | 4 | 4 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/Mp3/Mp3FrameHeader.cs` | 39 | 22 | 17 | 22 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp3/Mp3FrameProbe.cs` | 8 | 6 | 2 | 6 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp3/Mp3FrameReader.cs` | 32 | 19 | 13 | 19 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp3/Mp3Id3Tag.cs` | 9 | 7 | 2 | 7 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/Mp3/Mp3Inspection.cs` | 8 | 8 | 0 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp3/Mp3Metadata.cs` | 10 | 7 | 3 | 7 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/Mp4DemuxReader.cs` | 14 | 10 | 4 | 10 | Low | High | 2/2 |
| `src/Broiler.Media.Containers/Mp4FragmentTables.cs` | 10 | 10 | 0 | 10 | Low | Low | 0/0 |
| `src/Broiler.Media.Containers/Mp4SampleTables.cs` | 45 | 40 | 5 | 40 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/Mp4SeekIndex.cs` | 12 | 11 | 1 | 11 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/MuxWriter.cs` | 29 | 8 | 21 | 8 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/OggDemuxReader.cs` | 51 | 23 | 28 | 23 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/OggPageReader.cs` | 25 | 8 | 17 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/OpusPacketTiming.cs` | 2 | 2 | 0 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media.Containers/RiffChunkLayout.cs` | 2 | 2 | 0 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Containers/RiffReader.cs` | 20 | 10 | 10 | 10 | Low | High | 2/2 |
| `src/Broiler.Media.Containers/StreamingMp4DemuxReader.cs` | 16 | 6 | 10 | 6 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/VorbisPacketTiming.cs` | 18 | 14 | 4 | 14 | Low | High | 1/1 |
| `src/Broiler.Media.Containers/WaveDemuxReader.cs` | 18 | 13 | 5 | 13 | Low | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` | 4 | 4 | 0 | 4 | Low | High | 4/4 |
| `src/Broiler.Media.Image.Managed/Bmp/BmpEncoder.cs` | 5 | 2 | 3 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` | 9 | 8 | 1 | 8 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` | 30 | 19 | 11 | 19 | Low | High | 16/16 |
| `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` | 28 | 8 | 20 | 8 | High | High | 8/8 |
| `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` | 14 | 4 | 10 | 4 | Low | High | 3/3 |
| `src/Broiler.Media.Image.Managed/Compression/PackBitsDecoder.cs` | 7 | 3 | 4 | 3 | Low | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Crc32.cs` | 5 | 5 | 0 | 5 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` | 18 | 11 | 7 | 11 | Low | High | 11/11 |
| `src/Broiler.Media.Image.Managed/Entropy/MqStates.cs` | 2 | 2 | 0 | 2 | High | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` | 51 | 28 | 23 | 28 | Low | High | 20/20 |
| `src/Broiler.Media.Image.Managed/Gif/GifEncoder.cs` | 33 | 23 | 10 | 23 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/GifImageCodec.cs` | 11 | 10 | 1 | 10 | Low | High | 6/6 |
| `src/Broiler.Media.Image.Managed/ImageDecodeParallelism.cs` | 6 | 4 | 2 | 4 | Low | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` | 12 | 4 | 8 | 4 | Low | High | 4/4 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` | 23 | 21 | 2 | 21 | Low | High | 11/11 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` | 9 | 8 | 1 | 8 | High | High | 6/6 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` | 8 | 6 | 2 | 6 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` | 13 | 5 | 8 | 5 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Limits.cs` | 5 | 1 | 4 | 1 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` | 11 | 10 | 1 | 10 | High | High | 6/6 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` | 27 | 20 | 7 | 20 | Low | High | 15/15 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` | 13 | 8 | 5 | 8 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` | 17 | 9 | 8 | 9 | Low | High | 6/6 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` | 12 | 6 | 6 | 6 | Low | High | 6/6 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegBitWriter.cs` | 7 | 5 | 2 | 5 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegColorTransform.cs` | 3 | 0 | 3 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` | 7 | 6 | 1 | 6 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` | 35 | 20 | 15 | 20 | Low | High | 5/5 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegEncoder.cs` | 13 | 13 | 0 | 13 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegFrameInfo.cs` | 3 | 3 | 0 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegHuffmanTable.cs` | 12 | 5 | 7 | 5 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegOptimalHuffman.cs` | 3 | 3 | 0 | 3 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Jpeg/JpegTables.cs` | 27 | 16 | 11 | 16 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/JpegImageCodec.cs` | 10 | 9 | 1 | 9 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxBlockDecoder.cs` | 25 | 14 | 11 | 14 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxCodestreamHeader.cs` | 17 | 10 | 7 | 10 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxImageCodec.cs` | 8 | 6 | 2 | 6 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` | 60 | 25 | 35 | 25 | Low | High | 3/3 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxPackets.cs` | 34 | 11 | 23 | 11 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Jpx/JpxWavelet.cs` | 14 | 9 | 5 | 9 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/ManagedImageCodecs.cs` | 3 | 3 | 0 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` | 69 | 39 | 30 | 39 | Low | High | 3/3 |
| `src/Broiler.Media.Image.Managed/Png/PngEncoder.cs` | 11 | 11 | 0 | 11 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/PngImageCodec.cs` | 11 | 10 | 1 | 10 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/SvgImageCodec.cs` | 11 | 9 | 2 | 9 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` | 19 | 13 | 6 | 13 | Low | High | 3/3 |
| `src/Broiler.Media.Image.Managed/Webp/WebpBitReader.cs` | 5 | 2 | 3 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Image.Managed/Webp/WebpBitWriter.cs` | 6 | 3 | 3 | 3 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image.Managed/Webp/WebpDecoder.cs` | 27 | 17 | 10 | 17 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Webp/WebpEncoder.cs` | 15 | 13 | 2 | 13 | Low | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Webp/WebpHuffmanCode.cs` | 9 | 5 | 4 | 5 | Low | High | 1/1 |
| `src/Broiler.Media.Image.Managed/Webp/WebpLossless.cs` | 51 | 39 | 12 | 39 | Low | High | 2/2 |
| `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` | 14 | 14 | 0 | 14 | Low | Critical | 8/8 |
| `src/Broiler.Media.Image.Managed/WebpImageCodec.cs` | 11 | 10 | 1 | 10 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image/EncodedInputReader.cs` | 6 | 6 | 0 | 6 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image/IImageOutput.cs` | 2 | 2 | 0 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageAlphaMode.cs` | 4 | 0 | 4 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Image/ImageAnimationClock.cs` | 12 | 9 | 3 | 9 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageBuffer.cs` | 11 | 4 | 7 | 4 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageCodec.cs` | 9 | 8 | 1 | 8 | Low | High | 1/1 |
| `src/Broiler.Media.Image/ImageCodecCatalogExtensions.cs` | 3 | 3 | 0 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageDecodeOptions.cs` | 3 | 1 | 2 | 1 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageEncodeFormat.cs` | 6 | 0 | 6 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Image/ImageEncodeOptions.cs` | 4 | 2 | 2 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageFormats.cs` | 5 | 5 | 0 | 5 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image/ImageFrame.cs` | 13 | 7 | 6 | 7 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImageInfo.cs` | 10 | 4 | 6 | 4 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/ImagePixelFormat.cs` | 2 | 0 | 2 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Image/ImagePredictors.cs` | 10 | 7 | 3 | 7 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image/ImageSampleConverter.cs` | 8 | 4 | 4 | 4 | Low | High | 1/1 |
| `src/Broiler.Media.Image/ImageSequence.cs` | 11 | 7 | 4 | 7 | Low | Low | 0/0 |
| `src/Broiler.Media.Image/SvgImageFormat.cs` | 7 | 6 | 1 | 6 | Low | Medium | 0/0 |
| `src/Broiler.Media.Image/SvgViewBox.cs` | 5 | 5 | 0 | 5 | Low | High | 1/1 |
| `src/Broiler.Media.Video.MediaFoundation/IMediaFoundationMediaEngine.cs` | 11 | 10 | 1 | 10 | Low | Low | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationCallbackQueue.cs` | 16 | 9 | 7 | 9 | Low | Low | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationEngineThread.cs` | 24 | 17 | 7 | 17 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationLifetime.cs` | 12 | 9 | 3 | 9 | Low | High | 2/2 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` | 27 | 21 | 6 | 21 | Low | High | 3/3 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngineEvent.cs` | 1 | 1 | 0 | 1 | Low | Low | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngineEventKind.cs` | 18 | 0 | 18 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationVideoCodec.cs` | 11 | 9 | 2 | 9 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationVideoCodecs.cs` | 2 | 2 | 0 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/MediaFoundationVideoSession.cs` | 34 | 23 | 11 | 23 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video.MediaFoundation/NativeImports.cs` | 0 | 0 | 0 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Video.Windows/HwndVideoTargetChangeKind.cs` | 4 | 0 | 4 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Video.Windows/HwndVideoTargetChangedEventArgs.cs` | 6 | 2 | 4 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media.Video.Windows/IHwndVideoOutput.cs` | 8 | 3 | 5 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media.Video/IVideoOutput.cs` | 2 | 1 | 1 | 1 | Low | Low | 0/0 |
| `src/Broiler.Media.Video/IVideoSession.cs` | 9 | 6 | 3 | 6 | Low | Low | 0/0 |
| `src/Broiler.Media.Video/VideoCodec.cs` | 4 | 4 | 0 | 4 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video/VideoDecodeOptions.cs` | 2 | 1 | 1 | 1 | Low | Low | 0/0 |
| `src/Broiler.Media.Video/VideoSessionEvent.cs` | 6 | 2 | 4 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video/VideoSessionEventKind.cs` | 11 | 0 | 11 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Video/VideoSessionOptions.cs` | 3 | 1 | 2 | 1 | Low | Medium | 0/0 |
| `src/Broiler.Media.Video/VideoSessionState.cs` | 9 | 0 | 9 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media.Video/VideoStreamInfo.cs` | 9 | 2 | 7 | 2 | Low | Medium | 0/0 |
| `src/Broiler.Media/IMediaOutput.cs` | 3 | 3 | 0 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaCodec.cs` | 6 | 3 | 3 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaCodecCapabilities.cs` | 7 | 0 | 7 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media/MediaCodecCatalog.cs` | 9 | 7 | 2 | 7 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaCodecDescriptor.cs` | 7 | 2 | 5 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaCodecId.cs` | 4 | 3 | 1 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaCodecMatch.cs` | 4 | 2 | 2 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaError.cs` | 6 | 2 | 4 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaErrorCode.cs` | 8 | 0 | 8 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media/MediaException.cs` | 4 | 3 | 1 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaFormatDescriptor.cs` | 7 | 3 | 4 | 3 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaInput.cs` | 12 | 6 | 6 | 6 | Low | High | 1/1 |
| `src/Broiler.Media/MediaKind.cs` | 4 | 0 | 4 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media/MediaLimits.cs` | 31 | 2 | 29 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaPrefixReplayStream.cs` | 26 | 13 | 13 | 13 | Low | Medium | 0/0 |
| `src/Broiler.Media/MediaProbeConfidence.cs` | 6 | 0 | 6 | 0 | not assessed | not assessed | 0/0 |
| `src/Broiler.Media/MediaProbeOptions.cs` | 4 | 2 | 2 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaProbeRequest.cs` | 4 | 1 | 3 | 1 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaProbeResult.cs` | 11 | 5 | 6 | 5 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaSourceHints.cs` | 7 | 2 | 5 | 2 | Low | Low | 0/0 |
| `src/Broiler.Media/MediaTrackCodecMatch.cs` | 13 | 7 | 6 | 7 | Low | Low | 0/0 |
| `src/Broiler.Media/Metadata/XmpMetadata.cs` | 75 | 35 | 40 | 35 | Low | Medium | 0/0 |

## 7. Decisions Recorded

No unit in this component carries a decision on its human line. Every one of them reads
`PENDING`.

## 8. Decisions The Code Has Outrun

No unit carries a decision that the code has since moved past.

## 9. Where A Decision Is Required First

The units at the top of the security vocabulary, with the observation that would show each
one wrong and the human line it carries. The set is read from the assessments rather than
written out, so a unit that becomes `High` joins it at the next generation.

- `Broiler.Media.Audio.Managed.FlacAudioCodec.FlacPacketDecoder.DecodeFrameAsync(ReadOnlyMemory<byte>, long, IAudioOutput, CancellationToken, int?)` in `src/Broiler.Media.Audio.Managed/FlacAudioCodec.cs` - Security=High, Spec=none cited, `D876C2`, PENDING
  - Falsified if: malformed or truncated input to DecodeFrameAsync(ReadOnlyMemory<byte>, long, IAudioOutput, CancellationToken, int?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, Spec=ISO/IEC-11172-3, `17F51A`, PENDING
  - Falsified if: a granule consumes bits belonging to a subsequent granule or a bad frame is committed to the reservoir
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder.DecodeGranules(Mp3Frame, Mp3SideInformation, ReadOnlySpan<byte>)` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, Spec=none cited, `2157E2`, PENDING
  - Falsified if: malformed or truncated input to DecodeGranules(Mp3Frame, Mp3SideInformation, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3MainDataDecoder.DecodeCoefficients(ref Mp3BitReader, Mp3GranuleInfo)` in `src/Broiler.Media.Audio.Managed/Mp3MainDataDecoder.cs` - Security=High, Spec=none cited, `BB37EA`, PENDING
  - Falsified if: malformed or truncated input to DecodeCoefficients(ref Mp3BitReader, Mp3GranuleInfo) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3PcmDecoder.Decode(Mp3Frame)` in `src/Broiler.Media.Audio.Managed/Mp3PcmDecoder.cs` - Security=High, Spec=none cited, `6A8DCB`, PENDING
  - Falsified if: malformed or truncated input to Decode(Mp3Frame) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3PcmOutput.ConvertSamples(ReadOnlySpan<float>, AudioSampleFormat)` in `src/Broiler.Media.Audio.Managed/Mp3PcmOutput.cs` - Security=High, Spec=none cited, `928B36`, PENDING
  - Falsified if: malformed or truncated input to ConvertSamples(ReadOnlySpan<float>, AudioSampleFormat) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3PolyphaseSynthesis.Synthesize(ReadOnlySpan<double>, Span<float>, int)` in `src/Broiler.Media.Audio.Managed/Mp3PolyphaseSynthesis.cs` - Security=High, Spec=none cited, `416808`, PENDING
  - Falsified if: malformed or truncated input to Synthesize(ReadOnlySpan<double>, Span<float>, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3ScalefactorDecoder.Read(ref Mp3BitReader, Mp3FrameHeader, Mp3GranuleInfo, int, int, Mp3Scalefactors?, long)` in `src/Broiler.Media.Audio.Managed/Mp3ScalefactorDecoder.cs` - Security=High, Spec=none cited, `4122C0`, PENDING
  - Falsified if: malformed or truncated input to Read(ref Mp3BitReader, Mp3FrameHeader, Mp3GranuleInfo, int, int, Mp3Scalefactors?, long) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3ScalefactorDecoder.ReadLsf(ref Mp3BitReader, Mp3GranuleInfo, byte[], byte[]?)` in `src/Broiler.Media.Audio.Managed/Mp3ScalefactorDecoder.cs` - Security=High, Spec=none cited, `50A7F4`, PENDING
  - Falsified if: malformed or truncated input to ReadLsf(ref Mp3BitReader, Mp3GranuleInfo, byte[], byte[]?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.Mp3SideInformation.Parse(Mp3Frame)` in `src/Broiler.Media.Audio.Managed/Mp3SideInformation.cs` - Security=High, Spec=ISO/IEC-11172-3,ISO/IEC-13818-3, `60B95E`, PENDING
  - Falsified if: a bad protection word, reserved Huffman selector or impossible spectral pair count yields usable side information
- `Broiler.Media.Audio.Managed.Mp3Stereo.Reconstruct(Mp3FrameHeader, Mp3SpectralGranule, Span<double>, Span<double>)` in `src/Broiler.Media.Audio.Managed/Mp3Stereo.cs` - Security=High, Spec=none cited, `E7593D`, PENDING
  - Falsified if: malformed or truncated input to Reconstruct(Mp3FrameHeader, Mp3SpectralGranule, Span<double>, Span<double>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Audio.Managed.WaveAudioCodec` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `441847`, PENDING
  - Falsified if: a RIFF/WAVE stream whose data chunk holds more samples than MaxDecodedSamples is decoded into audio buffers instead of failing with LimitExceeded
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `2C2420`, PENDING
  - Falsified if: a prefix shorter than 12 bytes, or one with RIFF at offset 0 but not WAVE at offset 8, is reported as a certain WAVE match
- `Broiler.Media.Audio.Managed.WaveAudioCodec.GetInfoAsync(MediaInput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `31D0A4`, PENDING
  - Falsified if: a stream with no data chunk, or with a data chunk ahead of its fmt chunk, returns an AudioStreamInfo instead of throwing MediaException with InvalidData
- `Broiler.Media.Audio.Managed.WaveAudioCodec.DecodeAsync(MediaInput, IAudioOutput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `FFA33F`, PENDING
  - Falsified if: a malformed or truncated WAVE stream makes this throw something other than MediaException, or return, without FailAsync having been called on the output
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ConvertSamples(ReadOnlySpan<byte>, WaveFormat, AudioSampleFormat, int)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `723405`, PENDING
  - Falsified if: a converted sample is written at an offset other than its sample index times the output sample size, so channels come out of interleave order
- `Broiler.Media.Audio.Managed.WaveAudioCodec.ReadPcmSample(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Audio.Managed/WaveAudioCodec.cs` - Security=High, Spec=none cited, `37185D`, PENDING
  - Falsified if: the unsigned 8-bit byte 0x00 is read as anything other than -128, or a 16, 24 or 32-bit sample is read in big-endian byte order
- `Broiler.Media.Audio.AudioBuffer` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, Spec=none cited, `8E8B42`, PENDING
  - Falsified if: a samples buffer shorter than frameCount times channels times the bytes per sample of its format is accepted
- `Broiler.Media.Audio.AudioBuffer.AudioBuffer(ReadOnlyMemory<byte>, AudioSampleFormat, int, int, int, TimeSpan, TimeSpan)` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, Spec=ADR-0002, `DAD9B4`, PENDING
  - Falsified if: a samples buffer shorter than frameCount times channels times the bytes per sample of its format is accepted
- `Broiler.Media.Audio.AudioBuffer.BytesPerSample(AudioSampleFormat)` in `src/Broiler.Media.Audio/AudioBuffer.cs` - Security=High, Spec=none cited, `B01F9E`, PENDING
  - Falsified if: Float32Interleaved or PcmS32Interleaved maps to a size other than 4, so decode output and the AudioBuffer length check are sized too small
- `Broiler.Media.Audio.AudioCodec` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, Spec=ADR-0002, `7D22AC`, PENDING
  - Falsified if: an implementation writes buffers totalling more samples than options.Limits.MaxDecodedSamples to the output instead of failing with LimitExceeded
- `Broiler.Media.Audio.AudioCodec.GetInfoAsync(MediaInput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, Spec=none cited, `E7532E`, PENDING
  - Falsified if: an implementation handed a truncated or malformed stream returns stream info instead of throwing MediaException
- `Broiler.Media.Audio.AudioCodec.DecodeAsync(MediaInput, IAudioOutput, AudioDecodeOptions?, CancellationToken)` in `src/Broiler.Media.Audio/AudioCodec.cs` - Security=High, Spec=none cited, `6D535F`, PENDING
  - Falsified if: an implementation writes buffers totalling more samples than options.Limits.MaxDecodedSamples to the output instead of failing with LimitExceeded
- `Broiler.Media.Audio.AudioDecodeOptions` in `src/Broiler.Media.Audio/AudioDecodeOptions.cs` - Security=High, Spec=ADR-0002, `F05F0C`, PENDING
  - Falsified if: options built with limits left null decode under no MediaLimits instead of MediaLimits.Default
- `Broiler.Media.Audio.AudioDecodeOptions.AudioDecodeOptions(AudioSampleFormat, int, MediaLimits?)` in `src/Broiler.Media.Audio/AudioDecodeOptions.cs` - Security=High, Spec=ADR-0002, `D0D6C3`, PENDING
  - Falsified if: a maxFramesPerBuffer of 0 or less is accepted, or limits left null leave Limits null instead of MediaLimits.Default
- `Broiler.Media.Audio.IAudioOutput` in `src/Broiler.Media.Audio/IAudioOutput.cs` - Security=High, Spec=ADR-0002, `53DBA6`, PENDING
  - Falsified if: an implementation accepts WriteAsync after CompleteAsync or FailAsync and plays the late buffer
- `Broiler.Media.Audio.IAudioOutput.WriteAsync(AudioBuffer, CancellationToken)` in `src/Broiler.Media.Audio/IAudioOutput.cs` - Security=High, Spec=none cited, `3F4471`, PENDING
  - Falsified if: an implementation reads more than FrameCount times BytesPerFrame bytes of Samples when handing a buffer to a native device
- `Broiler.Media.Containers.ContainerStream.ReadUpToAsync(Memory<byte>, CancellationToken)` in `src/Broiler.Media.Containers/ContainerStream.cs` - Security=High, Spec=none cited, `8034B9`, PENDING
  - Falsified if: malformed or truncated input to ReadUpToAsync(Memory<byte>, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.FlacFrameParser.ReadSubframe(ref FrameBits, int, int, long[]?)` in `src/Broiler.Media.Containers/FlacFrameParser.cs` - Security=High, Spec=none cited, `595AC4`, PENDING
  - Falsified if: malformed or truncated input to ReadSubframe(ref FrameBits, int, int, long[]?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.FlacMetadataReader.OpenAsync(Stream, MediaLimits?, CancellationToken)` in `src/Broiler.Media.Containers/FlacMetadataReader.cs` - Security=High, Spec=none cited, `669683`, PENDING
  - Falsified if: malformed or truncated input to OpenAsync(Stream, MediaLimits?, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.FlacStreamMetadata.ReadAsync(FlacMetadataReader, DemuxLimits, CancellationToken)` in `src/Broiler.Media.Containers/FlacStreamMetadata.cs` - Security=High, Spec=none cited, `291EE6`, PENDING
  - Falsified if: malformed or truncated input to ReadAsync(FlacMetadataReader, DemuxLimits, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.FlacStreamMetadata.ParseComments(ReadOnlySpan<byte>, int, long, CancellationToken)` in `src/Broiler.Media.Containers/FlacStreamMetadata.cs` - Security=High, Spec=none cited, `B76B0D`, PENDING
  - Falsified if: malformed or truncated input to ParseComments(ReadOnlySpan<byte>, int, long, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.IndexedMatroskaReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/IndexedMatroskaReader.cs` - Security=High, Spec=none cited, `99A693`, PENDING
  - Falsified if: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.MatroskaBlock.Parse(byte[], MatroskaElement, MatroskaElement, long, ulong, long, long, Dictionary<uint, MatroskaTrack>, bool?, long?, long)` in `src/Broiler.Media.Containers/MatroskaBlock.cs` - Security=High, Spec=none cited, `AB4BD9`, PENDING
  - Falsified if: malformed or truncated input to Parse(byte[], MatroskaElement, MatroskaElement, long, ulong, long, long, Dictionary<uint, MatroskaTrack>, bool?, long?, long) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.MatroskaEbmlReader.ReadPayloadAsync(MatroskaElement, int, CancellationToken)` in `src/Broiler.Media.Containers/MatroskaEbmlReader.cs` - Security=High, Spec=none cited, `9D6462`, PENDING
  - Falsified if: malformed or truncated input to ReadPayloadAsync(MatroskaElement, int, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.MatroskaMuxWriter.CreateAsync(Stream, IReadOnlyList<MuxTrackDefinition>, MuxOptions?, CancellationToken)` in `src/Broiler.Media.Containers/MatroskaMuxWriter.cs` - Security=High, Spec=none cited, `1AB28B`, PENDING
  - Falsified if: malformed or truncated input to CreateAsync(Stream, IReadOnlyList<MuxTrackDefinition>, MuxOptions?, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.MediaDemuxer.InspectCapabilities(MediaContainerFormat, IDemuxReader, MediaCodecCatalog?)` in `src/Broiler.Media.Containers/MediaDemuxer.cs` - Security=High, Spec=none cited, `9234B6`, PENDING
  - Falsified if: malformed or truncated input to InspectCapabilities(MediaContainerFormat, IDemuxReader, MediaCodecCatalog?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.Mp3.Mp3FrameHeader.TryParse(ReadOnlySpan<byte>, out Mp3FrameHeader)` in `src/Broiler.Media.Containers/Mp3/Mp3FrameHeader.cs` - Security=High, Spec=ISO/IEC-11172-3,ISO/IEC-13818-3, `FA54D9`, PENDING
  - Falsified if: reserved MPEG version, layer, bitrate, sample rate or emphasis bits pass validation
- `Broiler.Media.Containers.Mp3.Mp3FrameProbe.Probe(ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/Mp3/Mp3FrameProbe.cs` - Security=High, Spec=ISO/IEC-11172-3, `4B9F43`, PENDING
  - Falsified if: an ID3 tag without an audio header identifies the source as MP3
- `Broiler.Media.Containers.Mp3.Mp3FrameReader` in `src/Broiler.Media.Containers/Mp3/Mp3FrameReader.cs` - Security=High, Spec=ISO/IEC-11172-3,ID3v2.4, `D2D9D4`, PENDING
  - Falsified if: a declared metadata or free-format frame size causes an allocation proportional to unvalidated input
- `Broiler.Media.Containers.Mp3.Mp3Id3Text.Deunsynchronize(ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/Mp3/Mp3Inspection.cs` - Security=High, Spec=none cited, `12AEB8`, PENDING
  - Falsified if: malformed or truncated input to Deunsynchronize(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.Mp4DemuxReader.ReadMetadataAsync(IsoBmffReader, IsoBmffBox, DemuxLimits, CancellationToken)` in `src/Broiler.Media.Containers/Mp4DemuxReader.cs` - Security=High, Spec=none cited, `01F867`, PENDING
  - Falsified if: malformed or truncated input to ReadMetadataAsync(IsoBmffReader, IsoBmffBox, DemuxLimits, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.Mp4DemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/Mp4DemuxReader.cs` - Security=High, Spec=none cited, `E31664`, PENDING
  - Falsified if: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.Mp4SampleTables.ReadSamples(Mp4Box, List<Mp4Box>, Mp4Edit)` in `src/Broiler.Media.Containers/Mp4SampleTables.cs` - Security=High, Spec=none cited, `1BFFD8`, PENDING
  - Falsified if: malformed or truncated input to ReadSamples(Mp4Box, List<Mp4Box>, Mp4Edit) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.Mp4DemuxReader.Seek(DemuxTrackId, long, CancellationToken)` in `src/Broiler.Media.Containers/Mp4SeekIndex.cs` - Security=High, Spec=none cited, `443101`, PENDING
  - Falsified if: malformed or truncated input to Seek(DemuxTrackId, long, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.OggDemuxReader.Complete(LogicalStream, ReadOnlySpan<byte>)` in `src/Broiler.Media.Containers/OggDemuxReader.cs` - Security=High, Spec=none cited, `322F59`, PENDING
  - Falsified if: malformed or truncated input to Complete(LogicalStream, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.OggPageReader.ReadPageAsync(CancellationToken)` in `src/Broiler.Media.Containers/OggPageReader.cs` - Security=High, Spec=none cited, `C48A70`, PENDING
  - Falsified if: malformed or truncated input to ReadPageAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.RiffReader.OpenAsync(Stream, MediaLimits?, CancellationToken)` in `src/Broiler.Media.Containers/RiffReader.cs` - Security=High, Spec=none cited, `9767A9`, PENDING
  - Falsified if: malformed or truncated input to OpenAsync(Stream, MediaLimits?, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.RiffReader.OpenRf64Async(ContainerStream, byte[], FourCc, CancellationToken)` in `src/Broiler.Media.Containers/RiffReader.cs` - Security=High, Spec=none cited, `D2E03E`, PENDING
  - Falsified if: malformed or truncated input to OpenRf64Async(ContainerStream, byte[], FourCc, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.StreamingMp4DemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/StreamingMp4DemuxReader.cs` - Security=High, Spec=none cited, `C164A8`, PENDING
  - Falsified if: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.VorbisPacketTiming.Parse(ReadOnlySpan<byte>, int, int, int, long, CancellationToken)` in `src/Broiler.Media.Containers/VorbisPacketTiming.cs` - Security=High, Spec=none cited, `7C8B06`, PENDING
  - Falsified if: malformed or truncated input to Parse(ReadOnlySpan<byte>, int, int, int, long, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.WaveDemuxReader.ReadPacketAsync(CancellationToken)` in `src/Broiler.Media.Containers/WaveDemuxReader.cs` - Security=High, Spec=none cited, `C23EEF`, PENDING
  - Falsified if: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Containers.WaveDemuxReader.ReadFormatAsync(RiffReader, RiffChunk, CancellationToken)` in `src/Broiler.Media.Containers/WaveDemuxReader.cs` - Security=High, Spec=none cited, `64A844`, PENDING
  - Falsified if: malformed or truncated input to ReadFormatAsync(RiffReader, RiffChunk, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, Spec=none cited, `E0EDA1`, PENDING
  - Falsified if: a header whose width times bit count overflows int (width 67108864 at 32bpp) passes the truncation check and allocates width times height times 4 bytes for a 58-byte file
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.IsBmp(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, Spec=none cited, `BDAB69`, PENDING
  - Falsified if: a one-byte input holding only the byte B is reported as a BMP instead of returning false
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, Spec=ADR-0003, `3102B2`, PENDING
  - Falsified if: a header whose width times bit count overflows int (width 67108864 at 32bpp) passes the truncation check and allocates width times height times 4 bytes for a 58-byte file
- `Broiler.Media.Image.Managed.Bmp.BmpDecoder.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Bmp/BmpDecoder.cs` - Security=High, Spec=none cited, `27FF8D`, PENDING
  - Falsified if: a header whose height is int.MinValue returns true or throws OverflowException instead of returning false
- `Broiler.Media.Image.Managed.BmpImageCodec` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, Spec=none cited, `2637BE`, PENDING
  - Falsified if: a BMP whose width times height exceeds options.Limits.MaxImagePixels is decoded instead of refused with LimitExceeded
- `Broiler.Media.Image.Managed.BmpImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, Spec=none cited, `4D9CDF`, PENDING
  - Falsified if: a prefix that does not begin with the bytes BM is reported as a certain BMP match
- `Broiler.Media.Image.Managed.BmpImageCodec.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, Spec=none cited, `0A4C2E`, PENDING
  - Falsified if: the returned ImageBuffer has a width or height other than the header width and absolute height
- `Broiler.Media.Image.Managed.BmpImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, Spec=none cited, `EF97E6`, PENDING
  - Falsified if: a BMP whose width times height exceeds options.Limits.MaxImagePixels is decoded instead of refused with LimitExceeded
- `Broiler.Media.Image.Managed.BmpImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/BmpImageCodec.cs` - Security=High, Spec=none cited, `FAC0AB`, PENDING
  - Falsified if: a BMP whose DIB header size is below 40 yields image info instead of false
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `B39478`, PENDING
  - Falsified if: decoded output grows past maxBytes, or is pre-allocated past it from the declared Rows, without Decode returning TooLarge
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Decode(ReadOnlySpan<byte>, in CcittFaxOptions, long)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `F30702`, PENDING
  - Falsified if: a declared Rows whose Rows times the row stride exceeds maxBytes allocates or decodes output instead of returning TooLarge
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.SkipFill(BitReader, in CcittFaxOptions)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `84C1A9`, PENDING
  - Falsified if: in mixed coding SkipFill consumes more than one end-of-line code, so the tag bit of the line is read from inside the next code
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.DecodeOneDimensionalLine(BitReader, List<int>, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `EEE82B`, PENDING
  - Falsified if: runs summing past Columns record a changing element beyond Columns instead of clamping it to the line end
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.DecodeTwoDimensionalLine(BitReader, List<int>, List<int>, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `6AB5D3`, PENDING
  - Falsified if: a line adds more than 2 * Columns + 2 changing elements without returning false
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Transitions(List<int>, int, bool, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `9FF7D3`, PENDING
  - Falsified if: a 65536-column line of one-bit V0 codes over a reference line of 65536 changing elements takes seconds, because every call rescans the reference from index 0
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadRun(BitReader, bool, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `13934E`, PENDING
  - Falsified if: a makeup code (run 64 or more) ends the run instead of being followed by a terminating code
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadMode(BitReader, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `66DE69`, PENDING
  - Falsified if: the 12-bit end-of-line code does not resolve to ModeEndOfLine
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.TryReadCode(BitReader, IReadOnlyDictionary<int, int>, int, out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `AB5E70`, PENDING
  - Falsified if: bits matching no table entry within maxLength return true, or more than maxLength bits are consumed
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.Paint(List<byte>, List<int>, int, int, bool)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `61294B`, PENDING
  - Falsified if: a changing element beyond Columns sets a bit in the bytes of the following row
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `57BD22`, PENDING
  - Falsified if: a read at or past bit _data.Length * 8 returns a bit instead of reporting the end of the data
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.HasMore` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `7140D6`, PENDING
  - Falsified if: HasMore is true after all _data.Length * 8 bits have been consumed
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.TryReadBit(out int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `C0626C`, PENDING
  - Falsified if: TryReadBit returns true, or indexes _data, once _bit reaches _data.Length * 8
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.AlignToByte()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `C87CB3`, PENDING
  - Falsified if: a position already on a byte boundary moves forward eight bits, skipping a byte of coded data
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.TryPeekEndOfLine()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `8E6757`, PENDING
  - Falsified if: the read position after a peek differs from the position before it
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxDecoder.BitReader.SkipEndOfLine()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxDecoder.cs` - Security=High, Spec=none cited, `AC27D5`, PENDING
  - Falsified if: SkipEndOfLine consumes a bit after the first one bit, eating the start of the code of the next line
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `B1E5F5`, PENDING
  - Falsified if: a code-table row differs from the ITU-T T.4 run-length or mode code it transcribes, so a conforming fax stream decodes to different runs (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.WhiteCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `1761F2`, PENDING
  - Falsified if: a white row differs from its T.4 code, e.g. run 1728 not decoding from the 9-bit 010011011 (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.BlackCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `1654E7`, PENDING
  - Falsified if: a black row differs from its T.4 code, e.g. run 0 not decoding from the 10-bit 0000110111 (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.ExtendedCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `EFA935`, PENDING
  - Falsified if: an extended makeup row differs from its T.4 code, e.g. run 2560 not decoding from the 12-bit 000000011111 (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.ModeCodes` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `EBE289`, PENDING
  - Falsified if: a mode row differs from the T.4 two-dimensional code table, e.g. pass not decoding from the 4-bit 0001 (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.Key(int, int)` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `05F849`, PENDING
  - Falsified if: two distinct (length, code) pairs with codes under 16 bits map to the same key, so one table entry shadows another
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.Build((int Code, int Length, int Run)[], (int Code, int Length, int Run)[])` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `A9DB15`, PENDING
  - Falsified if: a key present in both the colour table and ExtendedCodes is silently overwritten, leaving one run length undecodable
- `Broiler.Media.Image.Managed.CcittFax.CcittFaxTables.BuildModes()` in `src/Broiler.Media.Image.Managed/CcittFax/CcittFaxTables.cs` - Security=High, Spec=none cited, `A868DA`, PENDING
  - Falsified if: two ModeCodes rows share a key and the later silently replaces the earlier, leaving one mode undecodable
- `Broiler.Media.Image.Managed.Compression.LzwDecoder` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, Spec=none cited, `A0A53B`, PENDING
  - Falsified if: a stream of self-referencing table codes produces more than maxBytes of output before TooLarge is returned
- `Broiler.Media.Image.Managed.Compression.LzwDecoder.Decode(ReadOnlySpan<byte>, int, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, Spec=none cited, `F0AD99`, PENDING
  - Falsified if: a code above the next free table slot resolves from an entry left before a clear instead of returning Malformed
- `Broiler.Media.Image.Managed.Compression.LzwDecoder.TryWrite(MemoryStream, long, int[], byte[], byte[], int, out byte, out bool)` in `src/Broiler.Media.Image.Managed/Compression/LzwDecoder.cs` - Security=High, Spec=none cited, `FD5961`, PENDING
  - Falsified if: a prefix chain longer than scratch is followed past the 4096-byte buffer instead of returning false
- `Broiler.Media.Image.Managed.Compression.PackBitsDecoder` in `src/Broiler.Media.Image.Managed/Compression/PackBitsDecoder.cs` - Security=High, Spec=none cited, `C48081`, PENDING
  - Falsified if: a repeat run takes the output past maxBytes before TooLarge is returned
- `Broiler.Media.Image.Managed.Compression.PackBitsDecoder.Decode(ReadOnlySpan<byte>, long)` in `src/Broiler.Media.Image.Managed/Compression/PackBitsDecoder.cs` - Security=High, Spec=none cited, `26A25F`, PENDING
  - Falsified if: a literal run whose length byte claims more bytes than remain is copied from past the end of the input instead of returning Malformed
- `Broiler.Media.Image.Managed.Entropy.MqDecoder` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=T.800 sC.3, `65882C`, PENDING
  - Falsified if: a stream truncated inside a decision makes the decoder read outside its data or throw instead of continuing on 0xFF fill bytes
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.States` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `94A312`, PENDING
  - Falsified if: States yields a table other than MqStates.All, so contexts adapt through probabilities the encoder did not use
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.MqDecoder(ReadOnlyMemory<byte>)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=T.800 sC.3.5, `9CC8DF`, PENDING
  - Falsified if: an empty data buffer makes INITDEC throw instead of loading C from 0xFF fill bytes
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.Decode(MqContexts, int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=T.800 sC.3.2, `618489`, PENDING
  - Falsified if: an LPS decision in a state whose SWITCH is 1 leaves the MPS sense of the context unflipped
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.Renormalize()` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=T.800 sC.3.3, `BE3C10`, PENDING
  - Falsified if: a renormalisation that reaches CT of zero shifts C without first calling ByteIn
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.ByteIn()` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=T.800 sC.3.4, `CF5DDB`, PENDING
  - Falsified if: a 0xFF byte followed by a byte above 0x8F advances the byte pointer, consuming a marker as coded data
- `Broiler.Media.Image.Managed.Entropy.MqDecoder.ByteAt(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `A6FAFA`, PENDING
  - Falsified if: an index at or past the end of the data, or below zero, returns a value other than 0xFF or throws
- `Broiler.Media.Image.Managed.Entropy.MqContexts` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `FE6633`, PENDING
  - Falsified if: a context index at or above 1 << bits reaches the state of another context instead of throwing
- `Broiler.Media.Image.Managed.Entropy.MqContexts.MqContexts(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `70A4D6`, PENDING
  - Falsified if: the state or MPS table holds fewer than 1 << bits entries, so a valid context index is refused
- `Broiler.Media.Image.Managed.Entropy.MqContexts.State(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `7A60D0`, PENDING
  - Falsified if: State(cx) with cx outside 0 to (1 << bits) - 1 returns a reference instead of throwing
- `Broiler.Media.Image.Managed.Entropy.MqContexts.Mps(int)` in `src/Broiler.Media.Image.Managed/Entropy/MqDecoder.cs` - Security=High, Spec=none cited, `B2E60D`, PENDING
  - Falsified if: Mps(cx) with cx outside 0 to (1 << bits) - 1 returns a reference instead of throwing
- `Broiler.Media.Image.Managed.Entropy.MqStates` in `src/Broiler.Media.Image.Managed/Entropy/MqStates.cs` - Security=High, Spec=T.800 sC, `178015`, PENDING
  - Falsified if: a state row differs from the T.800 Annex C Qe table, so a context adapts through probabilities the encoder did not use (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.Entropy.MqStates.All` in `src/Broiler.Media.Image.Managed/Entropy/MqStates.cs` - Security=High, Spec=T.800 sC, `18FC0C`, PENDING
  - Falsified if: a row differs from the T.800 Annex C Qe table, e.g. state 45 not holding Qe 0x0001, NMPS 45, NLPS 43, SWITCH 0 (transcribed ITU table, reproduction licence doubtful)
- `Broiler.Media.Image.Managed.Gif.GifDecoder` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `8B92E4`, PENDING
  - Falsified if: a GIF of a few kilobytes holding thousands of tiny frames on a large logical screen makes one decode allocate a full RGBA canvas copy per frame, with no MediaLimits frame, pixel or decoded-byte ceiling applied
- `Broiler.Media.Image.Managed.Gif.GifDecoder.IsGif(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s17, `7EA9E1`, PENDING
  - Falsified if: an input shorter than six bytes, or one whose version reads other than 87a or 89a, is reported as a GIF
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `8D4870`, PENDING
  - Falsified if: a still decode of an animated GIF composites and copies every frame into the full canvas although only the first frame is returned
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `2F2B37`, PENDING
  - Falsified if: a GIF that reaches its trailer, or the end of the data, without any image descriptor returns a sequence instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Parse(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `B32679`, PENDING
  - Falsified if: a block introducer other than 0x21, 0x2C or 0x3B, or an extension introducer as the last byte of the data, is skipped or read past the end instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadImage(ReadOnlySpan<byte>, ref int, byte[]?, GraphicControl)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s20, `F7AC4F`, PENDING
  - Falsified if: a frame descriptor declaring 65535x32767 followed by a few bytes of image data allocates an index buffer of about 2 GiB before any pixel is decoded, as no MediaLimits.MaxImagePixels check precedes DecodeLzw
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadGraphicControl(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s23, `9D9B12`, PENDING
  - Falsified if: a graphic control extension with block size 4 but no terminator byte after its four data bytes is read past the end of the data instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadApplicationExtension(ReadOnlySpan<byte>, ref int, GifData)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s26, `F91692`, PENDING
  - Falsified if: an application extension whose identifier length runs past the end of the data is sliced beyond the input instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Composite(GifData)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `279BCD`, PENDING
  - Falsified if: a GIF of a few kilobytes holding thousands of 1x1 frames on a 4096x4096 logical screen makes Composite clone the 64 MiB canvas once per frame, with no frame-count or decoded-byte ceiling
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DrawFrame(byte[], int, GifFrame)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `EEA0AB`, PENDING
  - Falsified if: a palette index at or beyond the frame's colour-table entry count is drawn from out-of-range palette bytes instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.DecodeLzw(ReadOnlySpan<byte>, int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `C733D7`, PENDING
  - Falsified if: a code above nextCode, or a dictionary chain longer than the 4097-entry stackalloc stack or reaching an entry not defined since the last clear code, is expanded instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.Deinterlace(byte[], int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `78F990`, PENDING
  - Falsified if: for an interlaced frame five rows high, the second stored row lands on a row other than 4 or the third on a row other than 2
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadPalette(ReadOnlySpan<byte>, ref int, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s19, `6E76BF`, PENDING
  - Falsified if: a colour-table flag with fewer than three bytes per declared entry remaining returns a short palette instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s15, `1FFCEC`, PENDING
  - Falsified if: a sub-block whose size byte exceeds the bytes remaining, or a run of sub-blocks without its zero-length terminator, is returned instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.SkipSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `F9CEB7`, PENDING
  - Falsified if: a comment or unknown extension with no zero-length terminator lets parsing continue past the end of the data instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.SkipFixedExtensionAndSubBlocks(ReadOnlySpan<byte>, ref int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s25, `111DC6`, PENDING
  - Falsified if: a plain text extension whose fixed block size exceeds the bytes remaining moves the offset past the end of the data instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.ReadUInt16(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `712617`, PENDING
  - Falsified if: an offset one byte short of the end of the data returns a value instead of raising FormatException
- `Broiler.Media.Image.Managed.Gif.GifDecoder.BitReader` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `627D43`, PENDING
  - Falsified if: a code requested when fewer bits remain than its width is assembled from bytes past the end of the image data instead of returning -1
- `Broiler.Media.Image.Managed.Gif.GifDecoder.BitReader.Read(int)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=none cited, `2B395F`, PENDING
  - Falsified if: a code requested when fewer bits remain than its width is assembled from bytes past the end of the image data instead of returning -1
- `Broiler.Media.Image.Managed.Gif.GifDecoder.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Gif/GifDecoder.cs` - Security=High, Spec=GIF89a s18, `34588D`, PENDING
  - Falsified if: an input of exactly ten bytes carrying a GIF signature throws instead of returning false
- `Broiler.Media.Image.Managed.GifImageCodec` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `010BA4`, PENDING
  - Falsified if: a GIF whose frame count or logical-screen area exceeds the MediaLimits in its ImageDecodeOptions is decoded rather than refused
- `Broiler.Media.Image.Managed.GifImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `DFDA96`, PENDING
  - Falsified if: a prefix that GifDecoder.IsGif rejects is reported as a Certain GIF match, or a GIF87a or GIF89a prefix as no match
- `Broiler.Media.Image.Managed.GifImageCodec.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `E6BB6F`, PENDING
  - Falsified if: a malformed GIF passed here returns an image where GifDecoder.Decode on the same bytes raises FormatException
- `Broiler.Media.Image.Managed.GifImageCodec.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `A4D126`, PENDING
  - Falsified if: a malformed GIF passed here returns a sequence where GifDecoder.DecodeAnimation on the same bytes raises FormatException
- `Broiler.Media.Image.Managed.GifImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `DB4BFC`, PENDING
  - Falsified if: a decode whose options.Limits sets MaxFrames or MaxImagePixels below what the GIF declares still returns the decoded sequence, because options.Limits is never read
- `Broiler.Media.Image.Managed.GifImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/GifImageCodec.cs` - Security=High, Spec=none cited, `346777`, PENDING
  - Falsified if: an input of exactly ten bytes carrying a GIF signature throws instead of returning false
- `Broiler.Media.Image.Managed.ImageDecodeParallelism` in `src/Broiler.Media.Image.Managed/ImageDecodeParallelism.cs` - Security=High, Spec=none cited, `460558`, PENDING
  - Falsified if: a range whose length is not a multiple of the band count is split into bands that overlap, skip a unit, or reach past toExclusive
- `Broiler.Media.Image.Managed.ImageDecodeParallelism.For(int, int, int, Action<int, int>)` in `src/Broiler.Media.Image.Managed/ImageDecodeParallelism.cs` - Security=High, Spec=none cited, `C0D6D9`, PENDING
  - Falsified if: splitting ten units three ways hands the callback bands other than [0,4), [4,8) and [8,10), so a unit is skipped, repeated or passed beyond toExclusive
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, Spec=none cited, `3F7DDB`, PENDING
  - Falsified if: Blank with a width and height whose product exceeds int.MaxValue returns a bitmap whose pixel array is shorter than Width x Height instead of throwing
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.Jbig2Bitmap(int, int, byte[])` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, Spec=none cited, `14EEB1`, PENDING
  - Falsified if: a pixel array shorter than width x height is accepted, so At() inside the declared extent throws IndexOutOfRangeException instead of the mismatch being refused at construction
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.Blank(int, int, byte)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, Spec=none cited, `9C71BA`, PENDING
  - Falsified if: a width and height whose product exceeds int.MaxValue, such as 65536 x 65536, allocate a wrapped-around pixel array instead of raising OverflowException
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Bitmap.At(int, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Bitmap.cs` - Security=High, Spec=none cited, `B42C69`, PENDING
  - Falsified if: a coordinate with x equal to Width, or y equal to -1, returns a pixel of the bitmap instead of 0
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `D45E36`, PENDING
  - Falsified if: one Decode call over a small stream of repeated symbol dictionaries or regions, each under maxDecodedBytes, holds or decodes far more than maxDecodedBytes in total
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.FileHeader` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=T.88 sD.4, `18B08B`, PENDING
  - Falsified if: the array differs in any byte from the standalone-file ID string 97 4A 42 32 0D 0A 1A 0A
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.IsJbig2(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=T.88 sD.4, `431287`, PENDING
  - Falsified if: an input shorter than eight bytes throws, or one differing from the ID string in any of its first eight bytes returns true
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Decode(ReadOnlySpan<byte>, ReadOnlySpan<byte>, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `0887F9`, PENDING
  - Falsified if: a standalone file whose header flags mark the random-access organisation (bit 0 clear) is walked as a sequential stream, reading later segment headers as the first segment's data
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Unsupported(List<Jbig2Segment>, List<Jbig2Segment>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `B5DA9D`, PENDING
  - Falsified if: a page or JBIG2Globals segment of a type with no decoder here, such as a halftone region, pattern dictionary or intermediate text region, passes without the stream being refused as Unsupported
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Compose(ReadOnlyMemory<byte>, List<Jbig2Segment>, ReadOnlyMemory<byte>, List<Jbig2Segment>, long, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `CAFD1D`, PENDING
  - Falsified if: a stream of many symbol dictionaries or regions, each under maxDecodedBytes, keeps or decodes more than maxDecodedBytes in total because the ceiling is never reduced as segments are decoded
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.Size(ReadOnlySpan<byte>, List<Jbig2Segment>, (ReadOnlyMemory<byte> Buffer, List<Jbig2Segment> Segments)[])` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `075482`, PENDING
  - Falsified if: a region reaching past the size a page information segment declares enlarges the decoded page beyond that declared size
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadDictionary(ReadOnlyMemory<byte>, in Jbig2Segment, Dictionary<uint, Jbig2Bitmap[]>, List<Jbig2Segment>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `287717`, PENDING
  - Falsified if: a symbol dictionary that decodes as Malformed, Unsupported or TooLarge still leaves an entry in exports for a later text region to draw from
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadTextRegion(ReadOnlyMemory<byte>, in Jbig2Segment, Dictionary<uint, Jbig2Bitmap[]>, List<Jbig2Segment>, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `40B754`, PENDING
  - Falsified if: the refined instances of one text region together decode more pixels than maxDecodedBytes without the region being reported TooLarge
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadRefinementRegion(ReadOnlyMemory<byte>, in Jbig2Segment, List<Jbig2Segment>, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `6D8497`, PENDING
  - Falsified if: a refinement region whose width times height exceeds maxDecodedBytes allocates its reference copy or reaches the refinement decoder before TooLarge is returned
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Decoder.ReadGenericRegion(ReadOnlyMemory<byte>, in Jbig2Segment, Jbig2Bitmap, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Decoder.cs` - Security=High, Spec=none cited, `62DC70`, PENDING
  - Falsified if: a generic region whose width times height exceeds maxDecodedBytes reaches the MMR or arithmetic decoder instead of returning TooLarge
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=T.88 s6.2, `8071F2`, PENDING
  - Falsified if: an arithmetic-coded generic region from a conforming encoder decodes to a bitmap other than the one encoded, for any of the four templates (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Templates` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=T.88 s6.2, `5FF34F`, PENDING
  - Falsified if: a template's fixed pixels differ in position or raster order from the T.88 generic-region templates, so a conforming stream decodes to a different bitmap (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.AdaptiveOrder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=none cited, `15903C`, PENDING
  - Falsified if: template 0's adaptive slots are filled from the header pixels in any order but A4, A3, A2, A1 (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Decode(ReadOnlyMemory<byte>, int, int, int, bool, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=none cited, `02733B`, PENDING
  - Falsified if: a template outside 0 to 3 or a width or height of zero or less opens an arithmetic decoder instead of returning null
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Decode(MqDecoder, MqContexts, int, int, int, bool, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=T.88 s6.2, `CD2F49`, PENDING
  - Falsified if: a width times height above int.MaxValue wraps into a smaller bitmap that the pixel loop then indexes past instead of returning null
- `Broiler.Media.Image.Managed.Jbig2.Jbig2GenericDecoder.Nominal(int, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2GenericDecoder.cs` - Security=High, Spec=T.88 s6.2, `13E4E9`, PENDING
  - Falsified if: a nominal adaptive position differs from T.88's: A1 (3,-1), A2 (-3,-1), A3 (2,-2), A4 (-2,-2) for template 0, (3,-1) for template 1 and (2,-1) for templates 2 and 3 (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, Spec=none cited, `3CF149`, PENDING
  - Falsified if: a JBIG2 stream the decoder refuses reaches the caller as an image sequence rather than as a FormatException
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.ProbeAsync(MediaProbeRequest, CancellationToken)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, Spec=none cited, `7D8F64`, PENDING
  - Falsified if: a prefix shorter than eight bytes throws, or one not starting with the JBIG2 ID string is reported as a Certain match
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.Decode(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, Spec=none cited, `96A05F`, PENDING
  - Falsified if: a stream the decoder reports as Unsupported, Malformed or TooLarge returns an ImageBuffer instead of raising FormatException
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, Spec=none cited, `EF97E6`, PENDING
  - Falsified if: an ImageDecodeOptions whose Limits set MaxDecodedBytes below 64 MiB does not refuse a JBIG2 page larger than that limit
- `Broiler.Media.Image.Managed.Jbig2.Jbig2ImageCodec.TryInspect(ReadOnlySpan<byte>, out ImageInfo?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2ImageCodec.cs` - Security=High, Spec=none cited, `5C32F7`, PENDING
  - Falsified if: inspecting a stream allocates in proportion to its length, one segment record and referred-to array per segment, against the TryInspect contract
- `Broiler.Media.Image.Managed.Jbig2.Jbig2IntegerDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, Spec=T.88 sA.2, `16A976`, PENDING
  - Falsified if: the accumulated PREV reaches 512 or more and indexes past the nine-bit context array
- `Broiler.Media.Image.Managed.Jbig2.Jbig2IntegerDecoder.Decode(MqDecoder, out int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, Spec=T.88 sA.2, `84E727`, PENDING
  - Falsified if: a magnitude above int.MaxValue from the 32-bit branch is returned as a wrapped Value instead of OutOfRange
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, Spec=T.88 sA.3, `E9A48A`, PENDING
  - Falsified if: a code length above MaxSymbolCodeLength is accepted, so one decoder allocates more than 2^18 contexts
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder.Jbig2SymbolIdDecoder(int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, Spec=none cited, `00E51A`, PENDING
  - Falsified if: a negative code length or one above Jbig2Limits.MaxSymbolCodeLength is accepted instead of throwing ArgumentOutOfRangeException
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolIdDecoder.Decode(MqDecoder)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2IntegerDecoder.cs` - Security=High, Spec=T.88 sA.3, `58AE42`, PENDING
  - Falsified if: a context index of 2^(codeLength + 1) or more is used, indexing past the decoder's contexts
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Limits` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Limits.cs` - Security=High, Spec=none cited, `56B1F2`, PENDING
  - Falsified if: a limit here admits more than its consumer can index, as when MaxSymbols needs more identifier bits than MaxSymbolCodeLength allows
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `911087`, PENDING
  - Falsified if: a refinement bitmap decoded from a conforming encoder's output differs from the bitmap it encoded, for either template (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Coding0` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `93D078`, PENDING
  - Falsified if: template 0's coding pixels differ from T.88's (0,-1), (1,-1), (-1,0) followed by the A1 slot (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Reference0` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `E8AC5E`, PENDING
  - Falsified if: template 0's reference pixels differ from T.88's three-by-three neighbourhood without its top-left corner, in raster order, followed by the A2 slot (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Coding1` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `0F5345`, PENDING
  - Falsified if: template 1's coding pixels differ from T.88's (-1,-1), (0,-1), (1,-1), (-1,0) (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Reference1` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `FD1673`, PENDING
  - Falsified if: template 1's reference pixels differ from T.88's (0,-1), (-1,0), (0,0), (1,0), (0,1), (1,1) (the values are transcribed from ITU-T T.88, whose reproduction licence is doubtful)
- `Broiler.Media.Image.Managed.Jbig2.Jbig2RefinementDecoder.Decode(MqDecoder, MqContexts, int, int, int, bool, Jbig2Bitmap, int, int, ReadOnlySpan<(int X, int Y)>)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2RefinementDecoder.cs` - Security=High, Spec=T.88 s6.3, `BB6FD0`, PENDING
  - Falsified if: a TPGRON row bit is decoded against a context other than the one where only the reference pixel at the current position is set, 0x0020 for template 0 and 0x0008 for template 1 in this pixel order
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `B0F1B3`, PENDING
  - Falsified if: an intermediate region type (4, 36 or 40) is classed as immediate, so a bitmap meant for an auxiliary buffer is composited onto the page
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsStructural` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `F45381`, PENDING
  - Falsified if: segment type 53 (custom Huffman tables) is classed as structural, so a stream whose regions need those tables is decoded without them instead of refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsGenericRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `34DBB5`, PENDING
  - Falsified if: an intermediate generic region (type 36) is classed with the immediate ones, so its bitmap is composited onto the page instead of kept for the refinement that refers to it
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsSymbolDictionary` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `B64368`, PENDING
  - Falsified if: a pattern dictionary (type 16) is classed as a symbol dictionary and its bytes reach the symbol dictionary decoder
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `574B8E`, PENDING
  - Falsified if: a page information segment (type 48) is classed as a region, so its page width and height are read as a region extent when the page is sized
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsImmediateRefinementRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `872F81`, PENDING
  - Falsified if: intermediate refinement type 40 is classed as immediate, so a refinement meant for an auxiliary buffer is drawn onto the page
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsRefinementRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `15712F`, PENDING
  - Falsified if: a segment type other than 40, 42 or 43 is classed as a refinement region
- `Broiler.Media.Image.Managed.Jbig2.Jbig2Segment.IsImmediateTextRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `283224`, PENDING
  - Falsified if: intermediate text region type 4 is classed as immediate, so its symbols are composited onto the page instead of kept for another segment
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `D22E8C`, PENDING
  - Falsified if: a segment whose declared data length runs past the end of the stream is returned with DataStart plus DataLength beyond data.Length
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryRead(ReadOnlySpan<byte>, out List<Jbig2Segment>, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=T.88 s7.2, `1DF020`, PENDING
  - Falsified if: a header whose referred-to count, reference width, page field and length together run past the end of the stream is read instead of refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadRegionInfo(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2RegionInfo)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=T.88 s7.4.1, `A71785`, PENDING
  - Falsified if: a region declaring a width or height of 0 or above 65536 is returned as valid region information
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadRefinementRegion(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2RefinementRegion, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=T.88 s7.4.7, `04595E`, PENDING
  - Falsified if: a template-0 refinement segment that ends inside its four adaptive-pixel bytes is returned with a negative DataLength instead of refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadGenericRegion(ReadOnlySpan<byte>, in Jbig2Segment, out Jbig2GenericRegion, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=T.88 s7.4.6, `485AF0`, PENDING
  - Falsified if: a non-MMR template-0 region with fewer than eight bytes after its flags is returned with a negative DataLength instead of refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.TryReadPageSize(ReadOnlySpan<byte>, in Jbig2Segment, out int, out int, out byte)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=T.88 s7.4.8, `040E8C`, PENDING
  - Falsified if: a page information segment declaring height 0xFFFFFFFF yields a nonzero height instead of 0 for the caller to resolve
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SegmentReader.ReadUInt32(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2Segments.cs` - Security=High, Spec=none cited, `89BA45`, PENDING
  - Falsified if: an offset within three bytes of the span end returns a value instead of throwing
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, Spec=none cited, `1140FB`, PENDING
  - Falsified if: symbols whose summed width times height exceeds pixelBudget are still decoded instead of ending with TooLarge
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Decode(ReadOnlyMemory<byte>, IReadOnlyList<Jbig2Bitmap>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, Spec=T.88 s6.5, `FCE8E1`, PENDING
  - Falsified if: a height class that never ends in out-of-band defines more symbols than the header's new-symbol count instead of being refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Export(MqDecoder, Jbig2IntegerDecoder, IReadOnlyList<Jbig2Bitmap>, Jbig2Bitmap[], long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, Spec=none cited, `B0922A`, PENDING
  - Falsified if: a stream of zero-length export runs keeps the loop running past twice the symbol total plus two iterations
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Jbig2SymbolRefinement` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, Spec=none cited, `FF1AE4`, PENDING
  - Falsified if: a refinement naming an identifier at or past input.Count plus the symbols defined so far reads an undefined slot instead of being refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2SymbolDictionary.Jbig2SymbolRefinement.Decode(MqDecoder, int, int, IReadOnlyList<Jbig2Bitmap>, Jbig2Bitmap[], int, out byte[]?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2SymbolDictionary.cs` - Security=High, Spec=none cited, `95C5AA`, PENDING
  - Falsified if: a refinement naming an identifier at or past input.Count plus the symbols defined so far reads an undefined slot instead of being refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=none cited, `5CE10F`, PENDING
  - Falsified if: one small segment placing 1,000,000 instances of an 8192 by 8192 symbol runs Draw, and any refinement, over every symbol pixel per instance with nothing charged to pixelBudget
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Decode(ReadOnlyMemory<byte>, IReadOnlyList<Jbig2Bitmap>, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=T.88 s6.4, `C4A132`, PENDING
  - Falsified if: one small segment placing 1,000,000 instances of an 8192 by 8192 symbol runs Draw, and any refinement, over every symbol pixel per instance with nothing charged to pixelBudget
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.CodeLength(int)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=none cited, `A3C61C`, PENDING
  - Falsified if: a symbol count above 2^30 never returns, because 1 << bits wraps once bits reaches 31
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Draw(Jbig2Bitmap, Jbig2Bitmap, long, long)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=none cited, `B7530C`, PENDING
  - Falsified if: a symbol whose left edge is negative or runs past region.Width has pixels written into the neighbouring row instead of clipped
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Jbig2TextRefinement` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=none cited, `8592CC`, PENDING
  - Falsified if: a refinement delta taking an instance's width or height to 0 or past 8192 is decoded instead of refused
- `Broiler.Media.Image.Managed.Jbig2.Jbig2TextRegion.Jbig2TextRefinement.TryApply(MqDecoder, ref Jbig2Bitmap, out string?)` in `src/Broiler.Media.Image.Managed/Jbig2/Jbig2TextRegion.cs` - Security=High, Spec=none cited, `39ACEB`, PENDING
  - Falsified if: a refinement delta taking an instance's width or height to 0 or past 8192 is decoded instead of refused
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=none cited, `B35BC0`, PENDING
  - Falsified if: a 0xFF followed by a marker code inside the scan is delivered as entropy bits instead of ending the read
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.JpegBitReader(byte[], int, int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=none cited, `2750DE`, PENDING
  - Falsified if: an end beyond data.Length is accepted, so the first read past the array throws IndexOutOfRangeException instead of reporting end of data
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.ReadBit()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=none cited, `3E19C3`, PENDING
  - Falsified if: a read after the reader stopped at a marker returns 0 or 1 instead of -1
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.ReadBits(int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=none cited, `0C772A`, PENDING
  - Falsified if: a marker reached partway through a value returns the partial value instead of throwing FormatException
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.FillByte()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=T.81 sF.1.2.3, `E0CE88`, PENDING
  - Falsified if: a stuffed 0xFF 0x00 pair is delivered as two data bytes instead of a single 0xFF
- `Broiler.Media.Image.Managed.Jpeg.JpegBitReader.SkipToRestart()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegBitReader.cs` - Security=High, Spec=none cited, `F2835B`, PENDING
  - Falsified if: a restart marker preceded by one or more 0xFF fill bytes is reported as not found
- `Broiler.Media.Image.Managed.Jpeg.JpegDct` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, Spec=none cited, `AC7BA9`, PENDING
  - Falsified if: a coefficient block holding only a DC value of 8 does not reconstruct to 1.0 in every sample
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.M` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, Spec=none cited, `123B9B`, PENDING
  - Falsified if: an entry M[k * 8 + n] differs from alpha(k) times cos((2n + 1)k pi / 16) by more than 1e-12
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.BuildBasis()` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, Spec=none cited, `EA87B7`, PENDING
  - Falsified if: the DC row is scaled by sqrt(2/8) instead of sqrt(1/8), multiplying every decoded block's mean by sqrt(2)
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.Inverse(double[])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, Spec=none cited, `8746F5`, PENDING
  - Falsified if: a call returns a block different from Inverse(block, scratch) for the same coefficients
- `Broiler.Media.Image.Managed.Jpeg.JpegDct.Inverse(double[], double[])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDct.cs` - Security=High, Spec=T.81 sA.3.3, `12CC07`, PENDING
  - Falsified if: a coefficient block holding only a DC value of 8 does not reconstruct to 1.0 in every sample
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.Decode(ReadOnlySpan<byte>, JpegColorTransform, MediaLimits?)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, Spec=none cited, `2978BF`, PENDING
  - Falsified if: malformed or truncated input to Decode(ReadOnlySpan<byte>, JpegColorTransform, MediaLimits?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.Reconstruct(Component[], int[][])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, Spec=none cited, `F68B99`, PENDING
  - Falsified if: malformed or truncated input to Reconstruct(Component[], int[][]) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadQuantTables(ReadOnlySpan<byte>, int[][])` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, Spec=none cited, `B9F2FB`, PENDING
  - Falsified if: malformed or truncated input to ReadQuantTables(ReadOnlySpan<byte>, int[][]) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadFrameHeader(ReadOnlySpan<byte>, out int, out int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, Spec=none cited, `1F7DFF`, PENDING
  - Falsified if: malformed or truncated input to ReadFrameHeader(ReadOnlySpan<byte>, out int, out int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegDecoder.ReadScanHeader(ReadOnlySpan<byte>, Component[], bool, out int, out int, out int, out int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegDecoder.cs` - Security=High, Spec=none cited, `B5ACBE`, PENDING
  - Falsified if: malformed or truncated input to ReadScanHeader(ReadOnlySpan<byte>, Component[], bool, out int, out int, out int, out int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegHuffmanTable.Build(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegHuffmanTable.cs` - Security=High, Spec=none cited, `701B0F`, PENDING
  - Falsified if: malformed or truncated input to Build(ReadOnlySpan<byte>, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegOptimalHuffman.Generate(ReadOnlySpan<int>)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegOptimalHuffman.cs` - Security=High, Spec=none cited, `35D702`, PENDING
  - Falsified if: malformed or truncated input to Generate(ReadOnlySpan<int>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpeg.JpegTables.BuildQuantTable(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/Jpeg/JpegTables.cs` - Security=High, Spec=none cited, `EB1B10`, PENDING
  - Falsified if: malformed or truncated input to BuildQuantTable(ReadOnlySpan<byte>, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpx.JpxBlockDecoder.Decode(ReadOnlyMemory<byte>, int, int, int, int, int, JpxSubband)` in `src/Broiler.Media.Image.Managed/Jpx/JpxBlockDecoder.cs` - Security=High, Spec=none cited, `6C0886`, PENDING
  - Falsified if: malformed or truncated input to Decode(ReadOnlyMemory<byte>, int, int, int, int, int, JpxSubband) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.ReadSiz(ReadOnlySpan<byte>, Image)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, Spec=none cited, `D1F26F`, PENDING
  - Falsified if: malformed or truncated input to ReadSiz(ReadOnlySpan<byte>, Image) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.Reconstruct(Image, ReadOnlySpan<byte>, long)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, Spec=none cited, `42BB47`, PENDING
  - Falsified if: malformed or truncated input to Reconstruct(Image, ReadOnlySpan<byte>, long) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Jpx.JpxImageDecoder.Concatenate(ReadOnlySpan<byte>, List<JpxBlockContribution>)` in `src/Broiler.Media.Image.Managed/Jpx/JpxImageDecoder.cs` - Security=High, Spec=none cited, `FA1FF0`, PENDING
  - Falsified if: malformed or truncated input to Concatenate(ReadOnlySpan<byte>, List<JpxBlockContribution>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Png.PngDecoder.DecodeImageData(MemoryStream, in ImageContext, int)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, Spec=none cited, `FBAFD3`, PENDING
  - Falsified if: malformed or truncated input to DecodeImageData(MemoryStream, in ImageContext, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Png.PngDecoder.DecodeAdam7(MemoryStream, byte[], ImageContext, int, int)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, Spec=none cited, `AE3B17`, PENDING
  - Falsified if: malformed or truncated input to DecodeAdam7(MemoryStream, byte[], ImageContext, int, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Png.PngDecoder.AsciiType(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Png/PngDecoder.cs` - Security=High, Spec=none cited, `6E94E4`, PENDING
  - Falsified if: malformed or truncated input to AsciiType(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Png.PngEncoder.WriteChunk(Stream, string, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Png/PngEncoder.cs` - Security=High, Spec=none cited, `5EDCA5`, PENDING
  - Falsified if: malformed or truncated input to WriteChunk(Stream, string, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.SvgImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/SvgImageCodec.cs` - Security=High, Spec=none cited, `8E788F`, PENDING
  - Falsified if: malformed or truncated input to DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, Spec=none cited, `AFA6C6`, PENDING
  - Falsified if: malformed or truncated input to DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodeLzw(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, Spec=none cited, `906150`, PENDING
  - Falsified if: malformed or truncated input to DecodeLzw(ReadOnlySpan<byte>, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.TiffImageCodec.DecodePackBits(ReadOnlySpan<byte>, int)` in `src/Broiler.Media.Image.Managed/TiffImageCodec.cs` - Security=High, Spec=none cited, `7B9C5B`, PENDING
  - Falsified if: malformed or truncated input to DecodePackBits(ReadOnlySpan<byte>, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpDecoder.DecodeAnimation(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpDecoder.cs` - Security=High, Spec=none cited, `41EC46`, PENDING
  - Falsified if: malformed or truncated input to DecodeAnimation(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpEncoder.WriteRiff(IReadOnlyList<RiffChunk>)` in `src/Broiler.Media.Image.Managed/Webp/WebpEncoder.cs` - Security=High, Spec=none cited, `6ADDCC`, PENDING
  - Falsified if: malformed or truncated input to WriteRiff(IReadOnlyList<RiffChunk>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpEncoder.WriteChunk(Stream, string, ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpEncoder.cs` - Security=High, Spec=none cited, `41C541`, PENDING
  - Falsified if: malformed or truncated input to WriteChunk(Stream, string, ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpHuffmanCode.Read(ref WebpBitReader, int)` in `src/Broiler.Media.Image.Managed/Webp/WebpHuffmanCode.cs` - Security=High, Spec=none cited, `DA1A0D`, PENDING
  - Falsified if: malformed or truncated input to Read(ref WebpBitReader, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpLossless.Decode(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpLossless.cs` - Security=High, Spec=none cited, `E28465`, PENDING
  - Falsified if: malformed or truncated input to Decode(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpLossless.DecodeImageData(ref WebpBitReader, int, int, bool)` in `src/Broiler.Media.Image.Managed/Webp/WebpLossless.cs` - Security=High, Spec=none cited, `772CB2`, PENDING
  - Falsified if: malformed or truncated input to DecodeImageData(ref WebpBitReader, int, int, bool) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.DecodeWindows(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `98D224`, PENDING
  - Falsified if: COM/WIC interfaces or CoInitializeEx/CoUninitialize balance is leaked on an error or early-return path
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.TryConvertAndCopy(WicNative.IWICFormatConverter, WicNative.IWICBitmapFrameDecode, Guid, Guid, bool)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `C25FD8`, PENDING
  - Falsified if: malformed or truncated input to TryConvertAndCopy(WicNative.IWICFormatConverter, WicNative.IWICBitmapFrameDecode, Guid, Guid, bool) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CopyPixels(WicNative.IWICFormatConverter, int, byte[])` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=Critical, Spec=none cited, `16E1BB`, PENDING
  - Falsified if: Marshal.AllocHGlobal buffer size mismatches pixels.Length or Marshal.FreeHGlobal is skipped on CopyPixels failure
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.WrapVp8Payload(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `3915C1`, PENDING
  - Falsified if: malformed or truncated input to WrapVp8Payload(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.InitializeComForCurrentThread()` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `87B25F`, PENDING
  - Falsified if: CoUninitialize is called when CoInitializeEx returned RPC_E_CHANGED_MODE or failed
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CreateFactory()` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `B48951`, PENDING
  - Falsified if: CreateFactory() leaks a native/COM handle or accesses an unvalidated pointer/buffer length
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.CreateComStream(ReadOnlySpan<byte>)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=Critical, Spec=none cited, `7601DD`, PENDING
  - Falsified if: Marshal.AllocHGlobal buffer is leaked if CreateStreamOnHGlobal fails or fDeleteOnRelease ownership is mishandled
- `Broiler.Media.Image.Managed.Webp.WebpWicDecoder.Release(object?)` in `src/Broiler.Media.Image.Managed/Webp/WebpWicDecoder.cs` - Security=High, Spec=none cited, `1AB17E`, PENDING
  - Falsified if: Release(object?) leaks a native/COM handle or accesses an unvalidated pointer/buffer length
- `Broiler.Media.Image.ImageCodec.InspectAsync(MediaInput, CancellationToken)` in `src/Broiler.Media.Image/ImageCodec.cs` - Security=High, Spec=none cited, `46CD87`, PENDING
  - Falsified if: malformed or truncated input to InspectAsync(MediaInput, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.ImageSampleConverter.UnpackToRgba(ReadOnlySpan<byte>, int, int, int, SampleColorSpace, byte[]?, double[]?)` in `src/Broiler.Media.Image/ImageSampleConverter.cs` - Security=High, Spec=none cited, `14C34E`, PENDING
  - Falsified if: malformed or truncated input to UnpackToRgba(ReadOnlySpan<byte>, int, int, int, SampleColorSpace, byte[]?, double[]?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Image.SvgViewBox.TryParse(ReadOnlySpan<char>, out RectangleF)` in `src/Broiler.Media.Image/SvgViewBox.cs` - Security=High, Spec=none cited, `E49AF1`, PENDING
  - Falsified if: malformed or truncated input to TryParse(ReadOnlySpan<char>, out RectangleF) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
- `Broiler.Media.Video.MediaFoundation.MediaFoundationPlatformScope.MediaFoundationPlatformScope()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationLifetime.cs` - Security=High, Spec=none cited, `6A7DC7`, PENDING
  - Falsified if: COM or MFStartup initialization fails without balancing CoUninitialize on exception
- `Broiler.Media.Video.MediaFoundation.MediaFoundationPlatformScope.Dispose()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationLifetime.cs` - Security=High, Spec=none cited, `CA2CA5`, PENDING
  - Falsified if: MFShutdown or CoUninitialize is skipped or invoked twice on repeated Dispose calls
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Create(nint?, VideoSessionOptions)` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, Spec=none cited, `4FC3DC`, PENDING
  - Falsified if: COM factory/notify IUnknown pointers or MediaEngine instance are leaked when an attribute or CreateInstance call fails
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Shutdown()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, Spec=none cited, `D0C253`, PENDING
  - Falsified if: IMFMediaEngine.Shutdown is not invoked or leaves native callbacks active after shutdown
- `Broiler.Media.Video.MediaFoundation.MediaFoundationMediaEngine.Dispose()` in `src/Broiler.Media.Video.MediaFoundation/MediaFoundationMediaEngine.cs` - Security=High, Spec=none cited, `1946CA`, PENDING
  - Falsified if: IMFMediaEngine.Shutdown or COM object release is skipped or throws on repeated Dispose calls
- `Broiler.Media.MediaInput.ReadProbePrefixAsync(int, CancellationToken)` in `src/Broiler.Media/MediaInput.cs` - Security=High, Spec=none cited, `D962CE`, PENDING
  - Falsified if: malformed or truncated input to ReadProbePrefixAsync(int, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits

## 10. What This Record Does Not Say

It is not an approval of the component, and a full table above would not be one either. It
records which declarations somebody stated a decision about, and against which version of
each. It does not record what they read, how long they spent, or whether they were right.

A fingerprint is six hex characters of SHA-256 over a declaration's token texts. It answers
whether a unit changed since a decision was recorded against it. It is not a collision-free
identifier across units and it is not a cryptographic commitment, so it detects a change and
does not resist a forger with commit access.

An assessment is a comment, so changing one moves no fingerprint anywhere, and nothing
mechanical checks that it is right; the check holds its values to their vocabularies and no
further.

1474 of the 1496 assessed units declare `Origin=AI`. Reading a declaration is the only thing
that makes it read.
