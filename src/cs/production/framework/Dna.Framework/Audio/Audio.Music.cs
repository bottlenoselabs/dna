// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Audio
{
    private const int MusicReadMilliseconds = 100;

    public static Result PlayMusic(StringSpan path)
    {
        if (!IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the modules before music is played."u8);
        }

        if (TargetPlatform.IsBrowser)
        {
            return Result.Success;
        }

        ref var state = ref State;
        var pathHash = Utf8.GetHash(path.AsUtf8());
        if (pathHash == state.MusicPathHash)
        {
            return Result.Success;
        }

        StopMusic();
        state.MusicPathHash = pathHash;
        var opened = MusicFile.Open(path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        if (!state.HasThread && !IsPlaying)
        {
            opened.Value.Close();
            return Result.Success;
        }

        var prepared = PrepareMusic();
        if (prepared.IsError)
        {
            opened.Value.Close();
            return prepared.Error;
        }

        state.NextMusic = opened.Value;
        state.HasNextMusic = true;
        StartNextMusic();
        return Result.Success;
    }

    public static void StopMusic()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var state = ref State;
        state.MusicPathHash = 0;
        CloseNextMusic();
        for (var i = 0; i < AudioMixer.MusicStreamCount; i++)
        {
            ref var stream = ref state.Mixer.Music[i];
            if (stream.Step == MusicStep.Playing)
            {
                stream.FadeOut();
            }
        }
    }

    internal static bool ReadMusicAhead()
    {
        ref var state = ref State;
        var isPlaying = false;
        for (var i = 0; i < AudioMixer.MusicStreamCount; i++)
        {
            ref var stream = ref state.Mixer.Music[i];
            stream.ReadAhead();
            isPlaying |= stream.Step != MusicStep.None;
        }

        return isPlaying;
    }

    private static Result PrepareMusic()
    {
        ref var state = ref State;
        for (var i = 0; i < AudioMixer.MusicStreamCount; i++)
        {
            ref var stream = ref state.Mixer.Music[i];
            if (!stream.HasMemory && !stream.TryAllocate())
            {
                return new Error(ErrorCode.OutOfMemory, "There's no memory left for the music."u8);
            }
        }

        if (!state.HasThread || state.HasMusicThread)
        {
            return Result.Success;
        }

        Result<Thread> thread;
        unsafe
        {
            thread = Thread.Start(&RunMusic, ThreadWork.Background);
        }

        if (thread.IsError)
        {
            return thread.Error;
        }

        state.MusicThread = thread.Value;
        state.HasMusicThread = true;
        return Result.Success;
    }

    private static void StartNextMusic()
    {
        ref var state = ref State;
        for (var i = 0; i < AudioMixer.MusicStreamCount && state.HasNextMusic; i++)
        {
            ref var stream = ref state.Mixer.Music[i];
            if (stream.Step == MusicStep.None)
            {
                stream.Start(state.NextMusic);
                state.HasNextMusic = false;
                WakeMusicThread();
            }
        }
    }

    private static void CloseNextMusic()
    {
        ref var state = ref State;
        if (state.HasNextMusic)
        {
            state.NextMusic.Close();
            state.HasNextMusic = false;
        }
    }

    private static void ShutdownMusic()
    {
        ref var state = ref State;
        if (state.HasMusicThread)
        {
            WakeMusicThread();
            state.MusicThread.Join();
        }

        CloseNextMusic();
        for (var i = 0; i < AudioMixer.MusicStreamCount; i++)
        {
            state.Mixer.Music[i].Destroy();
        }
    }

    private static void WakeMusicThread()
    {
        ref var signal = ref State.MusicSignal;
        _ = Interlocked.Increment(ref signal);
        unsafe
        {
            ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref signal));
        }
    }

    private static void RunMusic()
    {
        ref var state = ref State;
        while (Volatile.Read(ref state.IsStopping) == 0)
        {
            var signal = Volatile.Read(ref state.MusicSignal);
            if (ReadMusicAhead())
            {
                Thread.Sleep(MusicReadMilliseconds);
            }
            else if (Volatile.Read(ref state.IsStopping) == 0)
            {
                unsafe
                {
                    ThreadSignal.Wait((int*)Unsafe.AsPointer(ref state.MusicSignal), signal);
                }
            }
        }
    }
}
