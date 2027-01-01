// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Audio
{
    public const int MaximumSoundCount = 256;

    internal const int DefaultVolumePercent = 100;

    private static AudioState* _state;

    public static bool IsInitialized
    {
        get
        {
            unsafe
            {
                return _state != null;
            }
        }
    }

    internal static ulong ReloadedCount => IsInitialized ? State.ReloadedCount : 0;

    internal static bool IsPlaying
    {
        get => IsInitialized && Volatile.Read(ref State.IsPlaying) != 0;
        set => Volatile.Write(ref State.IsPlaying, value ? 1 : 0);
    }

    internal static int VolumePercent
    {
        get => IsInitialized ? State.Volume.Percent : DefaultVolumePercent;
        set
        {
            if (IsInitialized)
            {
                State.Volume.Percent = value;
            }
        }
    }

    internal static int MusicVolumePercent
    {
        get => IsInitialized ? State.MusicVolume.Percent : DefaultVolumePercent;
        set
        {
            if (IsInitialized)
            {
                State.MusicVolume.Percent = value;
            }
        }
    }

    internal static int EffectsVolumePercent
    {
        get => IsInitialized ? State.EffectsVolume.Percent : DefaultVolumePercent;
        set
        {
            if (IsInitialized)
            {
                State.EffectsVolume.Percent = value;
            }
        }
    }

    private static ref AudioState State
    {
        get
        {
            unsafe
            {
                return ref *_state;
            }
        }
    }

    public static void Play(World world)
    {
        if (!world.Has<SoundQueue>())
        {
            return;
        }

        ref var queue = ref world.Get<SoundQueue>();
        while (queue.TryTake(out var play))
        {
            Play(play.Sound, play.Volume);
        }
    }

    public static Result Initialize(bool hasSound)
    {
        if (IsInitialized)
        {
            Checks.Fail("The audio is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the audio."u8);
        }

        var block = Memory.Allocator.Allocate<AudioState>(1);
        if (block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the sounds."u8);
        }

        block.Bytes.Clear();
        unsafe
        {
            _state = (AudioState*)block.Address;
        }

        ref var state = ref State;
        state.Block = block;
        state.Volume = new AudioVolume(DefaultVolumePercent);
        state.MusicVolume = new AudioVolume(DefaultVolumePercent);
        state.EffectsVolume = new AudioVolume(DefaultVolumePercent);
        state.IsReloading = Assets.HasRaw();
        state.AssetChangeCount = HotReload.AssetChangeCount;
        state.Sounds = PoolBounded.Create<SoundState>(Memory.Allocator, MaximumSoundCount);
        if (!state.Sounds.IsAlive)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the sounds."u8);
        }

        if (!hasSound || !AudioOutput.IsSupported)
        {
            return Result.Success;
        }

        var created = state.Output.Create();
        if (created.IsError)
        {
            Shutdown();
            return created.Error;
        }

        IsPlaying = true;
        Result<Thread> thread;
        unsafe
        {
            thread = Thread.Start(&Run, ThreadWork.Frame);
        }

        if (thread.IsError)
        {
            Shutdown();
            return thread.Error;
        }

        state.Thread = thread.Value;
        state.HasThread = true;
        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var state = ref State;
        if (state.HasThread)
        {
            Volatile.Write(ref state.IsStopping, 1);
            state.Output.Wake();
            state.Thread.Join();
            IsPlaying = false;
        }

        ShutdownMusic();
        state.Output.Destroy();
        if (state.Sounds.IsAlive)
        {
            foreach (var entry in state.Sounds)
            {
                Free(entry.Value);
            }
        }

        FreeRetired(true);
        state.Sounds.Destroy();
        var block = state.Block;
        unsafe
        {
            _state = null;
        }

        Memory.Allocator.Free(block);
    }

    public static void Poll()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var state = ref State;
        FreeRetired(false);
        StartNextMusic();
        if (state.AssetChangeCount != HotReload.AssetChangeCount)
        {
            state.AssetChangeCount = HotReload.AssetChangeCount;
            Reload();
        }
    }

    internal static void Reload()
    {
        foreach (var entry in State.Sounds)
        {
            Reload(ref entry.Value);
        }
    }

    internal static bool IsAlive(Handle<SoundState> handle)
    {
        return IsInitialized && State.Sounds.Contains(handle);
    }

    internal static Result<Sound> CreateSound(StringSpan path, ReadOnlySpan<byte> bytes)
    {
        if (!IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the audio before a sound is read."u8);
        }

        if (!CookedSound.TryRead(bytes, out var cooked))
        {
            return Error.Create(ErrorCode.FileDamaged, "The sound '{0}' isn't one that Assetyard cooked."u8, path);
        }

        ref var state = ref State;
        if (state.Sounds.Count == state.Sounds.Capacity)
        {
            return Error.Create(ErrorCode.OutOfRange, "There can be {0} sounds at most."u8, MaximumSoundCount);
        }

        var sound = new SoundState
        {
            Hash = Utf8.GetHash(bytes)
        };
        unsafe
        {
            sound.Samples = SoundSamples.Create(cooked.Samples, cooked.ChannelCount);
            if (sound.Samples == null)
            {
                return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the sound '{0}'."u8, path);
            }
        }

        if (state.IsReloading)
        {
            sound.Path = Memory.Allocator.Allocate(path.Length);
            path.AsUtf8().CopyTo(sound.Path.Bytes);
        }

        return new Sound(state.Sounds.Add(sound));
    }

    internal static void DestroySound(Handle<SoundState> handle)
    {
        if (IsAlive(handle))
        {
            Free(State.Sounds.Get(handle));
            _ = State.Sounds.Remove(handle);
        }
    }

    internal static void MixNext(Span<float> mix)
    {
        ref var state = ref State;
        while (state.Commands.TryTake(out var command))
        {
            unsafe
            {
                if (command.IsStop)
                {
                    state.Mixer.Stop(command.Samples);
                    SoundSamples.Release(command.Samples);
                }
                else
                {
                    state.Mixer.Play(command.Samples, command.Volume);
                }
            }
        }

        state.Mixer.Mix(
            mix,
            state.EffectsVolume.TakeRamp(),
            state.MusicVolume.TakeRamp());
        state.Volume.TakeRamp().Apply(mix);
    }

    internal static void ForgetSounds()
    {
        ref var state = ref State;
        while (state.Commands.TryTake(out var command))
        {
            unsafe
            {
                SoundSamples.Release(command.Samples);
            }
        }

        state.Mixer.RemoveSounds();
    }

    private static void Play(Sound sound, Vector2 volume)
    {
        if (!sound.IsAlive)
        {
            Checks.Fail("A Sound was played after it was destroyed, or before it was read."u8);
            return;
        }

        unsafe
        {
            Send(State.Sounds.Get(sound.Handle).Samples, volume, false);
        }
    }

    private static void Send(
        SoundSamples* samples,
        Vector2 volume,
        bool isStop)
    {
        if (!IsPlaying)
        {
            return;
        }

        unsafe
        {
            var command = new AudioCommand
            {
                Samples = samples,
                Volume = volume,
                IsStop = isStop
            };
            _ = Interlocked.Increment(ref samples->UseCount);
            if (!State.Commands.TryAdd(command))
            {
                SoundSamples.Release(samples);
            }
        }
    }

    private static void Run()
    {
        ref var state = ref State;
        ref var output = ref state.Output;
        var result = output.Open();
        while (!result.IsError && Volatile.Read(ref state.IsStopping) == 0)
        {
            var signal = output.GetSignal();
            var hasBuffer = output.TryGetBuffer(out var buffer);
            IsPlaying = output.HasDevice;
            if (!IsPlaying)
            {
                ForgetSounds();
            }

            if (hasBuffer)
            {
                MixNext(buffer);
                result = output.Send();
            }
            else if (Volatile.Read(ref state.IsStopping) == 0)
            {
                output.Wait(signal);
            }
        }

        output.Close();
        if (result.IsError)
        {
            IsPlaying = false;
            Log.Info("The game has no sound: {0}"u8, result.Error);
        }
    }

    private static void Free(in SoundState sound)
    {
        Memory.Allocator.Free(sound.Path);
        unsafe
        {
            Retire(sound.Samples);
        }
    }

    private static void Retire(SoundSamples* samples)
    {
        ref var state = ref State;
        unsafe
        {
            if (Volatile.Read(ref samples->UseCount) > 0)
            {
                Send(samples, Vector2.Zero, true);
            }

            samples->NextRetired = state.FirstRetired;
            state.FirstRetired = samples;
        }
    }

    private static void FreeRetired(bool isMixerDone)
    {
        ref var state = ref State;
        unsafe
        {
            var samples = state.FirstRetired;
            state.FirstRetired = null;
            while (samples != null)
            {
                var next = samples->NextRetired;
                if (isMixerDone || Volatile.Read(ref samples->UseCount) == 0)
                {
                    SoundSamples.Destroy(samples);
                }
                else
                {
                    samples->NextRetired = state.FirstRetired;
                    state.FirstRetired = samples;
                }

                samples = next;
            }
        }
    }

    private static void Reload(ref SoundState sound)
    {
        var opened = Assets.OpenWithoutLog(sound.Path.Bytes);
        if (opened.IsError)
        {
            return;
        }

        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out var block);
        reader.Close();
        if (!read.IsError)
        {
            Reload(ref sound, block.IsEmpty ? default : block.Bytes);
            Memory.Allocator.Free(block);
        }
    }

    private static void Reload(ref SoundState sound, ReadOnlySpan<byte> bytes)
    {
        var hash = Utf8.GetHash(bytes);
        if (hash == sound.Hash)
        {
            return;
        }

        sound.Hash = hash;
        var path = sound.Path.Bytes;
        if (!CookedSound.TryRead(bytes, out var cooked))
        {
            Log.Error("The sound '{0}' changed, but it isn't one that Assetyard cooked, so it stays as it was."u8, path);
            return;
        }

        unsafe
        {
            var samples = SoundSamples.Create(cooked.Samples, cooked.ChannelCount);
            if (samples == null)
            {
                Log.Error("The sound '{0}' changed, but there's no memory left for it, so it stays as it was."u8, path);
                return;
            }

            Retire(sound.Samples);
            sound.Samples = samples;
        }

        State.ReloadedCount++;
        Log.Info("The sound '{0}' was reloaded."u8, path);
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, path));
    }
}
