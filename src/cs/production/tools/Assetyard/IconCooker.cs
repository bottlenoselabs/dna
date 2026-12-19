// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal static class IconCooker
{
    public const string FolderExtension = ".icons";
    public const int CellSize = 48;
    public const int DistanceRange = 6;
    public const int HeaderSize = 5 * sizeof(int);
    public const int BytesPerPixel = 4;

    private const string RawPattern = "*.svg";

    public static bool TryGetFolder(
        string rawFolder,
        string rawPath,
        out string iconFolder)
    {
        var folder = Path.GetDirectoryName(rawPath);
        while (folder != null && folder.Length > rawFolder.Length)
        {
            if (folder.EndsWith(FolderExtension, StringComparison.OrdinalIgnoreCase))
            {
                iconFolder = folder;
                return true;
            }

            folder = Path.GetDirectoryName(folder);
        }

        iconFolder = string.Empty;
        return false;
    }

    public static List<string> FindFiles(string iconFolder)
    {
        var paths = new List<string>(Directory.EnumerateFiles(iconFolder, RawPattern));
        paths.Sort((first, second) => string.CompareOrdinal(Path.GetFileNameWithoutExtension(first), Path.GetFileNameWithoutExtension(second)));
        return paths;
    }

    public static bool IsUpToDate(string iconFolder, string cookedPath)
    {
        if (!File.Exists(cookedPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        var isUpToDate = cookedTime >= Directory.GetLastWriteTimeUtc(iconFolder);
        foreach (var path in FindFiles(iconFolder))
        {
            isUpToDate &= cookedTime >= File.GetLastWriteTimeUtc(path);
        }

        return isUpToDate;
    }

    public static bool Cook(string iconFolder, string cookedPath)
    {
        var paths = FindFiles(iconFolder);
        if (paths.Count == 0)
        {
            Console.Error.WriteLine($"assetyard: The icon folder '{iconFolder}' has no SVG files.");
            return false;
        }

        var columnCount = (int)Math.Ceiling(Math.Sqrt(paths.Count + 1));
        var rowCount = (paths.Count + columnCount) / columnCount;
        var width = columnCount * CellSize;
        var bytes = new byte[HeaderSize + (width * rowCount * CellSize * BytesPerPixel)];
        var header = bytes.AsSpan(0, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header, CellSize);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], columnCount);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], rowCount);
        BinaryPrimitives.WriteInt32LittleEndian(header[12..], paths.Count);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], DistanceRange);
        for (var index = 0; index < paths.Count; index++)
        {
            var shapes = new List<IconShape>();
            if (!IconReader.TryRead(paths[index], shapes, out var problem))
            {
                Console.Error.WriteLine($"assetyard: The icon '{paths[index]}' {problem}.");
                return false;
            }

            var cell = index + 1;
            var cellTopLeft = (((cell / columnCount) * width) + (cell % columnCount)) * CellSize;
            WriteCell(shapes, bytes.AsSpan(HeaderSize + (cellTopLeft * BytesPerPixel)), width);
        }

        File.WriteAllBytes(cookedPath, bytes);
        return true;
    }

    public static byte GetValue(List<IconShape> shapes, Vector2 texel)
    {
        var point = (texel + new Vector2(0.5f)) * IconReader.CanvasSize / CellSize;
        var texelsOutside = IconDistance.GetDistance(shapes, point) * CellSize / IconReader.CanvasSize;
        var value = 0.5f - (texelsOutside / DistanceRange);
        return (byte)MathF.Round(Math.Clamp(value, 0, 1) * byte.MaxValue);
    }

    private static void WriteCell(
        List<IconShape> shapes,
        Span<byte> pixels,
        int width)
    {
        for (var y = 0; y < CellSize; y++)
        {
            for (var x = 0; x < CellSize; x++)
            {
                var pixel = pixels.Slice(((y * width) + x) * BytesPerPixel, BytesPerPixel);
                pixel.Fill(GetValue(shapes, new Vector2(x, y)));
            }
        }
    }
}
