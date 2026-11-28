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
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Image;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=07C3AF
// Hairs-Human:        PENDING
public abstract class ImageCodec : MediaCodec
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=775727
    // Hairs-Human:        PENDING
    protected ImageCodec(MediaCodecDescriptor descriptor) : base(descriptor)
    {
        if (descriptor.Kind != MediaKind.Image)
            throw new ArgumentException("Image codecs must use MediaKind.Image descriptors.", nameof(descriptor));
    }

    /// <summary>
    /// Bytes an inspection may read before giving up. A header is small, but the
    /// markers ahead of it need not be: a JPEG can carry a colour profile or an
    /// EXIF block of some size before its frame header, so this is generous
    /// enough to reach past one and bounded enough that a hostile file cannot
    /// make an inspection read the whole stream.
    /// </summary>
    public const int MaxInspectionBytes = 128 * 1024;

    /// <summary>
    /// Decodes an image already in memory. The CPU half of decoding, with no I/O
    /// in it.
    /// </summary>
    /// <remarks>
    /// This is what a codec implements, and it is why the two public paths below
    /// cannot drift apart: they differ in how the bytes are fetched and in
    /// nothing else, so the admitted modes, the colour handling and the limits
    /// are identical on both by construction rather than by review
    /// (PDF roadmap §6.5).
    /// </remarks>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=86FC8D
    // Hairs-Human:        PENDING
    protected abstract ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options);

    /// <summary>Reads and decodes on the calling thread.</summary>
    /// <remarks>
    /// For a caller that has no async context to return to — a synchronous
    /// pipeline, a console tool. It does sync I/O rather than blocking on the
    /// async path, because blocking on an async read is what deadlocks where
    /// continuations run on one thread.
    /// </remarks>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=0E2820
    // Hairs-Human:        PENDING
    public ImageSequence Decode(MediaInput input, ImageDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new ImageDecodeOptions();
        return DecodeCore(EncodedInputReader.ReadAll(input, options, cancellationToken), options);
    }

    /// <summary>Reads asynchronously, then decodes on the calling thread.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=B1D041
    // Hairs-Human:        PENDING
    public virtual async ValueTask<ImageSequence> DecodeAsync(MediaInput input, ImageDecodeOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new ImageDecodeOptions();
        byte[] data = await EncodedInputReader
            .ReadAllAsync(input, options, cancellationToken)
            .ConfigureAwait(false);
        return DecodeCore(data, options);
    }

    /// <summary>
    /// Reads what <paramref name="data"/>'s header declares about the image,
    /// decoding nothing. Returns false when this codec does not own the bytes, or
    /// when the header is absent, truncated, or self-contradictory.
    /// </summary>
    /// <remarks>
    /// <para>
    /// False is never an error and never throws: a caller inspecting an unknown
    /// blob is asking a question, and "this is not mine" or "this header does not
    /// hold together" are both answers. A codec that cannot inspect its own format
    /// returns false from the default implementation rather than pretending.
    /// </para>
    /// <para>
    /// Implementations read from the start of <paramref name="data"/> and never
    /// allocate in proportion to it.
    /// </para>
    /// </remarks>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=86325D
    // Hairs-Human:        PENDING
    public virtual bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info)
    {
        info = null;
        return false;
    }

    /// <summary>
    /// Reads a bounded prefix of <paramref name="input"/> and inspects it. The
    /// I/O is asynchronous and the parsing is the same code the synchronous
    /// <see cref="TryInspect(ReadOnlySpan{byte}, out ImageInfo?)"/> runs.
    /// </summary>
    /// <returns>The header's contents, or null when it could not be read.</returns>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=3; Fingerprint=46CD87
    // Hairs-Falsified-If: malformed or truncated input to InspectAsync(MediaInput, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<ImageInfo?> InspectAsync(MediaInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        byte[] prefix = new byte[MaxInspectionBytes];
        int read = 0;
        while (read < prefix.Length)
        {
            int got = await input.Stream
                .ReadAsync(prefix.AsMemory(read, prefix.Length - read), cancellationToken)
                .ConfigureAwait(false);

            if (got == 0)
                break;

            read += got;
        }

        return TryInspect(prefix.AsSpan(0, read), out ImageInfo? info) ? info : null;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=3A3137
    // Hairs-Human:        PENDING
    public virtual ValueTask EncodeAsync(ImageSequence sequence, Stream output,
        ImageEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("This image codec does not support encoding.");
    }
}

