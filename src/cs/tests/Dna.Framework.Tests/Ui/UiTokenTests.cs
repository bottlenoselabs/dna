// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class UiTokenTests
{
    [Fact]
    public void EveryColorIsADesignToken()
    {
        var tokens = ReadTokens("color");
        var fields = typeof(UiColors).GetFields(BindingFlags.Public | BindingFlags.Static);

        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            var name = GetTokenName(field.Name);
            Assert.True(tokens.TryGetValue(name, out var value), $"UiColors.{field.Name} has no design token '{name}'.");
            Assert.Equal(ParseColor(value), (Vector4)field.GetValue(null)!);
        }
    }

    [Theory]
    [InlineData("spacing", "space-1", UiSizes.Space1)]
    [InlineData("spacing", "space-2", UiSizes.Space2)]
    [InlineData("spacing", "space-3", UiSizes.Space3)]
    [InlineData("spacing", "space-4", UiSizes.Space4)]
    [InlineData("radius", "radius-sm", UiSizes.RadiusSmall)]
    [InlineData("radius", "radius-md", UiSizes.RadiusMedium)]
    [InlineData("radius", "radius-lg", UiSizes.RadiusLarge)]
    public void EverySpaceAndRadiusIsADesignToken(
        string group,
        string name,
        float size)
    {
        var tokens = ReadTokens(group);

        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{size}px"), tokens[name]);
    }

    [Fact]
    public void TheShadowIsTheDesignToken()
    {
        var tokens = ReadTokens("shadow");
        var color = UiShadow.Color;
        var shadow = string.Create(CultureInfo.InvariantCulture, $"0 {UiShadow.OffsetY}px {UiShadow.Blur}px rgba({color.X}, {color.Y}, {color.Z}, {color.W})");

        Assert.Equal(shadow, tokens["shadow-float"]);
        Assert.Equal(UiShadow.Blur / 2, UiShadow.Deviation);
    }

    [Theory]
    [InlineData("BackgroundPanel", "bg-panel")]
    [InlineData("TextMuted", "text-muted")]
    [InlineData("Accent", "accent")]
    public void AColorIsNamedAsItsDesignToken(string fieldName, string tokenName)
    {
        Assert.Equal(tokenName, GetTokenName(fieldName));
    }

    private static Dictionary<string, string> ReadTokens(string group)
    {
        var json = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "DesignTokens.json"));
        using var document = JsonDocument.Parse(json);
        return document.RootElement
            .GetProperty(group)
            .GetProperty("tokens")
            .EnumerateArray()
            .ToDictionary(token => token.GetProperty("name").GetString()!, token => token.GetProperty("value").GetString()!);
    }

    private static string GetTokenName(string fieldName)
    {
        var name = new StringBuilder();
        foreach (var character in fieldName)
        {
            if (char.IsUpper(character) && name.Length > 0)
            {
                _ = name.Append('-');
            }

            _ = name.Append(char.ToLowerInvariant(character));
        }

        return name.Replace("background", "bg").ToString();
    }

    private static Vector4 ParseColor(string hex)
    {
        Assert.Matches("^#[0-9a-f]{6}$", hex);
        var red = int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var green = int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var blue = int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector4(red / 255f, green / 255f, blue / 255f, 1);
    }
}
