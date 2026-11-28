// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        7/7
// Exempt:           2
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=A9A2FD
// Hairs-Human:        PENDING
public sealed class MediaCodecCatalog
{
    private readonly ReadOnlyCollection<MediaCodec> _codecs;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=B51B7C
    // Hairs-Human:        PENDING
    public MediaCodecCatalog(IEnumerable<MediaCodec> codecs)
    {
        ArgumentNullException.ThrowIfNull(codecs);

        MediaCodec[] codecArray = [.. codecs];
        HashSet<MediaCodecId> ids = [];

        foreach (MediaCodec codec in codecArray)
        {
            if (!ids.Add(codec.Id))
                throw new ArgumentException($"Duplicate media codec id '{codec.Id}'.", nameof(codecs));
        }

        _codecs = Array.AsReadOnly(codecArray);
    }

    public IReadOnlyList<MediaCodec> Codecs => _codecs;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=EA8CBB
    // Hairs-Human:        PENDING
    public MediaCodec? FindById(MediaCodecId id) => _codecs.FirstOrDefault(codec => codec.Id == id);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=D14DAC
    // Hairs-Human:        PENDING
    public IReadOnlyList<MediaCodec> GetByKind(MediaKind kind) => Array.AsReadOnly(_codecs.Where(codec => codec.Kind == kind).ToArray());

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=B74C9D
    // Hairs-Human:        PENDING
    public async ValueTask<MediaCodecMatch?> SelectAsync(MediaKind kind, MediaInput input,
        MediaProbeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        MediaProbeOptions effectiveOptions = options ?? MediaProbeOptions.Default;
        ReadOnlyMemory<byte> prefix =
            await input.ReadProbePrefixAsync(effectiveOptions.Limits.MaxProbeBytes, cancellationToken).ConfigureAwait(false);
        var request = new MediaProbeRequest(prefix, input.Hints, effectiveOptions.Limits);

        MediaCodecMatch? best = null;

        foreach (MediaCodec codec in _codecs)
        {
            if (codec.Kind != kind)
                continue;

            cancellationToken.ThrowIfCancellationRequested();

            MediaProbeResult result = await codec.ProbeAsync(request, cancellationToken).ConfigureAwait(false);
            if (result.Kind != kind)
                throw new InvalidOperationException($"Codec '{codec.Id}' returned a {result.Kind} probe for a {kind} request.");

            if (!result.IsMatch)
                continue;

            if (best is null || result.Confidence > best.Result.Confidence)
                best = new MediaCodecMatch(codec, result);
        }

        return best;
    }

    /// <summary>Selects the first registered codec capable of decoding a demuxed track.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=FAA88E
    // Hairs-Human:        PENDING
    public MediaTrackCodecMatch? SelectForTrack(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        foreach (MediaCodec codec in _codecs)
        {
            if (codec.Kind != kind)
                continue;

            MediaTrackSupportResult result = codec.ProbeTrack(kind, codecId, codecConfiguration);
            if (result.IsSupported)
                return new MediaTrackCodecMatch(codec, result);
        }

        return null;
    }

    /// <summary>Evaluates registered codecs of the track's kind and reports codec vs. configuration availability.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=13C093
    // Hairs-Human:        PENDING
    public MediaTrackSupportResult InspectTrackSupport(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        MediaTrackSupportResult? configurationMismatch = null;
        foreach (MediaCodec codec in _codecs)
        {
            if (codec.Kind != kind)
                continue;

            MediaTrackSupportResult result = codec.ProbeTrack(kind, codecId, codecConfiguration);
            if (result.IsSupported)
                return result;

            if (result.Status == MediaTrackSupportStatus.UnsupportedConfiguration && configurationMismatch is null)
                configurationMismatch = result;
        }

        return configurationMismatch ??
               MediaTrackSupportResult.UnsupportedCodec($"No registered {kind} decoder supports codec '{codecId}'.");
    }
}
