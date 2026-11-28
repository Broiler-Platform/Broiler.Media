// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   0
// Annotated:        0/0
// Exempt:           18
// Human-reviewed:   0/0
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       0
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Video.MediaFoundation;

internal enum MediaFoundationMediaEngineEventKind : uint
{
    LoadStart = 1,
    Error = 5,
    Play = 8,
    Pause = 9,
    LoadedMetadata = 10,
    Playing = 13,
    Seeking = 16,
    Seeked = 17,
    Ended = 19,
    DurationChange = 21,
    VolumeChange = 22,
    FormatChange = 1000,
    BufferingStarted = 1005,
    BufferingEnded = 1006,
    FirstFrameReady = 1009,
    ResourceLost = 1012,
    StreamRenderingError = 1014,
}
