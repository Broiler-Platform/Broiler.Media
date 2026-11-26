using System;

namespace Broiler.Media.Containers.Mp3;

internal static class Mp3FrameProbe
{
    // Covers free-format Layer III frames up through 640 kbit/s at the MPEG-1 rates.
    public const int MaxFreeBaseLength = 4096;
    public const int MaxLookahead = 2 * (MaxFreeBaseLength + 1) + Mp3FrameHeader.Size;

    // Broiler-AI:           Origin=AI; IP=Low; Security=High; Resources=ISO/IEC-11172-3; Fingerprint=TBF
    // Broiler-Falsified-If: an ID3 tag without an audio header identifies the source as MP3
    // Broiler-Human:        PENDING
    public static MediaProbeResult Probe(ReadOnlySpan<byte> prefix)
    {
        int start = 0;
        while (Mp3Id3Tag.StartsId3v2(prefix[start..]))
        {
            ReadOnlySpan<byte> tagBytes = prefix[start..];
            if (!Mp3Id3Tag.TryParse(tagBytes, out Mp3Id3Tag tag) || tag.TotalLength > tagBytes.Length)
                return MediaProbeResult.NoMatch(MediaKind.Audio, "No MPEG audio header after the ID3v2 prefix.");

            if (tag.HasFooter &&
                !Mp3Id3Tag.FooterMatches(tagBytes[..Mp3Id3Tag.HeaderSize],
                    tagBytes.Slice(tag.TotalLength - Mp3Id3Tag.HeaderSize, Mp3Id3Tag.HeaderSize)))
            {
                return MediaProbeResult.NoMatch(MediaKind.Audio, "Invalid ID3v2 footer.");
            }

            start += tag.TotalLength;
        }

        MediaProbeResult best = MediaProbeResult.NoMatch(MediaKind.Audio);
        for (int offset = start; offset <= prefix.Length - Mp3FrameHeader.Size; offset++)
        {
            ReadOnlySpan<byte> candidate = prefix[offset..];
            if (!Mp3FrameHeader.TryParse(candidate, out Mp3FrameHeader header))
                continue;

            if (header.FrameLength is int length)
            {
                if (candidate.Length - length >= Mp3FrameHeader.Size)
                {
                    if (TryGetCompatibleHeader(candidate[length..], header, out _))
                        return Match(MediaProbeConfidence.High, offset + length + Mp3FrameHeader.Size);

                    if (!Mp3Id3Tag.StartsTrailingTag(candidate[length..]))
                        continue;
                }

                if (candidate.Length >= length && best.Confidence < MediaProbeConfidence.Medium)
                    best = Match(MediaProbeConfidence.Medium, offset + length);
                else if (offset == start && !best.IsMatch)
                    best = Match(MediaProbeConfidence.Low, offset + Mp3FrameHeader.Size);
            }
            else
            {
                int last = Math.Min(MaxFreeBaseLength + header.Padding, candidate.Length - Mp3FrameHeader.Size);
                for (int next = header.MainDataOffset; next <= last; next++)
                {
                    if (!TryGetFreeSpacing(header, candidate[next..], next, out int third))
                        continue;

                    if (third <= candidate.Length - Mp3FrameHeader.Size)
                    {
                        if (IsFreeFrameAt(candidate[third..], header, next - header.Padding))
                            return Match(MediaProbeConfidence.High, offset + third + Mp3FrameHeader.Size);

                        if (!Mp3Id3Tag.StartsTrailingTag(candidate[third..]))
                            continue;
                    }

                    if (best.Confidence < MediaProbeConfidence.Medium)
                        best = Match(MediaProbeConfidence.Medium, offset + next + Mp3FrameHeader.Size);
                }

                if (offset == start && !best.IsMatch)
                    best = Match(MediaProbeConfidence.Low, offset + Mp3FrameHeader.Size);
            }
        }

        return best;
    }

    public static bool TryGetCompatibleHeader(ReadOnlySpan<byte> bytes, Mp3FrameHeader first, out Mp3FrameHeader next) =>
        Mp3FrameHeader.TryParse(bytes, out next) && first.IsCompatibleWith(next);

    public static bool TryGetFreeSpacing(Mp3FrameHeader first, ReadOnlySpan<byte> bytes, int distance, out int third)
    {
        third = 0;
        int baseLength = distance - first.Padding;
        if (baseLength > MaxFreeBaseLength || distance < first.MainDataOffset ||
            !TryGetCompatibleHeader(bytes, first, out Mp3FrameHeader second) ||
            baseLength + second.Padding < second.MainDataOffset)
        {
            return false;
        }

        third = distance + baseLength + second.Padding;
        return true;
    }

    public static bool IsFreeFrameAt(ReadOnlySpan<byte> bytes, Mp3FrameHeader first, int baseLength) =>
        TryGetCompatibleHeader(bytes, first, out Mp3FrameHeader next) && baseLength + next.Padding >= next.MainDataOffset;

    private static MediaProbeResult Match(MediaProbeConfidence confidence, int bytes) =>
        MediaProbeResult.Match(MediaKind.Audio, confidence, "MP3", "audio/mpeg", bytes);
}
