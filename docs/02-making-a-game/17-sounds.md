# Sounds

A game reads its sounds once, and its [systems](12-entities.md#systems) play them through the world's `SoundQueue`:

```csharp
var shot = Sound.ReadFromFile("sounds/shot.sound"u8).Value;
world.Set(default(SoundQueue));

world.Get<SoundQueue>().Play(shot);   // In a system
Audio.Play(world);                    // In the game's loop, after its steps

shot.Destroy();
```

- **`Play(sound, volume)`** has a volume of 1 if left out. A sound that's played several times before `Audio.Play` is heard once, at the loudest volume.
- **`Play(sound, leftAndRightVolume)`** has a volume for each side. DNA Engine 2D's camera gives it for [a sound that comes from a place](16-engine-2d.md#sounds-from-a-place).
- **The player's volumes,** for everything, music and effects, are [settings](10-ui.md#safe-area-full-screen-frame-rate-volume-and-reduced-motion) for the game's menu.
- **32 sounds** play at once. One more fades out the oldest.
- **`Destroy`** fades the sound out if it's playing.
- **The `SoundQueue` isn't part of the game's state,** so sounds don't change a [replay](02-input.md).
- **Sounds are heard only on macOS and Windows** for now, and never without a window. Elsewhere, the same code is silent.

## Playing music

```csharp
var played = Audio.PlayMusic("music/cave.music"u8);   // In the game's loop

Audio.StopMusic();
```

- **It repeats until other music is played.** The old music fades out for a second, while the new music fades in.
- **Playing the same music again does nothing,** so a game can call `PlayMusic` in each frame with what should be heard.
- **A file that's missing or damaged is an error the first time,** and the game goes on without music.
- **It's read from its file a little at a time,** so it can't be in a [`.bundle` folder](09-assets.md#bundles).
- **It isn't part of the game's state,** as sounds aren't.
- **A game that's published for a browser is without its music,** because it has no sound there.

## Describing a sound

A `.sound.json` file, such as `assets/raw/sounds/jump.sound.json`, makes a sound from up to 16 layers, without a recording:

```json
{
  "layers": [
    { "wave": "triangle", "startHertz": 190, "endHertz": 460, "seconds": 0.18, "volume": 0.2 },
    { "wave": "noise", "startHertz": 2500, "seconds": 0.12, "volume": 0.1 }
  ]
}
```

| Property | What it is |
| --- | --- |
| `wave` | `sine`, `triangle`, `square`, `saw` or `noise` |
| `startHertz`, `endHertz` | The pitch, from 20 to 20,000, which glides from one to the other. For `noise`, how bright it is. Without `endHertz`, it stays the same |
| `seconds` | How long the layer is, up to 10. It fades out until its end |
| `volume` | From 0 to 1. Layers that add up to more than 1 are an error |
| `delaySeconds` | When the layer starts, 0 if left out |
| `fadeInSeconds` | How long it takes to get loud, 0.002 if left out |

Change it [while the game runs](09-assets.md#watching-while-a-game-runs), and the next time the sound plays, it's the new one.

## Describing music

A `.music.json` file, such as `assets/raw/music/cave.music.json`, makes music that loops, from up to 16 tracks.

```json
{
  "beatsPerMinute": 120,
  "beats": 16,
  "tracks": [
    {
      "layers": [{ "wave": "triangle", "startHertz": 262, "seconds": 0.4, "volume": 0.2 }],
      "beats": 4,
      "notes": [[0, "C3"], [1.5, "C3"], [3, "G3"]]
    }
  ]
}
```

| Property | What it is |
| --- | --- |
| `beatsPerMinute` | The speed, from 30 to 300 |
| `beats` | How long the music is, up to 10 minutes. A track with `beats` of its own repeats after that many |
| `layers` | The track's instrument: a [sound's layers](#describing-a-sound), as they sound at the note `C4`, which is 262 hertz. Other notes shift their pitch |
| `notes` | Each is a beat, from 0, and a pitch, such as `C4`, `F#3` or `Bb4`. A drum plays `C4` |
