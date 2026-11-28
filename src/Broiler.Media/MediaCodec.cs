// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           3
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=5B51D8
// Hairs-Human:        PENDING
public abstract class MediaCodec(MediaCodecDescriptor descriptor)
{
    public MediaCodecDescriptor Descriptor { get; } = descriptor ?? throw new ArgumentNullException(nameof(descriptor));

    public MediaCodecId Id => Descriptor.Id;

    public MediaKind Kind => Descriptor.Kind;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=A7A921
    // Hairs-Human:        PENDING
    public abstract ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reports whether this codec can decode packets for a demuxed track with the given codec identifier and configuration.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=8DE400
    // Hairs-Human:        PENDING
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

