// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           3
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Video;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=5B5D23
// Hairs-Human:        PENDING
public interface IVideoSession : IAsyncDisposable
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=D40233
    // Hairs-Human:        PENDING
    event EventHandler<VideoSessionEvent>? StateChanged;

    VideoSessionState State { get; }

    VideoStreamInfo StreamInfo { get; }

    TimeSpan Position { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=ED858D
    // Hairs-Human:        PENDING
    ValueTask PlayAsync(CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=961C12
    // Hairs-Human:        PENDING
    ValueTask PauseAsync(CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=132CEE
    // Hairs-Human:        PENDING
    ValueTask SeekAsync(TimeSpan position, CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=F50167
    // Hairs-Human:        PENDING
    ValueTask StopAsync(CancellationToken cancellationToken = default);
}
