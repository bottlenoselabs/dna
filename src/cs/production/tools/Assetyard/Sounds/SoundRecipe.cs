// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.Json;

namespace bottlenoselabs.Assetyard;

internal static class SoundRecipe
{
    public const string Extension = ".sound.json";
    public const int MaximumLayerCount = 16;
    public const float LongestSeconds = 10;
    public const float LowestHertz = 20;
    public const float HighestHertz = 20_000;

    private const float DefaultFadeInSeconds = 0.002f;
    private const string Example = "such as {\"wave\": \"sine\", \"startHertz\": 440, \"seconds\": 0.2, \"volume\": 0.5}";
    private const string LayersProblem = $"needs \"layers\", a list of what it's made of, {Example}";

    public static bool TryRead(
        string json,
        out List<SoundLayer> layers,
        out string problem)
    {
        layers = [];
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            problem = $"isn't JSON: {exception.Message}";
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("layers", out var elements))
            {
                problem = LayersProblem;
                return false;
            }

            foreach (var property in root.EnumerateObject())
            {
                if (property.Name != "layers")
                {
                    problem = $"has \"{property.Name}\", which it can't have";
                    return false;
                }
            }

            return TryReadLayers(elements, out layers, out problem);
        }
    }

    public static bool TryReadLayers(
        JsonElement elements,
        out List<SoundLayer> layers,
        out string problem)
    {
        layers = [];
        if (elements.ValueKind != JsonValueKind.Array)
        {
            problem = LayersProblem;
            return false;
        }

        if (elements.GetArrayLength() is 0 or > MaximumLayerCount)
        {
            problem = $"has {elements.GetArrayLength()} layers, and a sound has from 1 to {MaximumLayerCount}";
            return false;
        }

        foreach (var element in elements.EnumerateArray())
        {
            if (!TryReadLayer(element, out var layer, out problem))
            {
                problem = $"has a layer {layers.Count + 1} that {problem}";
                return false;
            }

            layers.Add(layer);
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadLayer(
        JsonElement element,
        out SoundLayer layer,
        out string problem)
    {
        layer = new SoundLayer { FadeInSeconds = DefaultFadeInSeconds };
        problem = $"isn't an object, {Example}";
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var property in element.EnumerateObject())
        {
            var isRead = property.Name switch
            {
                "wave" => TryReadWave(property.Value, out layer.Wave, out problem),
                "startHertz" => TryReadNumber(property, LowestHertz, HighestHertz, out layer.StartHertz, out problem),
                "endHertz" => TryReadNumber(property, LowestHertz, HighestHertz, out layer.EndHertz, out problem),
                "delaySeconds" => TryReadNumber(property, 0, LongestSeconds, out layer.DelaySeconds, out problem),
                "fadeInSeconds" => TryReadNumber(property, 0, LongestSeconds, out layer.FadeInSeconds, out problem),
                "seconds" => TryReadNumber(property, 0, LongestSeconds, out layer.Seconds, out problem),
                "volume" => TryReadNumber(property, 0, 1, out layer.Volume, out problem),
                _ => Unknown(property.Name, out problem)
            };
            if (!isRead)
            {
                return false;
            }
        }

        if (layer.Wave == SoundWave.None || layer.StartHertz == 0 || layer.Seconds == 0 || layer.Volume == 0)
        {
            problem = $"needs \"wave\", \"startHertz\", \"seconds\" and \"volume\", {Example}";
            return false;
        }

        if (layer.FadeInSeconds > layer.Seconds)
        {
            problem = $"fades in for {layer.FadeInSeconds} seconds, longer than its {layer.Seconds}";
            return false;
        }

        layer.EndHertz = layer.EndHertz == 0 ? layer.StartHertz : layer.EndHertz;
        return true;
    }

    private static bool TryReadWave(
        JsonElement value,
        out SoundWave wave,
        out string problem)
    {
        wave = value.ValueKind != JsonValueKind.String ? SoundWave.None : value.GetString() switch
        {
            "sine" => SoundWave.Sine,
            "triangle" => SoundWave.Triangle,
            "square" => SoundWave.Square,
            "saw" => SoundWave.Saw,
            "noise" => SoundWave.Noise,
            _ => SoundWave.None
        };
        problem = "has a \"wave\" that isn't sine, triangle, square, saw or noise";
        return wave != SoundWave.None;
    }

    private static bool TryReadNumber(
        JsonProperty property,
        float smallest,
        float largest,
        out float number,
        out string problem)
    {
        number = 0;
        problem = $"has \"{property.Name}\" that isn't a number from {smallest} to {largest}";
        return property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetSingle(out number) && number >= smallest && number <= largest;
    }

    private static bool Unknown(string name, out string problem)
    {
        problem = $"has \"{name}\", which it can't have";
        return false;
    }
}
