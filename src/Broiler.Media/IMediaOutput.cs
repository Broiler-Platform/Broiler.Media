// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=E3243A
// Hairs-Human:        PENDING
public interface IMediaOutput
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=31DBDC
    // Hairs-Human:        PENDING
    ValueTask CompleteAsync(CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=99853E
    // Hairs-Human:        PENDING
    ValueTask FailAsync(MediaError error, CancellationToken cancellationToken = default);
}

