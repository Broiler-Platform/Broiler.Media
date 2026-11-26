namespace Broiler.Media.Containers;

internal static class RiffChunkLayout
{
    public static bool TryGetNext(long payloadOffset, long size, long payloadBoundary, long paddingBoundary, out long next)
    {
        next = 0;
        if (size < 0 || payloadOffset < 0 || payloadOffset > payloadBoundary || size > payloadBoundary - payloadOffset)
            return false;
        long end = payloadOffset + size;
        long padding = size & 1;
        if (end > paddingBoundary || padding > paddingBoundary - end)
            return false;
        next = end + padding;
        return true;
    }
}
