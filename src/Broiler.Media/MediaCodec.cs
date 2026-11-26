using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

public abstract class MediaCodec(MediaCodecDescriptor descriptor)
{
    public MediaCodecDescriptor Descriptor { get; } = descriptor ?? throw new ArgumentNullException(nameof(descriptor));

    public MediaCodecId Id => Descriptor.Id;

    public MediaKind Kind => Descriptor.Kind;

    public abstract ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reports whether this codec can decode packets for a demuxed track with the given codec identifier and configuration.</summary>
    public virtual MediaTrackSupportResult ProbeTrack(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (Kind != kind || (Descriptor.Capabilities & MediaCodecCapabilities.Decode) == 0)
            return MediaTrackSupportResult.UnsupportedCodec();

        foreach (MediaFormatDescriptor format in Descriptor.Formats)
        {
            foreach (string supported in format.CodecIds)
            {
                if (string.Equals(supported, codecId, StringComparison.OrdinalIgnoreCase))
                    return MediaTrackSupportResult.Supported();
            }
        }

        return MediaTrackSupportResult.UnsupportedCodec();
    }
}

