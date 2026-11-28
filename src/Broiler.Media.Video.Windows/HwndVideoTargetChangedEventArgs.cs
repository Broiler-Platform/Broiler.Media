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
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Video.Windows;

/// <summary>
/// Notifies a borrower (e.g. a Media Foundation video session) that the HWND-backed
/// presentation target behind an <see cref="IHwndVideoOutput"/> changed size, visibility,
/// or was destroyed by its owner.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=2CB774
// Hairs-Human:        PENDING
public sealed class HwndVideoTargetChangedEventArgs : EventArgs
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=9C8C24
    // Hairs-Human:        PENDING
    public HwndVideoTargetChangedEventArgs(HwndVideoTargetChangeKind kind, int width, int height, bool isVisible)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);

        Kind = kind;
        Width = width;
        Height = height;
        IsVisible = isVisible;
    }

    public HwndVideoTargetChangeKind Kind { get; }

    public int Width { get; }

    public int Height { get; }

    public bool IsVisible { get; }
}
