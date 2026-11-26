namespace Broiler.Media.Containers;

internal static class MediaBoxLayout
{
    public static bool TryResolve(ulong size, bool extendsToEnd, int headerLength, long? available, out long? length)
    {
        length = extendsToEnd ? available : size <= long.MaxValue ? (long)size : null;
        return length is long known
            ? known >= headerLength && (available is null || known <= available)
            : extendsToEnd;
    }
}
