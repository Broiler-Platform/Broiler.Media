using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Audio;

/// <summary>Decodes demuxed audio packets for a single track into <see cref="AudioBuffer"/> outputs.</summary>
/// <remarks>Callers serialize operations and invoke <see cref="CompleteAsync"/> after the final packet.</remarks>
public interface IAudioPacketDecoder : IDisposable
{
    /// <summary>Format and output representation of the decoded PCM buffers.</summary>
    AudioStreamInfo StreamInfo { get; }

    /// <summary>Decodes one encoded packet and writes PCM buffers to <paramref name="output"/>.</summary>
    ValueTask DecodePacketAsync(ReadOnlyMemory<byte> payload, TimeSpan? timestamp, IAudioOutput output,
        CancellationToken cancellationToken = default);

    /// <summary>Flushes any buffered state and completes <paramref name="output"/>.</summary>
    ValueTask CompleteAsync(IAudioOutput output, CancellationToken cancellationToken = default);
}
