// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           1
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Video.Windows;

namespace Broiler.Media.Video.MediaFoundation;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=5103B5
// Hairs-Human:        PENDING
internal interface IMediaFoundationMediaEngine : IDisposable
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=0EC489
    // Hairs-Human:        PENDING
    event EventHandler<MediaFoundationMediaEngineEvent>? EventReceived;

    TimeSpan Position { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=6E8579
    // Hairs-Human:        PENDING
    void SetSource(string sourceUri);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=D8E8D0
    // Hairs-Human:        PENDING
    void Load();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=E22349
    // Hairs-Human:        PENDING
    void Play();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=F2ECDA
    // Hairs-Human:        PENDING
    void Pause();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=E73554
    // Hairs-Human:        PENDING
    void Seek(TimeSpan position);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=45D8E7
    // Hairs-Human:        PENDING
    VideoStreamInfo GetStreamInfo();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=F2402E
    // Hairs-Human:        PENDING
    void OnTargetChanged(IHwndVideoOutput target);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=AC8F7F
    // Hairs-Human:        PENDING
    void Shutdown();
}
