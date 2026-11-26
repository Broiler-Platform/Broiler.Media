using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

public sealed class MediaCodecCatalog
{
    private readonly ReadOnlyCollection<MediaCodec> _codecs;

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

    public MediaCodec? FindById(MediaCodecId id) => _codecs.FirstOrDefault(codec => codec.Id == id);

    public IReadOnlyList<MediaCodec> GetByKind(MediaKind kind) => Array.AsReadOnly(_codecs.Where(codec => codec.Kind == kind).ToArray());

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
