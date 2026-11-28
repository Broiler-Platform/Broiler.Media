// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  1/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Collections.Generic;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=7C0D7E
// Hairs-Human:        PENDING
public static class ManagedAudioCodecs
{
    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=3D86CB
    // Hairs-Human:        PENDING
    public static IReadOnlyList<AudioCodec> CreateCodecs() => [new WaveAudioCodec(), new Mp3AudioCodec(), new FlacAudioCodec()];
}
