// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        9/9
// Exempt:           1
// Human-reviewed:   0/9
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Media.Image.Managed.Jpeg;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=09D84F
// Hairs-Human:        PENDING
public sealed class JpegImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.image.jpeg.managed"), "Broiler managed JPEG",
        MediaKind.Image, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Encode,
        [new MediaFormatDescriptor("JPEG", ["image/jpeg"], [".jpg", ".jpeg"])]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=FC1779
    // Hairs-Human:        PENDING
    public JpegImageCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A27F3D
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaProbeResult result = JpegDecoder.IsJpeg(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "JPEG", "image/jpeg", 2)
            : MediaProbeResult.NoMatch(MediaKind.Image);

        return ValueTask.FromResult(result);
    }

    /// <summary>
    /// Decodes a JPEG. <paramref name="transform"/> says how a three-component
    /// frame's channels are to be read; a caller that has resolved an Adobe
    /// <c>APP14</c> declaration, or a container's own, passes what it found.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=125A70
    // Hairs-Human:        PENDING
    public static ImageBuffer Decode(ReadOnlySpan<byte> data, JpegColorTransform transform = JpegColorTransform.YCbCr, MediaLimits? limits = null) =>
        JpegDecoder.Decode(data, transform, limits);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=0634C3
    // Hairs-Human:        PENDING
    public static byte[] Encode(ImageBuffer buffer, int quality = 100) => JpegEncoder.Encode(buffer, quality);

    /// <summary>The CPU half; both public paths reach the image through this.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=1D8148
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options) =>
        ImageSequence.Static(Decode(data, JpegColorTransform.YCbCr, options.Limits));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=72086B
    // Hairs-Human:        PENDING
    public override async ValueTask EncodeAsync(
        ImageSequence sequence,
        Stream output,
        ImageEncodeOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(output);
        cancellationToken.ThrowIfCancellationRequested();

        if (sequence.IsAnimated)
            throw new NotSupportedException("JPEG encoding only supports still images.");

        ImageEncodeOptions effectiveOptions = options ?? new ImageEncodeOptions(ImageEncodeFormat.Jpeg);
        if (effectiveOptions.Format != ImageEncodeFormat.Jpeg)
            throw new NotSupportedException($"JPEG codec cannot encode {effectiveOptions.Format}.");

        byte[] encoded = Encode(sequence.FirstFrame, effectiveOptions.Quality);
        await output.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads what the JPEG header declares, decoding nothing.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=AF8BAA
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info) => JpegDecoder.TryInspect(data, out info);

    /// <summary>Reads a JPEG's marker segments far enough to describe its frame, including Adobe APP14.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=00AF02
    // Hairs-Human:        PENDING
    public static bool TryReadFrameHeader(ReadOnlySpan<byte> data, out JpegFrameInfo frame, out string? error) =>
        JpegDecoder.TryReadFrameHeader(data, out frame, out error);
}

