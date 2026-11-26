using System;

namespace Broiler.Media.Containers;

internal static class OpusPacketTiming
{
    public static int DurationAt48Khz(ReadOnlySpan<byte> packet, long offset)
    {
        if (packet.IsEmpty)
            throw ContainerStream.Invalid("Empty Opus packet.", offset);
        int toc = packet[0];
        int config = toc >> 3;
        int frames = (toc & 3) switch
        {
            0 => 1,
            3 when packet.Length >= 2 => packet[1] & 63,
            3 => 0,
            _ => 2,
        };
        int frameSamples = config switch
        {
            >= 16 => 120 << (config & 3),
            >= 12 => 480 << (config & 1),
            _ when (config & 3) == 3 => 2880,
            _ => 480 << (config & 3),
        };
        int duration = frames * frameSamples;
        if (duration == 0 || duration > 5760)
            throw ContainerStream.Invalid("Invalid Opus packet duration.", offset);
        return duration;
    }
}
