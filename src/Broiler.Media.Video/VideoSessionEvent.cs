// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           4
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Video;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=2; Fingerprint=7CE8D4
// Hairs-Human:        PENDING
public sealed class VideoSessionEvent : EventArgs
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=364446
    // Hairs-Human:        PENDING
    public VideoSessionEvent(VideoSessionEventKind kind, VideoSessionState state, TimeSpan position, MediaError? error = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, TimeSpan.Zero);

        Kind = kind;
        State = state;
        Position = position;
        Error = error;
    }

    public VideoSessionEventKind Kind { get; }

    public VideoSessionState State { get; }

    public TimeSpan Position { get; }

    public MediaError? Error { get; }
}
