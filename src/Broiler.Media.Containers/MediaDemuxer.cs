// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        8/8
// Exempt:           9
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Containers;

/// <summary>Distinguishes container recognition from demux support for an input stream.</summary>
public enum ContainerRecognitionStatus
{
    /// <summary>The input prefix does not match a recognized container format.</summary>
    Unrecognized,

    /// <summary>The container framing is recognized, but no packet demuxer supports this container type.</summary>
    RecognizedWithoutDemuxer,

    /// <summary>The container is recognized, but its tracks or profile use unsupported features.</summary>
    RecognizedUnsupportedContent,

    /// <summary>The container is recognized and can be demuxed into tracks and packets.</summary>
    DemuxSupported,
}

/// <summary>Distinguishes track discovery from decoder availability for a demuxed track.</summary>
public enum TrackDecoderStatus
{
    /// <summary>A registered decoder supports the track's codec identifier and configuration.</summary>
    Available,

    /// <summary>No registered decoder supports the track's media kind and codec identifier.</summary>
    NoDecoderAvailable,

    /// <summary>A decoder matches the codec identifier, but the track configuration is unsupported.</summary>
    UnsupportedConfiguration,
}

/// <summary>Decoder selection outcome for a single demuxed track.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=28717B
// Hairs-Human:        PENDING
public sealed record TrackDecoderSelection(DemuxTrack Track, TrackDecoderStatus Status,
    MediaCodec? Decoder, string? Diagnostic = null);

/// <summary>Capability report separating container recognition, demuxing, seeking, and per-track decoders.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A522FB
// Hairs-Human:        PENDING
public sealed record ContainerCapabilityReport(MediaContainerFormat ContainerFormat,
    ContainerRecognitionStatus ContainerStatus, bool CanSeek,
    IReadOnlyList<TrackDecoderSelection> Tracks, string? Diagnostic = null);

/// <summary>Opens demux readers and evaluates container and decoder capabilities.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E94A4D
// Hairs-Human:        PENDING
public static class MediaDemuxer
{
    /// <summary>Probes <paramref name="input"/> and opens a matching demux reader.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=C840CD
    // Hairs-Human:        PENDING
    public static async ValueTask<IDemuxReader> OpenAsync(MediaInput input, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        MediaContainerFormat format = await MediaContainerProbe
            .DetectAsync(input, mediaLimits, cancellationToken).ConfigureAwait(false);
        return await OpenAsync(input.Stream, format, mediaLimits, demuxLimits, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Opens a demux reader for a known <paramref name="format"/> starting at the stream's current position.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=36874D
    // Hairs-Human:        PENDING
    public static async ValueTask<IDemuxReader> OpenAsync(Stream stream, MediaContainerFormat format,
        MediaLimits? mediaLimits = null, DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();

        return format switch
        {
            MediaContainerFormat.IsoBmff => await Mp4DemuxReader.OpenAsync(stream, mediaLimits, demuxLimits, cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Ogg => await OggDemuxReader.OpenAsync(stream, mediaLimits, demuxLimits, cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Matroska or MediaContainerFormat.WebM => await MatroskaDemuxReader.OpenAsync(stream, mediaLimits, demuxLimits, cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Flac => await FlacDemuxReader.OpenAsync(stream, mediaLimits, demuxLimits, cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Mp3 => await Mp3DemuxReader.OpenAsync(stream, mediaLimits, cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Wave => await WaveDemuxReader.OpenAsync(stream, mediaLimits, demuxLimits, cancellationToken: cancellationToken).ConfigureAwait(false),
            MediaContainerFormat.Riff or MediaContainerFormat.WebP or MediaContainerFormat.Ebml =>
                throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat,
                    $"Container format '{format}' is recognized, but packet demuxing is not supported for this container.")),
            _ => throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat,
                "Unrecognized or unsupported container format.")),
        };
    }

    /// <summary>Matches a single demuxed track against decoders registered in <paramref name="catalog"/>.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=BE75D0
    // Hairs-Human:        PENDING
    public static TrackDecoderSelection SelectDecoder(MediaCodecCatalog? catalog, DemuxTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (catalog is null)
        {
            return new TrackDecoderSelection(track, TrackDecoderStatus.NoDecoderAvailable, null,
                $"No codec catalog was provided for {track.Kind} codec '{track.CodecId}'.");
        }

        MediaTrackCodecMatch? match = catalog.SelectForTrack(track.Kind, track.CodecId, track.CodecConfiguration);
        if (match is not null)
            return new TrackDecoderSelection(track, TrackDecoderStatus.Available, match.Codec, match.Result.Diagnostic);

        MediaTrackSupportResult assessment = catalog.InspectTrackSupport(track.Kind, track.CodecId, track.CodecConfiguration);
        TrackDecoderStatus status = assessment.Status == MediaTrackSupportStatus.UnsupportedConfiguration
            ? TrackDecoderStatus.UnsupportedConfiguration
            : TrackDecoderStatus.NoDecoderAvailable;
        return new TrackDecoderSelection(track, status, null, assessment.Diagnostic);
    }

    /// <summary>Evaluates container recognition, demuxing, seeking, and per-track decoder availability for an already-open reader.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=9234B6
    // Hairs-Falsified-If: malformed or truncated input to InspectCapabilities(MediaContainerFormat, IDemuxReader, MediaCodecCatalog?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public static ContainerCapabilityReport InspectCapabilities(MediaContainerFormat format, IDemuxReader reader,
        MediaCodecCatalog? catalog = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var tracks = new TrackDecoderSelection[reader.Tracks.Count];
        for (int i = 0; i < reader.Tracks.Count; i++)
            tracks[i] = SelectDecoder(catalog, reader.Tracks[i]);

        bool canSeek = reader is ISeekableDemuxReader { CanSeek: true };
        return new ContainerCapabilityReport(format, ContainerRecognitionStatus.DemuxSupported, canSeek,
            Array.AsReadOnly(tracks));
    }

    /// <summary>
    /// Inspects container recognition, demux support, and per-track decoder availability.
    /// Seekable streams are restored to their starting position.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=A5CBF0
    // Hairs-Human:        PENDING
    public static async ValueTask<ContainerCapabilityReport> InspectCapabilitiesAsync(MediaInput input,
        MediaCodecCatalog? catalog = null, MediaLimits? mediaLimits = null, DemuxLimits? demuxLimits = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        MediaContainerFormat format = await MediaContainerProbe
            .DetectAsync(input, mediaLimits, cancellationToken).ConfigureAwait(false);
        if (format == MediaContainerFormat.Unknown)
        {
            return new ContainerCapabilityReport(format, ContainerRecognitionStatus.Unrecognized, false,
                Array.Empty<TrackDecoderSelection>(), "Input prefix did not match a recognized container format.");
        }

        if (format is MediaContainerFormat.Riff or MediaContainerFormat.WebP or MediaContainerFormat.Ebml)
        {
            return new ContainerCapabilityReport(format, ContainerRecognitionStatus.RecognizedWithoutDemuxer, false,
                Array.Empty<TrackDecoderSelection>(),
                $"Container format '{format}' is recognized, but packet demuxing is not supported for this container.");
        }

        long? origin = input.Stream.CanSeek ? input.Stream.Position : null;
        try
        {
            IDemuxReader reader = await OpenAsync(input.Stream, format, mediaLimits, demuxLimits, cancellationToken)
                .ConfigureAwait(false);
            return InspectCapabilities(format, reader, catalog);
        }
        catch (MediaException ex) when (ex.Error.Code == MediaErrorCode.UnsupportedFormat)
        {
            return new ContainerCapabilityReport(format, ContainerRecognitionStatus.RecognizedUnsupportedContent, false,
                Array.Empty<TrackDecoderSelection>(), ex.Error.Message);
        }
        finally
        {
            if (origin is long position)
                input.Stream.Position = position;
        }
    }
}
