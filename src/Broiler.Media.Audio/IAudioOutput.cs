// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          None
// Security risk:    High
// Criteria:         2/2
// Resource impact:  3/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Audio;

// Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=None; Security=High; Resources=3; CS=8; CL=2; Fingerprint=53DBA6
// Hairs-Falsified-If: an implementation accepts WriteAsync after CompleteAsync or FailAsync and plays the late buffer
// Hairs-Human:        PENDING
public interface IAudioOutput : IMediaOutput
{
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=3; CS=8; CL=2; Fingerprint=3F4471
    // Hairs-Falsified-If: an implementation reads more than FrameCount times BytesPerFrame bytes of Samples when handing a buffer to a native device
    // Hairs-Human:        PENDING
    ValueTask WriteAsync(AudioBuffer buffer, CancellationToken cancellationToken = default);
}

