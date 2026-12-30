// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class UiTokenTests
{
    private const int StylesWithoutATokenCount = 1;

    [Theory]
    [InlineData(typeof(UiColors))]
    [InlineData(typeof(DevUiColors))]
    public void WhenTheColorsAreRead_ThenEachIsItsDesignToken(Type colors)
    {
        var tokens = ReadTokens("color");
        var fields = colors.GetFields(BindingFlags.Public | BindingFlags.Static);

        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            var name = GetTokenName(field.Name);
            Assert.True(tokens.TryGetValue(name, out var value), $"{colors.Name}.{field.Name} has no design token '{name}'.");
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
    public void WhenASpaceOrARadiusIsRead_ThenItIsItsDesignToken(
        string group,
        string name,
        float size)
    {
        var tokens = ReadTokens(group);

        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{size}px"), tokens[name]);
    }

    [Fact]
    public void WhenTheShadowIsRead_ThenItIsItsDesignToken()
    {
        var tokens = ReadTokens("shadow");
        var color = UiShadow.Color;
        var shadow = string.Create(CultureInfo.InvariantCulture, $"0 {UiShadow.OffsetY}px {UiShadow.Blur}px rgba({color.X}, {color.Y}, {color.Z}, {color.W})");

        Assert.Equal(shadow, tokens["shadow-float"]);
        Assert.Equal(UiShadow.Blur / 2, UiShadow.Deviation);
    }

    [Theory]
    [InlineData("display", UiTextStyle.Display)]
    [InlineData("heading", UiTextStyle.Heading)]
    [InlineData("body", UiTextStyle.Body)]
    [InlineData("label", UiTextStyle.Label)]
    [InlineData("panel-title", UiTextStyle.PanelTitle)]
    [InlineData("block-label", UiTextStyle.BlockLabel)]
    [InlineData("value", UiTextStyle.Value)]
    [InlineData("game-display", UiTextStyle.GameDisplay)]
    [InlineData("game-title", UiTextStyle.GameTitle)]
    [InlineData("game-body", UiTextStyle.GameBody)]
    [InlineData("game-label", UiTextStyle.GameLabel)]
    [InlineData("game-value", UiTextStyle.GameValue)]
    public void WhenATextStyleIsRead_ThenItIsTheDesignsFontAtItsSizeLineHeightAndLetterSpacing(string name, UiTextStyle style)
    {
        var styles = ReadTextStyles();
        var design = styles[name];
        var weight = design["fontWeight"] == "600" ? "SemiBold" : "Regular";
        var letterSpacing = design.GetValueOrDefault("letterSpacing", "0em");
        var path = Encoding.UTF8.GetString(UiTextStyles.GetPath(UiTextStyles.GetFace(style)).AsUtf8());

        Assert.Equal(UiTextStyles.Count, styles.Count + StylesWithoutATokenCount);
        Assert.Equal(UiTextStyles.Count, Enum.GetValues<UiTextStyle>().Length);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{UiTextStyles.GetHeight(style)}px"), design["fontSize"]);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{UiTextStyles.GetLineHeight(style)}px"), design["lineHeight"]);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"{UiTextStyles.GetLetterSpacing(style)}em"), letterSpacing);
        Assert.Equal($"Dna/Ui/{design["family"]}-{weight}.font", path);
    }

    [Theory]
    [InlineData("BackgroundPanel", "bg-panel")]
    [InlineData("TextMuted", "text-muted")]
    [InlineData("Accent", "accent")]
    [InlineData("Warning", "warning")]
    [InlineData("FrameTarget", "frame-target")]
    [InlineData("Block1", "block-1")]
    [InlineData("Block16", "block-16")]
    public void WhenAColorsNameIsMadeATokensName_ThenItIsItsDesignTokens(string fieldName, string tokenName)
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

    private static Dictionary<string, Dictionary<string, string>> ReadTextStyles()
    {
        var json = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "DesignTokens.json"));
        using var document = JsonDocument.Parse(json);
        var type = document.RootElement.GetProperty("type");
        var styles = new Dictionary<string, Dictionary<string, string>>();
        var groups = type.GetProperty("groups");
        foreach (var group in groups.EnumerateArray())
        {
            var families = type.GetProperty("families").GetProperty(group.GetProperty("family").GetString()!).GetString()!;
            var firstFamily = families.Split(',')[0].Trim('"').Replace(" ", string.Empty, StringComparison.Ordinal);
            var groupStyles = group.GetProperty("styles");
            foreach (var style in groupStyles.EnumerateArray())
            {
                var properties = style.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.ToString());
                properties["family"] = firstFamily;
                styles[properties["name"]] = properties;
            }
        }

        return styles;
    }

    private static string GetTokenName(string fieldName)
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
