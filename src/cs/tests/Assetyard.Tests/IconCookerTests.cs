// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class IconCookerTests : IDisposable
{
    private const string LeftDot = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M4 8h0" fill="none" stroke="black" stroke-width="2" stroke-linecap="round"/></svg>""";
    private const string RightDot = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M12 8h0" fill="none" stroke="black" stroke-width="2" stroke-linecap="round"/></svg>""";
    private const string Circle = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><circle cx="8" cy="8" r="4"/></svg>""";
    private const int LeftDotTexel = (24 * IconCooker.CellSize) + 12;
    private const int RightDotTexel = (24 * IconCooker.CellSize) + 36;
    private const byte Half = 128;

    private static readonly string DesignIcons = Path.Combine(Cooker.DnaAssetsFolder, "Ui", "Ui.icons");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("assetyard-tests-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void TheDesignsIconsCookIntoOneCellEachAfterAnEmptyOne()
    {
        var bytes = Cook(DesignIcons);

        Assert.Equal([IconCooker.CellSize, 8, 8, 63, IconCooker.DistanceRange], ReadHeader(bytes));
        Assert.Equal(IconCooker.HeaderSize + (8 * 8 * IconCooker.CellSize * IconCooker.CellSize * IconCooker.BytesPerPixel), bytes.Length);
        Assert.DoesNotContain(ReadCell(bytes, 0), value => value != 0);
        for (var cell = 1; cell <= 63; cell++)
        {
            Assert.Contains(ReadCell(bytes, cell), value => value > Half);
        }
    }

    [Fact]
    public void ADistanceIsInEveryChannelOfItsPixel()
    {
        var bytes = Cook(DesignIcons);

        for (var pixel = IconCooker.HeaderSize; pixel < bytes.Length; pixel += IconCooker.BytesPerPixel)
        {
            Assert.Equal([bytes[pixel], bytes[pixel], bytes[pixel]], bytes[(pixel + 1)..(pixel + IconCooker.BytesPerPixel)]);
        }
    }

    [Fact]
    public void IconsAreCookedInTheOrderOfTheirNames()
    {
        File.WriteAllText(Path.Combine(_folder.FullName, "b.svg"), LeftDot);
        File.WriteAllText(Path.Combine(_folder.FullName, "a-b.svg"), LeftDot);
        File.WriteAllText(Path.Combine(_folder.FullName, "a.svg"), RightDot);
        File.WriteAllText(Path.Combine(_folder.FullName, "README.md"), "Not an icon.");

        var bytes = Cook(_folder.FullName);

        Assert.Equal([IconCooker.CellSize, 2, 2, 3, IconCooker.DistanceRange], ReadHeader(bytes));
        Assert.InRange(ReadCell(bytes, 1)[RightDotTexel], Half, byte.MaxValue);
        Assert.Equal(0, ReadCell(bytes, 1)[LeftDotTexel]);
        Assert.InRange(ReadCell(bytes, 2)[LeftDotTexel], Half, byte.MaxValue);
        Assert.InRange(ReadCell(bytes, 3)[LeftDotTexel], Half, byte.MaxValue);
    }

    [Theory]
    [InlineData(23.5f, 255)]
    [InlineData(25.5f, 170)]
    [InlineData(26.5f, 128)]
    [InlineData(27.5f, 85)]
    [InlineData(29.5f, 0)]
    public void AValueIsHalfOnTheEdgeAndGrowsInwardOverTheRange(float texelY, byte expected)
    {
        var shape = new IconShape { StrokeWidth = 2 };
        Assert.True(SvgPathReader.TryRead("M0 8h16", shape.Subpaths, out _));

        Assert.Equal(expected, IconCooker.GetValue([shape], new Vector2(24, texelY)));
    }

    [Theory]
    [InlineData(12, 0.02f)]
    [InlineData(16, 0.005f)]
    [InlineData(32, 0.01f)]
    public void AnIconDrawnFromItsCellIsCloseToTheOneDrawnFromItsPath(int size, float largestMeanError)
    {
        var bytes = Cook(DesignIcons);
        var paths = IconCooker.FindFiles(DesignIcons);
        var errorSum = 0f;
        var inkFromCell = 0f;
        var inkFromPath = 0f;
        var inkedCount = 0;
        for (var index = 0; index < paths.Count; index++)
        {
            var shapes = new List<IconShape>();
            Assert.True(IconReader.TryRead(paths[index], shapes, out var problem), problem);
            var cell = ReadCell(bytes, index + 1);
            for (var pixel = 0; pixel < size * size; pixel++)
            {
                var center = new Vector2((pixel % size) + 0.5f, (pixel / size) + 0.5f);
                var fromPath = Math.Clamp(0.5f - (IconDistance.GetDistance(shapes, center * IconReader.CanvasSize / size) * size / IconReader.CanvasSize), 0, 1);
                var fromCell = Math.Clamp(0.5f + ((Sample(cell, center * IconCooker.CellSize / size) - 0.5f) * IconCooker.DistanceRange * size / IconCooker.CellSize), 0, 1);
                inkFromPath += fromPath;
                inkFromCell += fromCell;
                errorSum += MathF.Abs(fromCell - fromPath);
                inkedCount += fromPath > 0 || fromCell > 0 ? 1 : 0;
            }
        }

        Assert.InRange(errorSum / inkedCount, 0, largestMeanError);
        Assert.InRange(inkFromCell / inkFromPath, 0.98f, 1.02f);
    }

    [Fact]
    public void AnIconThatCantBeReadFailsTheCook()
    {
        File.WriteAllText(Path.Combine(_folder.FullName, "a.svg"), LeftDot);
        File.WriteAllText(Path.Combine(_folder.FullName, "b.svg"), Circle);
        var cookedPath = Path.Combine(_folder.FullName, "cooked.icons");

        Assert.False(IconCooker.Cook(_folder.FullName, cookedPath));
        Assert.False(File.Exists(cookedPath));
    }

    [Fact]
    public void AFolderWithoutIconsFailsTheCook()
    {
        File.WriteAllText(Path.Combine(_folder.FullName, "README.md"), "Not an icon.");

        Assert.False(IconCooker.Cook(_folder.FullName, Path.Combine(_folder.FullName, "cooked.icons")));
    }

    [Fact]
    public void AFolderIsUpToDateUntilAnIconInItChanges()
    {
        var iconFolder = _folder.CreateSubdirectory("Game.icons").FullName;
        var iconPath = Path.Combine(iconFolder, "a.svg");
        var cookedPath = Path.Combine(_folder.FullName, "cooked.icons");
        File.WriteAllText(iconPath, LeftDot);
        Assert.False(IconCooker.IsUpToDate(iconFolder, cookedPath));

        Assert.True(IconCooker.Cook(iconFolder, cookedPath));
        Assert.True(IconCooker.IsUpToDate(iconFolder, cookedPath));

        File.SetLastWriteTimeUtc(iconPath, DateTime.UtcNow.AddMinutes(1));
        Assert.False(IconCooker.IsUpToDate(iconFolder, cookedPath));
    }

    [Theory]
    [InlineData("Ui/Ui.icons/add.svg", "Ui/Ui.icons")]
    [InlineData("Ui/Ui.icons/README.md", "Ui/Ui.icons")]
    [InlineData("Ui/Ui.icons/More/add.svg", "Ui/Ui.icons")]
    [InlineData("Ui/add.svg", "")]
    [InlineData("add.icons", "")]
    public void AFileInAFolderNamedIconsBelongsToIt(string relativePath, string relativeFolder)
    {
        var rawFolder = Path.Combine(_folder.FullName, "Raw.icons");
        var rawPath = Path.Combine(rawFolder, relativePath);

        var isIcon = IconCooker.TryGetFolder(rawFolder, rawPath, out var iconFolder);

        Assert.Equal(relativeFolder.Length > 0, isIcon);
        Assert.Equal(isIcon ? Path.GetFullPath(Path.Combine(rawFolder, relativeFolder)) : string.Empty, isIcon ? Path.GetFullPath(iconFolder) : iconFolder);
    }

    private static int[] ReadHeader(byte[] bytes)
    {
        var header = new int[IconCooker.HeaderSize / sizeof(int)];
        for (var index = 0; index < header.Length; index++)
        {
            header[index] = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(index * sizeof(int)));
        }

        return header;
    }

    private static byte[] ReadCell(byte[] bytes, int cell)
    {
        var columnCount = ReadHeader(bytes)[1];
        var width = columnCount * IconCooker.CellSize;
        var left = cell % columnCount * IconCooker.CellSize;
        var top = cell / columnCount * IconCooker.CellSize;
        var values = new byte[IconCooker.CellSize * IconCooker.CellSize];
        for (var texel = 0; texel < values.Length; texel++)
        {
            var x = left + (texel % IconCooker.CellSize);
            var y = top + (texel / IconCooker.CellSize);
            values[texel] = bytes[IconCooker.HeaderSize + (((y * width) + x) * IconCooker.BytesPerPixel)];
        }

        return values;
    }

    private static float Sample(byte[] cell, Vector2 texel)
    {
        var last = IconCooker.CellSize - 1;
        var fromFirstCenter = Vector2.Clamp(texel - new Vector2(0.5f), Vector2.Zero, new Vector2(last));
        var left = (int)fromFirstCenter.X;
        var top = (int)fromFirstCenter.Y;
        var right = Math.Min(left + 1, last);
        var bottom = Math.Min(top + 1, last);
        var topValue = float.Lerp(cell[(top * IconCooker.CellSize) + left], cell[(top * IconCooker.CellSize) + right], fromFirstCenter.X - left);
        var bottomValue = float.Lerp(cell[(bottom * IconCooker.CellSize) + left], cell[(bottom * IconCooker.CellSize) + right], fromFirstCenter.X - left);
        return float.Lerp(topValue, bottomValue, fromFirstCenter.Y - top) / byte.MaxValue;
    }

    private byte[] Cook(string iconFolder)
    {
        var cookedPath = Path.Combine(_folder.FullName, "cooked.icons");
        Assert.True(IconCooker.Cook(iconFolder, cookedPath));
        return File.ReadAllBytes(cookedPath);
    }
}
