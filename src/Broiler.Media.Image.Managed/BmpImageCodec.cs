// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        8/8
// Exempt:           1
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    High
// Criteria:         5/5
// Resource impact:  8/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Media.Image.Managed.Bmp;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=8; CS=8; CL=4; Fingerprint=2637BE
// Hairs-Falsified-If: a BMP whose width times height exceeds options.Limits.MaxImagePixels is decoded instead of refused with LimitExceeded
// Hairs-Human:        PENDING
public sealed class BmpImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.image.bmp.managed"),
        "Broiler managed BMP", MediaKind.Image, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Encode,
        [new MediaFormatDescriptor("BMP", ["image/bmp", "image/x-ms-bmp"], [".bmp"])]);

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=AD94B8
    // Hairs-Human:        PENDING
    public BmpImageCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=8; CL=4; Fingerprint=4D9CDF
    // Hairs-Falsified-If: a prefix that does not begin with the bytes BM is reported as a certain BMP match
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaProbeResult result = BmpDecoder.IsBmp(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "BMP", "image/bmp", 2)
            : MediaProbeResult.NoMatch(MediaKind.Image);

        return ValueTask.FromResult(result);
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=8; CS=8; CL=4; Fingerprint=0A4C2E
    // Hairs-Falsified-If: the returned ImageBuffer has a width or height other than the header width and absolute height
    // Hairs-Human:        PENDING
    public static ImageBuffer Decode(ReadOnlySpan<byte> data) => BmpDecoder.Decode(data);

    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=4; CS=8; CL=4; Fingerprint=583AA4
    // Hairs-Human:        PENDING
    public static byte[] Encode(ImageBuffer buffer) => BmpEncoder.Encode(buffer);

    /// <summary>The CPU half; both public paths reach the image through this.</summary>
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=8; CS=8; CL=4; Fingerprint=EF97E6
    // Hairs-Falsified-If: a BMP whose width times height exceeds options.Limits.MaxImagePixels is decoded instead of refused with LimitExceeded
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options) => ImageSequence.Static(Decode(data));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; CS=8; CL=4; Fingerprint=99DA49
    // Hairs-Human:        PENDING
    public override async ValueTask EncodeAsync(ImageSequence sequence, Stream output,
        ImageEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(output);

        cancellationToken.ThrowIfCancellationRequested();

        if (sequence.IsAnimated)
            throw new NotSupportedException("BMP encoding only supports still images.");

        ImageEncodeOptions effectiveOptions = options ?? new ImageEncodeOptions(ImageEncodeFormat.Bmp);

        if (effectiveOptions.Format != ImageEncodeFormat.Bmp)
            throw new NotSupportedException($"BMP codec cannot encode {effectiveOptions.Format}.");

        byte[] encoded = Encode(sequence.FirstFrame);
        await output.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads what the BMP header declares, decoding nothing.</summary>
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=1; CS=8; CL=4; Fingerprint=FAC0AB
    // Hairs-Falsified-If: a BMP whose DIB header size is below 40 yields image info instead of false
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info) => BmpDecoder.TryInspect(data, out info);
}

