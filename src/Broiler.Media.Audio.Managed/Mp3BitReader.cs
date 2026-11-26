using System;

namespace Broiler.Media.Audio.Managed;

// Layer III bits are MSB-first. The upper bound can fall inside a byte.
internal ref struct Mp3BitReader(ReadOnlySpan<byte> data, int start, int length, long frameOffset)
{
    private readonly ReadOnlySpan<byte> _data = data;
    private int _position = start;
    private readonly int _end = start + length;

    public readonly int Remaining => _end - _position;

    public int Read(int count)
    {
        if (count > Remaining)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "MP3 data exceeds its bit budget.", byteOffset: frameOffset));

        int value = PeekPadded(count);
        _position += count;
        return value;
    }

    // A prefix lookup may ask for more bits than the actual codeword uses.
    // Zero-fill its lookahead and check the selected codeword before consuming.
    public readonly int PeekPadded(int count)
    {
        int readable = Math.Min(count, Remaining);
        int end = _position + readable;
        int value = 0;
        for (int position = _position; position < end;)
        {
            int availableInByte = 8 - (position & 7);
            int take = Math.Min(availableInByte, end - position);
            int next = (_data[position >> 3] >> (availableInByte - take)) & ((1 << take) - 1);
            value = (value << take) | next;
            position += take;
        }

        return value << (count - readable);
    }
}
