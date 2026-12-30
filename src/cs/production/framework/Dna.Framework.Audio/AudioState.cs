// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct AudioState
{
    public MemoryBlock Block;
    public ObjectPoolBounded<SoundState> Sounds;
    public SoundSamples* FirstRetired;
    public AudioCommands Commands;
    public AudioMixer Mixer;
    public AudioOutput Output;
    public Thread Thread;
    public Thread MusicThread;
    public MusicFile NextMusic;
    public ulong MusicPathHash;
    public ulong ReloadedCount;
    public AudioVolume Volume;
    public AudioVolume MusicVolume;
    public AudioVolume EffectsVolume;
    public int AssetChangeCount;
    public int IsStopping;
    public int MusicSignal;
    public int IsPlaying;
    public bool HasThread;
    public bool HasMusicThread;
    public bool HasNextMusic;
    public bool IsReloading;
}
