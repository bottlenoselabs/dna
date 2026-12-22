// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class ImageCooker
{
    public const string CookedExtension = ".texture";
    public const int HeaderSize = 2 * sizeof(int);

    private const string RawExtension = ".png";

    public static bool IsImage(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Cook(string rawPath, string cookedPath)
    {
        if (!PngReader.TryRead(File.ReadAllBytes(rawPath), out var image, out var problem))
        {
            Console.Error.WriteLine($"assetyard: The image '{rawPath}' {problem}.");
            return false;
        }

        var bytes = new byte[HeaderSize + image.Pixels.Length];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, image.Width);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(sizeof(int)), image.Height);
        image.Pixels.CopyTo(bytes, HeaderSize);
        File.WriteAllBytes(cookedPath, bytes);
        return true;
    }
}
