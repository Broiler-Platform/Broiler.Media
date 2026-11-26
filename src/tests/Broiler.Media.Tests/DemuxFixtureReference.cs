using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal sealed record DemuxFixtureReference(string SourceSha256, ReferenceTrack[] Tracks, ReferencePacket[] Packets)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static (byte[] Bytes, DemuxFixtureReference Reference) Load(string fixture)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Containers", fixture);
        byte[] bytes = File.ReadAllBytes(path);
        string json = File.ReadAllText(Path.ChangeExtension(path, ".json"));
        var reference = JsonSerializer.Deserialize<DemuxFixtureReference>(json, JsonOptions)
            ?? throw new InvalidDataException($"Missing reference for {fixture}.");
        AssertHash(reference.SourceSha256, bytes, $"Fixture content differs for {fixture}.");
        return (bytes, reference);
    }

    public void AssertTracks(IReadOnlyList<DemuxTrack> actual)
    {
        Assert.Equal(Tracks.Length, actual.Count, "Track count differs.");
        for (int i = 0; i < Tracks.Length; i++)
            Tracks[i].AssertMatches(actual[i]);
    }

    public void AssertPackets(IReadOnlyList<DemuxPacket> actual)
    {
        Assert.Equal(Packets.Length, actual.Count, "Packet count differs.");
        for (int i = 0; i < Packets.Length; i++)
            Packets[i].AssertMatches(actual[i], i);
    }

    internal static void AssertHash(string expected, ReadOnlySpan<byte> bytes, string message) =>
        Assert.Equal(expected, Convert.ToHexStringLower(SHA256.HashData(bytes)), message);
}

internal sealed record ReferenceTrack(uint NativeId, int LinkIndex, string Kind, string CodecId,
    long Numerator, long Denominator, int ConfigurationSize, string ConfigurationSha256)
{
    public DemuxTrackId Id => new(NativeId, LinkIndex);

    public void AssertMatches(DemuxTrack actual)
    {
        Assert.Equal(Id, actual.Id, "Track ID differs.");
        Assert.Equal(Kind, actual.Kind.ToString().ToLowerInvariant(), $"Media kind differs for track {Id}.");
        Assert.Equal(CodecId, actual.CodecId, $"Codec differs for track {Id}.");
        Assert.Equal(new DemuxTimeBase(Numerator, Denominator), actual.TimeBase, $"Time base differs for track {Id}.");
        Assert.Equal(ConfigurationSize, actual.CodecConfiguration.Length, $"Codec configuration size differs for track {Id}.");
        DemuxFixtureReference.AssertHash(ConfigurationSha256, actual.CodecConfiguration.Span,
            $"Codec configuration hash differs for track {Id}.");
    }
}

internal sealed record ReferencePacket(uint NativeId, int LinkIndex, long? Dts, long? Pts, long? Duration,
    bool? IsSync, int Size, string Sha256, int? Offset)
{
    public DemuxTrackId Id => new(NativeId, LinkIndex);

    public void AssertMatches(DemuxPacket actual, int index)
    {
        Assert.Equal(Id, actual.TrackId, $"Track differs for packet {index}.");
        Assert.Equal(Dts, actual.DecodeTimestamp, $"DTS differs for packet {index}.");
        Assert.Equal(Pts, actual.PresentationTimestamp, $"PTS differs for packet {index}.");
        Assert.Equal(Duration, actual.Duration, $"Duration differs for packet {index}.");
        Assert.Equal(IsSync, actual.IsSync, $"Sync flag differs for packet {index}.");
        AssertPayload(actual.Payload.Span);
    }

    public void AssertPayload(ReadOnlySpan<byte> payload)
    {
        Assert.Equal(Size, payload.Length, "Packet payload size differs.");
        DemuxFixtureReference.AssertHash(Sha256, payload, "Packet payload hash differs.");
    }
}
