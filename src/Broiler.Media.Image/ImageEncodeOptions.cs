// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           2
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Image;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=6C22DA
// Hairs-Human:        PENDING
public sealed class ImageEncodeOptions
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=D862D2
    // Hairs-Human:        PENDING
    public ImageEncodeOptions(ImageEncodeFormat format = ImageEncodeFormat.Png, int quality = 100)
    {
        if (quality is < 1 or > 100)
            throw new System.ArgumentOutOfRangeException(nameof(quality));

        Format = format;
        Quality = quality;
    }

    public ImageEncodeFormat Format { get; }

    public int Quality { get; }
}

