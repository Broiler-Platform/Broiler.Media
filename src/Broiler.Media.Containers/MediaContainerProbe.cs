using System;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Containers;

public enum MediaContainerFormat
{
    Unknown,
    Riff,
    Wave,
    WebP,
    IsoBmff,
    Ebml,
    Matroska,
    WebM,
    Ogg,
    Mp3,
    Flac,
}

/// <summary>Identifies framing from content without reading a stream or selecting a decoder.</summary>
public static class MediaContainerProbe
{
    private const uint EbmlHeader = 0x1a45dfa3;
    private const uint DocType = 0x4282;
    private static readonly FourCc Wave = FourCc.FromBytes("WAVE"u8);
    private static readonly FourCc WebP = FourCc.FromBytes("WEBP"u8);

    /// <summary>Examines at most the configured probe and encoded-byte limits.</summary>
    /// <remarks>Identification does not establish which tracks or codecs the source contains.</remarks>
    public static MediaContainerFormat Detect(ReadOnlySpan<byte> prefix, MediaLimits? limits = null)
    {
        MediaLimits effectiveLimits = limits ?? MediaLimits.Default;
        prefix = prefix[..(int)Math.Min(prefix.Length, Math.Min(effectiveLimits.MaxProbeBytes, effectiveLimits.MaxEncodedBytes))];

        if (RiffReader.TryProbeFormType(prefix, out FourCc formType))
        {
            if (formType == Wave)
                return MediaContainerFormat.Wave;
            if (formType == WebP)
                return MediaContainerFormat.WebP;

            return MediaContainerFormat.Riff;
        }

        if (IsoBmffReader.TryProbeFileType(prefix, out _, out _))
            return MediaContainerFormat.IsoBmff;

        if (prefix.Length >= 4 && BinaryPrimitives.ReadUInt32BigEndian(prefix) == EbmlHeader)
            return DetectEbml(prefix);

        if (OggPageReader.HasPageHeader(prefix))
            return MediaContainerFormat.Ogg;

        if (FlacMetadataReader.HasInitialHeader(prefix))
            return MediaContainerFormat.Flac;

        return Mp3FrameReader.Probe(prefix).Confidence >= MediaProbeConfidence.Medium
            ? MediaContainerFormat.Mp3
            : MediaContainerFormat.Unknown;
    }

    /// <summary>
    /// Peeks a bounded prefix from <paramref name="input"/> without consuming seekable position
    /// and identifies the container format using content and source hints.
    /// </summary>
    public static async ValueTask<MediaContainerFormat> DetectAsync(MediaInput input, MediaLimits? limits = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        MediaLimits effectiveLimits = limits ?? MediaLimits.Default;
        int probeLength = (int)Math.Min(effectiveLimits.MaxProbeBytes, effectiveLimits.MaxEncodedBytes);
        ReadOnlyMemory<byte> prefix = await input.PeekPrefixAsync(probeLength, cancellationToken).ConfigureAwait(false);
        MediaContainerFormat detected = Detect(prefix.Span, effectiveLimits);
        if (detected == MediaContainerFormat.Unknown && Mp3FrameReader.Probe(prefix.Span, input.Hints).IsMatch)
            return MediaContainerFormat.Mp3;

        return detected;
    }

    private static MediaContainerFormat DetectEbml(ReadOnlySpan<byte> prefix)
    {
        if (!EbmlElementHeader.TryParse(prefix, out EbmlElementHeader root) ||
            root.Id != EbmlHeader || root.PayloadLength is not long remaining)
            return MediaContainerFormat.Unknown;

        prefix = prefix[root.HeaderLength..];
        while (remaining > 0 && !prefix.IsEmpty)
        {
            ReadOnlySpan<byte> available = prefix[..(int)Math.Min(prefix.Length, remaining)];
            if (!EbmlElementHeader.TryParse(available, out EbmlElementHeader child) ||
                child.PayloadLength is not long length || length > remaining - child.HeaderLength ||
                length > available.Length - child.HeaderLength)
                break;

            if (child.Id == DocType)
            {
                ReadOnlySpan<byte> documentType = available.Slice(child.HeaderLength, (int)length).TrimEnd((byte)0);
                if (documentType.SequenceEqual("matroska"u8))
                    return MediaContainerFormat.Matroska;
                if (documentType.SequenceEqual("webm"u8))
                    return MediaContainerFormat.WebM;

                break;
            }

            int total = child.HeaderLength + (int)length;
            remaining -= total;
            prefix = prefix[total..];
        }

        return MediaContainerFormat.Ebml;
    }
}
