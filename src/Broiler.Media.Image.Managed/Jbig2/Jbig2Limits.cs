// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   1
// Annotated:        1/1
// Exempt:           4
// Human-reviewed:   0/1
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  0/10 max
// Unverified:       1
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Image.Managed.Jbig2;

/// <summary>
/// The bounds this decoder refuses past, in one place so that a reviewer can see
/// the whole envelope at once.
/// </summary>
/// <remarks>
/// None of these comes from T.88, which sets no such limits: they are this
/// build's answer to a hostile stream. A JBIG2 segment states its own sizes and
/// counts before any of them is checked against the data that must supply them,
/// so a file can ask for a dictionary of four billion symbols in eight bytes. The
/// numbers below are chosen to be far above any real scanned page and far below
/// anything that costs the process its memory.
/// </remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=0; CS=9; CL=2; Fingerprint=56B1F2
// Hairs-Falsified-If: a limit here admits more than its consumer can index, as when MaxSymbols needs more identifier bits than MaxSymbolCodeLength allows
// Hairs-Human:        PENDING
public static class Jbig2Limits
{
    /// <summary>Symbols one dictionary may define, and one region may refer to.</summary>
    public const int MaxSymbols = 100_000;

    /// <summary>Bits in a symbol identifier, which bounds the ID decoder's contexts.</summary>
    public const int MaxSymbolCodeLength = 17;

    /// <summary>Rows or columns in one symbol.</summary>
    public const int MaxSymbolExtent = 8192;

    /// <summary>Symbol instances one text region may place.</summary>
    public const int MaxInstances = 1_000_000;
}
