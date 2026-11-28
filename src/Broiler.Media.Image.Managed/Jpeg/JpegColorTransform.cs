// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   0
// Annotated:        0/0
// Exempt:           3
// Human-reviewed:   0/0
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       0
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Image.Managed.Jpeg;

/// <summary>
/// How a three-component JPEG's samples are to be read.
/// </summary>
/// <remarks>
/// <para>
/// A JPEG does not say what its three channels mean in the frame header; the
/// convention is that they are YCbCr, and an Adobe <c>APP14</c> marker can
/// declare otherwise. The decoder cannot resolve that on its own in every case —
/// a container can carry its own declaration that disagrees with the marker — so
/// the answer is passed in rather than guessed at here.
/// </para>
/// <para>
/// Grayscale frames have one channel and nothing to convert, so this does not
/// apply to them.
/// </para>
/// </remarks>
public enum JpegColorTransform
{
    /// <summary>
    /// The three channels are YCbCr and are converted to RGB. The format's
    /// default, and what almost every JPEG means.
    /// </summary>
    YCbCr,

    /// <summary>
    /// The three channels are already RGB and are taken as they are. Converting
    /// these would report colours the image does not contain.
    /// </summary>
    None,
}
