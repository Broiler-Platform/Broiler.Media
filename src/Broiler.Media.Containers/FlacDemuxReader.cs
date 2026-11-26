using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

internal sealed class FlacFrameTimeline(FlacStreamInfo streamInfo, bool allowNonzeroStart)
{
    private bool? _variable;
    private int _fixedSize;
    private bool _shortBlock;
    public long NextSample { get; private set; }

    public long Accept(FlacFrameLayout frame, long offset)
    {
        bool first = _variable is null;
        if (first)
        {
            _variable = frame.VariableBlockSize;
            _fixedSize = frame.Number == 0 ? frame.Samples : streamInfo.MaximumBlockSize;
        }
        long start = frame.VariableBlockSize ? frame.Number : frame.Number * _fixedSize;
        long end = start + frame.Samples;
        if (frame.VariableBlockSize != _variable || _shortBlock ||
            ((!first || !allowNonzeroStart) && start != NextSample) ||
            (!frame.VariableBlockSize && frame.Samples > _fixedSize) ||
            (streamInfo.TotalSamples != 0 && end > streamInfo.TotalSamples))
            throw FlacFrameParser.Invalid("Invalid or discontinuous FLAC frame sample position.", offset);
        _shortBlock = frame.Samples < streamInfo.MinimumBlockSize ||
            (!frame.VariableBlockSize && frame.Samples < _fixedSize);
        NextSample = end;
        return start;
    }

    public void ValidateEnd(long offset)
    {
        if (streamInfo.TotalSamples != 0 && NextSample != streamInfo.TotalSamples)
            throw FlacFrameParser.Invalid("FLAC stream ended before its declared sample count.", offset);
    }
}

internal sealed class FlacDemuxReader : IDemuxReader
{
    private readonly ContainerStream _input;
    private readonly FlacFrameTimeline _timeline;
    private readonly int _maximum;
    private byte[] _buffer = [];
    private int _start, _count;
    private bool _eof;

    private FlacDemuxReader(ContainerStream input, FlacStreamMetadata metadata, byte[] configuration, DemuxLimits limits)
    {
        _input = input;
        Metadata = metadata;
        FlacStreamInfo info = metadata.StreamInfo;
        _timeline = new FlacFrameTimeline(info, allowNonzeroStart: false);
        _maximum = Math.Min(limits.MaxPendingPacketBytes, info.MaximumFrameSize == 0 ? 0xffffff : info.MaximumFrameSize);
        Tracks = Array.AsReadOnly(new[]
        {
            new DemuxTrack(new DemuxTrackId(1), MediaKind.Audio, "flac", new DemuxTimeBase(1, info.SampleRate), configuration),
        });
    }

    public FlacStreamMetadata Metadata { get; }
    public IReadOnlyList<DemuxTrack> Tracks { get; }

    public static async ValueTask<FlacDemuxReader> OpenAsync(Stream stream, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        DemuxLimits limits = demuxLimits ?? DemuxLimits.Default;
        var reader = await FlacMetadataReader.OpenAsync(stream, mediaLimits, cancellationToken).ConfigureAwait(false);
        var result = await FlacStreamMetadata.ReadAsync(reader, limits, cancellationToken).ConfigureAwait(false);
        return new FlacDemuxReader(reader.Input, result.Metadata, result.Configuration, limits);
    }

    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int target = Math.Min(_maximum, 4096);
        while (true)
        {
            await FillAsync(target, cancellationToken).ConfigureAwait(false);
            long offset = _input.Offset - _count;
            if (_count == 0)
            {
                _timeline.ValidateEnd(offset);
                return null;
            }
            try
            {
                ReadOnlySpan<byte> remaining = _buffer.AsSpan(_start, _count);
                FlacFrameLayout frame = FlacFrameParser.Parse(remaining, Metadata.StreamInfo, offset, cancellationToken);
                long sample = _timeline.Accept(frame, offset);
                byte[] bytes = remaining[..frame.Length].ToArray();
                _start += frame.Length;
                _count -= frame.Length;
                return new DemuxPacket(Tracks[0].Id, sample, sample, frame.Samples, true, bytes);
            }
            catch (FlacIncompleteException)
            {
                if (_eof)
                    throw FlacFrameParser.Invalid("Truncated FLAC frame.", offset);
                if (target == _maximum)
                    throw FlacFrameParser.Limit("FLAC frame exceeds its configured or declared byte limit.", offset);
                target = (int)Math.Min(_maximum, target * 2L);
            }
        }
    }

    private async ValueTask FillAsync(int target, CancellationToken cancellationToken)
    {
        if (_count >= target || _eof)
            return;
        if (_buffer.Length < target)
        {
            byte[] resized = new byte[target];
            _buffer.AsSpan(_start, _count).CopyTo(resized);
            _buffer = resized;
            _start = 0;
        }
        else if (target > _buffer.Length - _start)
        {
            _buffer.AsSpan(_start, _count).CopyTo(_buffer);
            _start = 0;
        }
        while (_count < target)
        {
            int read = await _input.ReadUpToAsync(_buffer.AsMemory(_start + _count, target - _count), cancellationToken)
                .ConfigureAwait(false);
            if (read == 0)
            {
                _eof = true;
                return;
            }
            _count += read;
        }
    }
}
