// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public struct GpuShader
{
    private ArrayFrozen<byte> _bytesAndPath;
    private int _pathLength;

    public readonly bool IsAlive => _bytesAndPath.IsAlive;

    [UnscopedRef]
    public readonly ReadOnlySpan<byte> Bytes => _bytesAndPath.IsEmpty ? default : _bytesAndPath.AsSpan()[..^_pathLength];

    [UnscopedRef]
    internal readonly StringSpan Path => _bytesAndPath.IsEmpty ? default : _bytesAndPath.AsSpan()[^_pathLength..];

    public static GpuShader ReadFromFile(StringSpan path)
    {
        if (GpuDevice.Api == GpuApi.None)
        {
            return default;
        }

        Span<byte> cookedPath = stackalloc byte[Files.MaximumPathLength];
        var cookedPathLength = WriteCookedPath(path, cookedPath);
        if (cookedPathLength < 0)
        {
            Log.Error("The path of the shader '{0}' is longer than {1} bytes."u8, path, Files.MaximumPathLength);
            return default;
        }

        return ReadFromFile(path, cookedPath[..cookedPathLength]);
    }

    private static GpuShader ReadFromFile(StringSpan path, ReadOnlySpan<byte> cookedPath)
    {
        var opened = Assets.OpenWithoutLog(cookedPath);
        if (opened.IsError)
        {
            LogNotOpened(path, opened.Error);
            return default;
        }

        var file = opened.Value;
        var size = file.GetSize();
        if (size.IsError)
        {
            file.Close();
            Log.Error("The shader '{0}' couldn't be read: {1}"u8, path, size.Error);
            return default;
        }

        if (size.Value > int.MaxValue - MemoryStackArray.SizeBytes - cookedPath.Length)
        {
            file.Close();
            Log.Error("The shader '{0}' is {1} bytes, more than can be read."u8, path, size.Value);
            return default;
        }

        var bytesAndPath = ArrayFrozen.Create<byte>(Memory.Allocator, (int)size.Value + cookedPath.Length);
        if (!bytesAndPath.IsAlive)
        {
            file.Close();
            Log.Error("There's no memory left for the {0} bytes of the shader '{1}'."u8, size.Value, path);
            return default;
        }

        cookedPath.CopyTo(bytesAndPath.AsSpan()[^cookedPath.Length..]);
        var read = file.Read(bytesAndPath.AsSpan()[..^cookedPath.Length], 0);
        file.Close();
        if (read.IsError || read.Value != size.Value)
        {
            bytesAndPath.Destroy();
            Log.Error("The shader '{0}' couldn't be read to its end."u8, path);
            return default;
        }

        return new GpuShader
        {
            _bytesAndPath = bytesAndPath,
            _pathLength = cookedPath.Length
        };
    }

    public static GpuShader FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return default;
        }

        var copy = ArrayFrozen.Create<byte>(Memory.Allocator, bytes.Length);
        if (!copy.IsAlive)
        {
            Log.Error("There's no memory left for the {0} bytes of a shader."u8, bytes.Length);
            return default;
        }

        bytes.CopyTo(copy.AsSpan());
        return new GpuShader { _bytesAndPath = copy };
    }

    [EndsRef]
    public void Destroy()
    {
        _bytesAndPath.Destroy();
        this = default;
    }

    private static int WriteCookedPath(StringSpan path, Span<byte> destination)
    {
        var apiName = GpuApiFunctions.GetName(GpuDevice.Api).AsUtf8();
        var length = path.Length + apiName.Length + 1;
        if (length > destination.Length)
        {
            return -1;
        }

        var utf8 = path.AsUtf8();
        var nameStart = utf8.LastIndexOf((byte)'/') + 1;
        utf8[..nameStart].CopyTo(destination);
        apiName.CopyTo(destination[nameStart..]);
        destination[nameStart + apiName.Length] = (byte)'/';
        utf8[nameStart..].CopyTo(destination[(nameStart + apiName.Length + 1)..]);
        return length;
    }

    private static void LogNotOpened(StringSpan path, in Error error)
    {
        Span<byte> directory = stackalloc byte[Files.MaximumPathLength];
        var directoryLength = error.Code == ErrorCode.FileMissing ? Assets.ReadCookedAssetsDirectory(directory) : -1;
        if (directoryLength > 0)
        {
            var cookedDirectory = directory[..directoryLength];
            var projectDirectory = GetParent(GetParent(cookedDirectory));
            Log.Error(
                "The shader '{0}' isn't cooked in '{1}'. Cook the game's assets first, from the repository's folder: dotnet run --project src/cs/production/tools/Assetyard -- cook {2} --gpu-api {3}"u8,
                path,
                cookedDirectory,
                projectDirectory,
                GpuApiFunctions.GetName(GpuDevice.Api));
            return;
        }

        Log.Error("The shader '{0}' couldn't be opened: {1}"u8, path, error);
    }

    private static ReadOnlySpan<byte> GetParent(ReadOnlySpan<byte> directory)
    {
        var trimmed = directory.TrimEnd("/\\"u8);
        var end = trimmed.LastIndexOfAny((byte)'/', (byte)'\\');
        return end < 0 ? directory : trimmed[..end];
    }
}
