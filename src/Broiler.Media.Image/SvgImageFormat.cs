// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           1
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Xml;

namespace Broiler.Media.Image;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=606113
// Hairs-Human:        PENDING
internal static class SvgImageFormat
{
    internal const string MediaType = "image/svg+xml";

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=2; Fingerprint=20D7E1
    // Hairs-Human:        PENDING
    internal static bool Matches(ReadOnlySpan<byte> prefix)
    {
        if (!CanStartXml(prefix))
            return false;

        try
        {
            using var stream = new MemoryStream(prefix.ToArray(), writable: false);
            using XmlReader reader = Open(stream);
            return MoveToRoot(reader);
        }
        catch (Exception error) when (IsXmlReadError(error))
        {
            return false;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=2; Fingerprint=5790F5
    // Hairs-Human:        PENDING
    internal static XmlReader Open(Stream stream) => XmlReader.Create(stream, new XmlReaderSettings
    {
        // SVG 1.1 files can carry a DOCTYPE. Skip it without loading or expanding entities.
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
    });

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=4014B4
    // Hairs-Human:        PENDING
    internal static bool MoveToRoot(XmlReader reader) =>
        reader.MoveToContent() == XmlNodeType.Element &&
        reader.LocalName == "svg" &&
        reader.NamespaceURI is "" or "http://www.w3.org/2000/svg";

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=967D25
    // Hairs-Human:        PENDING
    internal static bool IsXmlReadError(Exception error) =>
        error is XmlException or ArgumentException or NotSupportedException;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=2; Fingerprint=73ABB1
    // Hairs-Human:        PENDING
    private static bool CanStartXml(ReadOnlySpan<byte> prefix)
    {
        if (prefix.StartsWith("\uFEFF"u8))
            prefix = prefix[3..];
        else if (prefix.StartsWith<byte>([0xff, 0xfe]) || prefix.StartsWith<byte>([0xfe, 0xff]))
            return true;

        foreach (byte value in prefix)
        {
            if (value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
                continue;

            return value is (byte)'<' or 0;
        }

        return false;
    }
}
