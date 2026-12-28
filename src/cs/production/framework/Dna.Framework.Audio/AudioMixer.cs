// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AudioMixer
{
    public const int SamplesPerSecond = 48_000;
    public const int ChannelCount = 2;
    public const int MaximumPlayingCount = 32;
    public const int MusicStreamCount = 2;

    public MusicStreams Music;

    private ArrayBoundedInline<AudioVoice, AudioVoices> _voices;
    private AudioLimiter _limiter;

    public readonly int PlayingCount
    {
        get
        {
            var count = 0;
            foreach (ref readonly var voice in _voices)
            {
                count += voice.IsFading ? 0 : 1;
            }

            return count;
        }
    }

    public void Play(SoundSamples* sound, Vector2 volume)
    {
        ref var voices = ref _voices;
        if (PlayingCount == MaximumPlayingCount)
        {
            FadeOldest();
        }

        if (voices.Count == voices.Capacity)
        {
            Remove(0);
        }

        var voice = new AudioVoice
        {
            Sound = sound,
            Volume = volume
        };
        _ = voices.Add(voice);
    }

    public void Mix(
        Span<float> mix,
        AudioRamp effectsVolume,
        AudioRamp musicVolume)
    {
        mix.Clear();
        for (var i = _voices.Count - 1; i >= 0; i--)
        {
            ref var voice = ref _voices[i];
            voice.AddTo(mix);
            if (voice.HasEnded)
            {
                Remove(i);
            }
        }

        effectsVolume.Apply(mix);
        for (var i = 0; i < MusicStreamCount; i++)
        {
            Music[i].AddTo(mix, musicVolume);
        }

        _limiter.Limit(mix);
    }

    public readonly void Stop(SoundSamples* sound)
    {
        foreach (ref var voice in _voices)
        {
            unsafe
            {
                voice.IsFading |= voice.Sound == sound;
            }
        }
    }

    public void RemoveSounds()
    {
        for (var i = _voices.Count - 1; i >= 0; i--)
        {
            Remove(i);
        }
    }

    private void Remove(int index)
    {
        unsafe
        {
            SoundSamples.Release(_voices[index].Sound);
        }

        _voices.RemoveAt(index);
    }

    private readonly void FadeOldest()
    {
        foreach (ref var voice in _voices)
        {
            if (!voice.IsFading)
            {
                voice.IsFading = true;
                return;
            }
        }
    }
}
