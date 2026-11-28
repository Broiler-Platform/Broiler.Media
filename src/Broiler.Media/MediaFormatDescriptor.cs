// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           4
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=032B7F
// Hairs-Human:        PENDING
public sealed class MediaFormatDescriptor
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=8A9DC9
    // Hairs-Human:        PENDING
    public MediaFormatDescriptor(string name, IEnumerable<string>? mimeTypes = null,
        IEnumerable<string>? fileExtensions = null, IEnumerable<string>? codecIds = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A media format name cannot be empty.", nameof(name));

        Name = name;
        MimeTypes = NormalizeList(mimeTypes, nameof(mimeTypes));
        FileExtensions = NormalizeList(fileExtensions, nameof(fileExtensions));
        CodecIds = NormalizeList(codecIds, nameof(codecIds));
    }

    public string Name { get; }

    public IReadOnlyList<string> MimeTypes { get; }

    public IReadOnlyList<string> FileExtensions { get; }

    /// <summary>Stable demux track codec identifiers handled by this format.</summary>
    public IReadOnlyList<string> CodecIds { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=30E34A
    // Hairs-Human:        PENDING
    private static ReadOnlyCollection<string> NormalizeList(IEnumerable<string>? values, string parameterName)
    {
        if (values is null)
            return Array.AsReadOnly(Array.Empty<string>());

        string[] normalized = [.. values
            .Select(value =>
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Format descriptors cannot contain empty values.", parameterName);

                return value.Trim();
            }).Distinct(StringComparer.OrdinalIgnoreCase)];

        return Array.AsReadOnly(normalized);
    }
}

