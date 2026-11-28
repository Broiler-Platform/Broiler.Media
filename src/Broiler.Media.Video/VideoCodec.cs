// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           0
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Video;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=30B917
// Hairs-Human:        PENDING
public abstract class VideoCodec : MediaCodec
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=3637C0
    // Hairs-Human:        PENDING
    protected VideoCodec(MediaCodecDescriptor descriptor) : base(descriptor)
    {
        if (descriptor.Kind != MediaKind.Video)
            throw new ArgumentException("Video codecs must use MediaKind.Video descriptors.", nameof(descriptor));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=3; Fingerprint=25F027
    // Hairs-Human:        PENDING
    public abstract ValueTask<VideoStreamInfo> GetInfoAsync(MediaInput input,
        VideoDecodeOptions? options = null, CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=88062D
    // Hairs-Human:        PENDING
    public abstract ValueTask<IVideoSession> OpenSessionAsync(MediaInput input, IVideoOutput output, 
        VideoSessionOptions? options = null, CancellationToken cancellationToken = default);
}

