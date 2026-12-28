# Sounds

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
