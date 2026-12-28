// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct GpuShader
{
    private readonly MemoryBlock _block;
    private readonly int _pathLength;

    private GpuShader(MemoryBlock block, int pathLength)
    {
        _block = block;
        _pathLength = pathLength;
    }

    public ReadOnlySpan<byte> Bytes => _block.IsEmpty ? default : _block.Bytes[..^_pathLength];

    internal ReadOnlySpan<byte> Path => _block.IsEmpty ? default : _block.Bytes[^_pathLength..];

    public static GpuShader ReadFromFile(ReadOnlySpan<byte> path)
    {
        Span<byte> cookedPath = stackalloc byte[Files.MaximumPathLength];
        var cookedPathLength = WriteCookedPath(path, cookedPath);
        if (cookedPathLength < 0)
        {
            Log.Error("The path of the shader '{0}' is longer than {1} bytes."u8, path, Files.MaximumPathLength);
            return default;
        }

        return ReadFromFile(path, cookedPath[..cookedPathLength]);
    }

    private static GpuShader ReadFromFile(ReadOnlySpan<byte> path, ReadOnlySpan<byte> cookedPath)
    {
        var opened = Files.OpenWithoutLog(FileFolder.Assets, cookedPath);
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

        if (size.Value > int.MaxValue - cookedPath.Length)
        {
            file.Close();
            Log.Error("The shader '{0}' is {1} bytes, more than can be read."u8, path, size.Value);
            return default;
        }

        var block = Memory.Allocator.Allocate(cookedPath.Length + (int)size.Value);
        if (block.IsEmpty)
        {
            file.Close();
            Log.Error("There's no memory left for the {0} bytes of the shader '{1}'."u8, size.Value, path);
            return default;
        }

        cookedPath.CopyTo(block.Bytes[^cookedPath.Length..]);
        var read = file.Read(block.Bytes[..^cookedPath.Length], 0);
        file.Close();
        if (read.IsError || read.Value != size.Value)
        {
            Memory.Allocator.Free(block);
            Log.Error("The shader '{0}' couldn't be read to its end."u8, path);
            return default;
        }

        return new GpuShader(block, cookedPath.Length);
    }

    public static GpuShader FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return default;
        }

        var block = Memory.Allocator.Allocate(bytes.Length);
        if (block.IsEmpty)
        {
            Log.Error("There's no memory left for the {0} bytes of a shader."u8, bytes.Length);
            return default;
        }

        bytes.CopyTo(block.Bytes);
        return new GpuShader(block, 0);
    }

    internal static GpuShader FromBlock(MemoryBlock block)
    {
        return new GpuShader(block, 0);
    }

    [EndsRef]
    public void Destroy()
    {
        if (!_block.IsEmpty)
        {
            Memory.Allocator.Free(_block);
        }
    }

    private static int WriteCookedPath(ReadOnlySpan<byte> path, Span<byte> destination)
    {
        var apiName = GetApiName();
        var length = path.Length + apiName.Length + 1;
        if (length > destination.Length)
        {
            return -1;
        }

        var nameStart = path.LastIndexOf((byte)'/') + 1;
        path[..nameStart].CopyTo(destination);
        apiName.CopyTo(destination[nameStart..]);
        destination[nameStart + apiName.Length] = (byte)'/';
        path[nameStart..].CopyTo(destination[(nameStart + apiName.Length + 1)..]);
        return length;
    }

    private static void LogNotOpened(ReadOnlySpan<byte> path, in Error error)
    {
        Span<byte> directory = stackalloc byte[Files.MaximumPathLength];
        var directoryLength = error.Code == ErrorCode.FileMissing ? Files.ReadCookedAssetsDirectory(directory) : -1;
        if (directoryLength > 0)
        {
            var cookedDirectory = directory[..directoryLength];
            var projectDirectory = GetParent(GetParent(cookedDirectory));
            Log.Error(
                "The shader '{0}' isn't cooked in '{1}'. Cook the game's assets first, from the repository's folder: dotnet run --project src/cs/production/tools/Assetyard -- cook {2} --gpu-api {3}"u8,
                path,
                cookedDirectory,
                projectDirectory,
                GetApiName());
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

    private static ReadOnlySpan<byte> GetApiName()
    {
        return GpuDevice.Api switch
        {
            GpuApi.Metal => "Metal"u8,
            GpuApi.Vulkan => "Vulkan"u8,
            GpuApi.WebGpu => "WebGpu"u8,
            _ => "None"u8
        };
    }
}
