// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class Shaders
{
    public static byte[] Numbers => Read(nameof(Numbers));

    public static byte[] Picture => Read(nameof(Picture));

    public static byte[] Triangle => Read(nameof(Triangle));

    private static byte[] Read(string name)
    {
        var path = Encoding.UTF8.GetBytes($"Shaders/{name}.shader");
        var opened = Files.Open(FileFolder.Game, path);
        Assert.False(opened.IsError, Utf8Strings.ToString(opened.Error));
        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out var block);
        reader.Close();
        Assert.False(read.IsError, Utf8Strings.ToString(read.Error));
        var bytes = block.Bytes.ToArray();
        Memory.Allocator.Free(block);
        return bytes;
    }
}
