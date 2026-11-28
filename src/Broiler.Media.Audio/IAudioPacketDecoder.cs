// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           1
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

namespace Broiler.Media.Audio;

/// <summary>Decodes demuxed audio packets for a single track into <see cref="AudioBuffer"/> outputs.</summary>
/// <remarks>Callers serialize operations and invoke <see cref="CompleteAsync"/> after the final packet.</remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=35D4FB
// Hairs-Human:        PENDING
public interface IAudioPacketDecoder : IDisposable
{
    /// <summary>Format and output representation of the decoded PCM buffers.</summary>
    AudioStreamInfo StreamInfo { get; }

    /// <summary>Decodes one encoded packet and writes PCM buffers to <paramref name="output"/>.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=E32111
    // Hairs-Human:        PENDING
    ValueTask DecodePacketAsync(ReadOnlyMemory<byte> payload, TimeSpan? timestamp, IAudioOutput output,
        CancellationToken cancellationToken = default);

    /// <summary>Flushes any buffered state and completes <paramref name="output"/>.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=DBF499
    // Hairs-Human:        PENDING
    ValueTask CompleteAsync(IAudioOutput output, CancellationToken cancellationToken = default);
}
