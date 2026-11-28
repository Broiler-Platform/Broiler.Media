// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   0
// Annotated:        0/0
// Exempt:           4
// Human-reviewed:   0/0
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       0
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Video.Windows;

/// <summary>
/// The kind of change reported by an <see cref="IHwndVideoOutput"/> when the window it
/// presents into is resized, shown/hidden, or destroyed by its owner.
/// </summary>
public enum HwndVideoTargetChangeKind
{
    Resized,
    VisibilityChanged,
    Destroyed,
}
