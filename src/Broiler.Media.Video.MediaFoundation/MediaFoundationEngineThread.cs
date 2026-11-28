// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   17
// Annotated:        17/17
// Exempt:           7
// Human-reviewed:   0/17
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       17
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Video.Windows;

namespace Broiler.Media.Video.MediaFoundation;

// The native engine and its COM/MF scope never leave this thread. Native event
// subscribers must only enqueue work: shutdown may wait for a callback to return.
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=B87430
// Hairs-Human:        PENDING
internal sealed class MediaFoundationEngineThread : IMediaFoundationMediaEngine
{
    private readonly BlockingCollection<Action> _commands = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _gate = new();
    private readonly Thread _thread;
    private IMediaFoundationMediaEngine? _engine;
    private bool _disposing;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=504450
    // Hairs-Human:        PENDING
    internal MediaFoundationEngineThread(Func<IDisposable> createPlatform, Func<IMediaFoundationMediaEngine> createEngine)
    {
        _thread = new Thread(() => Run(createPlatform, createEngine))
        {
            IsBackground = true,
            Name = "Broiler Media Foundation"
        };
        _thread.Start();
        try { _ready.Task.GetAwaiter().GetResult(); }
        catch
        {
            // Await cleanup too, while preserving the creation failure.
            try { _stopped.Task.GetAwaiter().GetResult(); } catch { }
            throw;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=107020
    // Hairs-Human:        PENDING
    public event EventHandler<MediaFoundationMediaEngineEvent>? EventReceived;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=772051
    // Hairs-Human:        PENDING
    public TimeSpan Position => Invoke(engine => engine.Position);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=A01B8E
    // Hairs-Human:        PENDING
    public void SetSource(string sourceUri) => Invoke(engine => engine.SetSource(sourceUri));
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=85FEC3
    // Hairs-Human:        PENDING
    public void Load() => Invoke(engine => engine.Load());
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=5DD4D9
    // Hairs-Human:        PENDING
    public void Play() => Invoke(engine => engine.Play());
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=405141
    // Hairs-Human:        PENDING
    public void Pause() => Invoke(engine => engine.Pause());
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=080E5C
    // Hairs-Human:        PENDING
    public void Seek(TimeSpan position) => Invoke(engine => engine.Seek(position));
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=703308
    // Hairs-Human:        PENDING
    public VideoStreamInfo GetStreamInfo() => Invoke(engine => engine.GetStreamInfo());
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=6A3580
    // Hairs-Human:        PENDING
    public void OnTargetChanged(IHwndVideoOutput target) => Invoke(engine => engine.OnTargetChanged(target));
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=12E4A4
    // Hairs-Human:        PENDING
    public void Shutdown() => Invoke(engine => engine.Shutdown());

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=C6565E
    // Hairs-Human:        PENDING
    public void Dispose()
    {
        lock (_gate)
        {
            if (!_disposing)
            {
                _disposing = true;
                _commands.CompleteAdding();
            }
        }
        _stopped.Task.GetAwaiter().GetResult();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=148C12
    // Hairs-Human:        PENDING
    private void Invoke(Action<IMediaFoundationMediaEngine> action) => Invoke(engine => { action(engine); return true; });

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=7A4C42
    // Hairs-Human:        PENDING
    private T Invoke<T>(Func<IMediaFoundationMediaEngine, T> action)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposing, this);
            _commands.Add(() =>
            {
                try { result.SetResult(action(_engine!)); }
                catch (Exception ex) { result.SetException(ex); }
            });
        }
        return result.Task.GetAwaiter().GetResult();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=562B80
    // Hairs-Human:        PENDING
    private void Run(Func<IDisposable> createPlatform, Func<IMediaFoundationMediaEngine> createEngine)
    {
        try
        {
            using IDisposable platform = createPlatform();
            using IMediaFoundationMediaEngine engine = createEngine();
            _engine = engine;
            engine.EventReceived += ForwardEvent;
            try
            {
                _ready.SetResult();
                foreach (Action command in _commands.GetConsumingEnumerable())
                    command();
            }
            finally { engine.EventReceived -= ForwardEvent; }
        }
        catch (Exception ex)
        {
            _ready.TrySetException(ex);
            _stopped.TrySetException(ex);
        }
        finally
        {
            _commands.Dispose();
            _stopped.TrySetResult();
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=9E3133
    // Hairs-Human:        PENDING
    private void ForwardEvent(object? sender, MediaFoundationMediaEngineEvent e) => EventReceived?.Invoke(this, e);
}
