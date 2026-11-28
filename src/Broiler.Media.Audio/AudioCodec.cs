// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           0
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    High
// Criteria:         3/3
// Resource impact:  7/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Audio;

// Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=7; CS=8; CL=3; Fingerprint=7D22AC
// Hairs-Falsified-If: an implementation writes buffers totalling more samples than options.Limits.MaxDecodedSamples to the output instead of failing with LimitExceeded
// Hairs-Human:        PENDING
public abstract class AudioCodec : MediaCodec
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=BCCDC5
    // Hairs-Human:        PENDING
    protected AudioCodec(MediaCodecDescriptor descriptor) : base(descriptor)
    {
        if (descriptor.Kind != MediaKind.Audio)
            throw new ArgumentException("Audio codecs must use MediaKind.Audio descriptors.", nameof(descriptor));
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=4; CS=8; CL=3; Fingerprint=E7532E
    // Hairs-Falsified-If: an implementation handed a truncated or malformed stream returns stream info instead of throwing MediaException
    // Hairs-Human:        PENDING
    public abstract ValueTask<AudioStreamInfo> GetInfoAsync(MediaInput input,
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default);

    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=7; CS=8; CL=3; Fingerprint=6D535F
    // Hairs-Falsified-If: an implementation writes buffers totalling more samples than options.Limits.MaxDecodedSamples to the output instead of failing with LimitExceeded
    // Hairs-Human:        PENDING
    public abstract ValueTask DecodeAsync(MediaInput input, IAudioOutput output, 
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Creates a packet-level decoder for a demuxed track matching this codec.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=5176CC
    // Hairs-Human:        PENDING
    public virtual IAudioPacketDecoder CreatePacketDecoder(string codecId, ReadOnlyMemory<byte> codecConfiguration = default,
        AudioDecodeOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        throw new NotSupportedException($"Codec '{Id}' does not support packet-level decoding for '{codecId}'.");
    }
}

