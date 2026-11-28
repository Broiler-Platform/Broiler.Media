// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           1
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Media.Image.Managed.Webp;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DCC52C
// Hairs-Human:        PENDING
public sealed class WebpImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.image.webp.managed"), "Broiler managed WebP",
        MediaKind.Image, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Encode | MediaCodecCapabilities.Animation,
        [new MediaFormatDescriptor("WebP", ["image/webp"], [".webp"])]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B11199
    // Hairs-Human:        PENDING
    public WebpImageCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F9FCDF
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaProbeResult result = WebpDecoder.IsWebp(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "WebP", "image/webp", 12)
            : MediaProbeResult.NoMatch(MediaKind.Image);

        return ValueTask.FromResult(result);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=7EA8F4
    // Hairs-Human:        PENDING
    public ImageBuffer Decode(ReadOnlySpan<byte> data) => WebpDecoder.Decode(data);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=5060CF
    // Hairs-Human:        PENDING
    public ImageSequence DecodeAnimation(ReadOnlySpan<byte> data) => WebpDecoder.DecodeAnimation(data);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F6950F
    // Hairs-Human:        PENDING
    public static byte[] Encode(ImageBuffer buffer) => WebpEncoder.Encode(buffer);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=92A1FC
    // Hairs-Human:        PENDING
    public static byte[] EncodeAnimation(ImageSequence sequence) => WebpEncoder.EncodeAnimation(sequence);

    /// <summary>The CPU half; both public paths reach the image through this.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=DB4BFC
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options) =>
        options.PreserveAnimation ? DecodeAnimation(data) : ImageSequence.Static(Decode(data));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B1E4E8
    // Hairs-Human:        PENDING
    public override async ValueTask EncodeAsync(ImageSequence sequence, Stream output,
        ImageEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(output);

        cancellationToken.ThrowIfCancellationRequested();

        ImageEncodeOptions effectiveOptions = options ?? new ImageEncodeOptions(ImageEncodeFormat.WebP);
        if (effectiveOptions.Format != ImageEncodeFormat.WebP)
            throw new NotSupportedException($"WebP codec cannot encode {effectiveOptions.Format}.");

        byte[] encoded = sequence.IsAnimated ? EncodeAnimation(sequence) : Encode(sequence.FirstFrame);
        await output.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads what the WebP header declares, decoding nothing.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=7D201A
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info) => WebpDecoder.TryInspect(data, out info);
}

