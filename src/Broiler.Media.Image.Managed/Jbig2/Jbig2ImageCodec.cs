// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           2
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    High
// Criteria:         5/5
// Resource impact:  9/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed.Jbig2;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=9; CS=8; CL=4; Fingerprint=3CF149
// Hairs-Falsified-If: a JBIG2 stream the decoder refuses reaches the caller as an image sequence rather than as a FormatException
// Hairs-Human:        PENDING
public sealed class Jbig2ImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(
        new MediaCodecId("broiler.image.jbig2.managed"),
        "Broiler managed JBIG2",
        MediaKind.Image,
        MediaCodecCapabilities.Decode,
        [new MediaFormatDescriptor("JBIG2", ["image/x-jbig2"], [".jb2", ".jbig2"])]);

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9C5A28
    // Hairs-Human:        PENDING
    public Jbig2ImageCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=0; CS=8; CL=4; Fingerprint=7D8F64
    // Hairs-Falsified-If: a prefix shorter than eight bytes throws, or one not starting with the JBIG2 ID string is reported as a Certain match
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaProbeResult result = Jbig2Decoder.IsJbig2(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "JBIG2", "image/x-jbig2", 8)
            : MediaProbeResult.NoMatch(MediaKind.Image);

        return ValueTask.FromResult(result);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=9; CS=8; CL=4; Fingerprint=96A05F
    // Hairs-Falsified-If: a stream the decoder reports as Unsupported, Malformed or TooLarge returns an ImageBuffer instead of raising FormatException
    // Hairs-Human:        PENDING
    public static ImageBuffer Decode(ReadOnlySpan<byte> data, ReadOnlySpan<byte> globals = default)
    {
        Jbig2Result result = Jbig2Decoder.Decode(data, globals);
        if (result.Outcome != Jbig2DecodeOutcome.Decoded || result.Page is null)
            throw new FormatException(result.Failure ?? "Failed to decode JBIG2 stream.");

        return result.ToImageBuffer()!;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=9; CS=8; CL=4; Fingerprint=EF97E6
    // Hairs-Falsified-If: an ImageDecodeOptions whose Limits set MaxDecodedBytes below 64 MiB does not refuse a JBIG2 page larger than that limit
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options) =>
        ImageSequence.Static(Decode(data));

    public override ValueTask EncodeAsync(ImageSequence sequence, Stream output,
        ImageEncodeOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("JBIG2 encoding is not supported.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=4; CS=8; CL=4; Fingerprint=5C32F7
    // Hairs-Falsified-If: inspecting a stream allocates in proportion to its length, one segment record and referred-to array per segment, against the TryInspect contract
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info)
    {
        info = null;
        ReadOnlySpan<byte> segmentsData = data;
        if (data.Length >= 9 && Jbig2Decoder.IsJbig2(data))
        {
            int offset = 8;
            byte fileFlags = data[offset++];
            if ((fileFlags & 0x02) == 0 && offset + 4 <= data.Length)
                offset += 4;
            segmentsData = data[offset..];
        }

        if (!Jbig2SegmentReader.TryRead(segmentsData, out var segments, out _))
            return false;

        int width = 0;
        int height = 0;

        foreach (var segment in segments)
        {
            if (segment.Type == 48 && Jbig2SegmentReader.TryReadPageSize(segmentsData, segment, out int w, out int h, out _))
            {
                width = w;
                height = h;
                break;
            }
        }

        if (width <= 0 || height <= 0)
        {
            foreach (var segment in segments)
            {
                if (segment.IsRegion && Jbig2SegmentReader.TryReadRegionInfo(segmentsData, segment, out var reg))
                {
                    width = Math.Max(width, reg.X + reg.Width);
                    height = Math.Max(height, reg.Y + reg.Height);
                }
            }
        }

        if (width <= 0 || height <= 0)
            return false;

        info = new ImageInfo(width, height, 1, 1, "JBIG2", "image/x-jbig2");
        return true;
    }
}
