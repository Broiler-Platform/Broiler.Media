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
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed.Jpx;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=04D6AC
// Hairs-Human:        PENDING
public sealed class JpxImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(
        new MediaCodecId("broiler.image.jpx.managed"),
        "Broiler managed JPEG 2000",
        MediaKind.Image,
        MediaCodecCapabilities.Decode,
        [new MediaFormatDescriptor("JPEG 2000", ["image/jp2", "image/jpx"], [".jp2", ".j2k", ".jpx"])]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=5396A1
    // Hairs-Human:        PENDING
    public JpxImageCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=128833
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ReadOnlySpan<byte> prefix = request.Prefix.Span;
        bool isJpx = (prefix.Length >= 4 && prefix[0] == 0xFF && prefix[1] == 0x4F && prefix[2] == 0xFF && prefix[3] == 0x51) ||
                     (prefix.Length >= 12 && prefix[..12].SequenceEqual(JpxCodestreamReader.Jp2Signature));

        MediaProbeResult result = isJpx
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "JPEG 2000", "image/jp2", 4)
            : MediaProbeResult.NoMatch(MediaKind.Image);

        return ValueTask.FromResult(result);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E96332
    // Hairs-Human:        PENDING
    public static ImageBuffer Decode(ReadOnlySpan<byte> data, long maxSamples = 64 * 1024 * 1024)
    {
        JpxDecodeResult result = JpxImageDecoder.Decode(data, maxSamples);
        if (result.Samples is null)
            throw new FormatException(result.Refusal ?? "Failed to decode JPEG 2000 image.");

        return result.ToImageBuffer()!;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=EF97E6
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options) =>
        ImageSequence.Static(Decode(data));

    public override ValueTask EncodeAsync(ImageSequence sequence, Stream output,
        ImageEncodeOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("JPEG 2000 encoding is not supported.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=85BB56
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info)
    {
        info = null;
        if (!JpxCodestreamReader.TryRead(data, out JpxCodestreamHeader header, out _))
            return false;

        info = new ImageInfo(header.Width, header.Height, header.Components, header.BitDepth, "JPEG 2000", "image/jp2");
        return true;
    }
}
