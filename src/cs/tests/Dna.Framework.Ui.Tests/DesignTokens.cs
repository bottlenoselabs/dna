// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class DesignTokens
{
    public static Dictionary<string, string> Read(string group)
    {
        var json = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "DesignTokens.json"));
        using var document = JsonDocument.Parse(json);
        return document.RootElement
            .GetProperty(group)
            .GetProperty("tokens")
            .EnumerateArray()
            .ToDictionary(token => token.GetProperty("name").GetString()!, token => token.GetProperty("value").GetString()!);
    }

    public static void AssertAreColors(Type colors)
    {
        var tokens = Read("color");
        var fields = colors.GetFields(BindingFlags.Public | BindingFlags.Static);

        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            var name = GetName(field.Name);
            Assert.True(tokens.TryGetValue(name, out var value), $"{colors.Name}.{field.Name} has no design token '{name}'.");
            Assert.Equal(ParseColor(value), (Vector4)field.GetValue(null)!);
        }
    }

    public static string GetName(string fieldName)
    {
        var name = new System.Text.StringBuilder();
        foreach (var character in fieldName)
        {
            var isFirstDigit = char.IsDigit(character) && !char.IsDigit(name[^1]);
            if ((char.IsUpper(character) && name.Length > 0) || isFirstDigit)
            {
                _ = name.Append('-');
            }

            _ = name.Append(char.ToLowerInvariant(character));
        }

        return name.Replace("background", "bg").ToString();
    }

    private static Vector4 ParseColor(string hex)
    {
        if (hex.StartsWith("rgba(", StringComparison.Ordinal))
        {
            return ParseColorWithAlpha(hex);
        }

        Assert.Matches("^#[0-9a-f]{6}$", hex);
        var red = int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var green = int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var blue = int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector4(red / 255f, green / 255f, blue / 255f, 1);
    }

    private static Vector4 ParseColorWithAlpha(string rgba)
    {
        Assert.Matches(@"^rgba\(\d+, \d+, \d+, [0-9.]+\)$", rgba);
        var parts = rgba["rgba(".Length..^1].Split(", ");
        var red = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var green = int.Parse(parts[1], CultureInfo.InvariantCulture);
        var blue = int.Parse(parts[2], CultureInfo.InvariantCulture);
        var alpha = float.Parse(parts[3], CultureInfo.InvariantCulture);
        return new Vector4(red / 255f, green / 255f, blue / 255f, alpha);
    }
}
