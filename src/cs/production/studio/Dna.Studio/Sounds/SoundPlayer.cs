// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct SoundPlayer
{
    private World _world;
    private Sound _sound;

    public static SoundPlayer Create()
    {
        var world = World.Create("DNA Studio"u8);
        world.Set(default(SoundQueue));
        return new SoundPlayer { _world = world };
    }

    public void Update(ref SoundDraft draft)
    {
        if (draft.IsNew)
        {
            draft.IsNew = false;
            Read(ref draft);
            Play();
        }

        Audio.Play(_world);
    }

    public readonly void Play()
    {
        if (_sound.IsAlive)
        {
            _world.Get<SoundQueue>().Play(_sound);
        }
    }

    public void Destroy()
    {
        _sound.Destroy();
        _world.Destroy();
        this = default;
    }

    private void Read(ref SoundDraft draft)
    {
        _sound.Destroy();
        var read = Sound.ReadFromFile("draft.sound"u8);
        if (!read.TryGetValue(out _sound))
        {
            _ = draft.Result.Append(read.Error);
        }
    }
}
