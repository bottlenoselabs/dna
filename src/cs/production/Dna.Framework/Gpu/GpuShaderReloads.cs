// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

internal static class GpuShaderReloads
{
    private const double PollMilliseconds = 250;

    private static ArrayDynamic<GpuShaderReload> _reloads;
    private static bool _isEnabled;
    private static long _polledAt;
    private static ulong _changesHash;

    public static int ReloadedCount { get; private set; }

    internal static ReadOnlySpan<byte> ChangesPath => ".cooked"u8;

    public static void Initialize()
    {
        _isEnabled = Files.HasCookedAssetsFolder();
        _changesHash = _isEnabled ? ReadChangesHash() : 0;
        _polledAt = Stopwatch.GetTimestamp();
    }

    public static void Shutdown()
    {
        if (_reloads.IsAlive)
        {
            foreach (ref var reload in _reloads.AsSpan())
            {
                Memory.Allocator.Free(reload.Texts);
            }

            _reloads.Destroy();
            _reloads = default;
        }

        _isEnabled = false;
    }

    public static void Add(scoped in GpuRenderPipelineOptions options, Id<GpuRenderPipelineState> id)
    {
        var reload = new GpuShaderReload
        {
            RenderPipeline = id,
            ColorFormat = options.ColorFormat,
            DepthCompare = options.DepthCompare,
            IsDepthWritten = options.IsDepthWritten
        };
        Add(ref reload, options.Shader, options.VertexEntryPoint, options.FragmentEntryPoint);
    }

    public static void Add(scoped in GpuComputePipelineOptions options, Id<GpuComputePipelineState> id)
    {
        var reload = new GpuShaderReload
        {
            ComputePipeline = id,
            IsCompute = true,
            GroupWidth = options.GroupWidth,
            GroupHeight = options.GroupHeight
        };
        Add(ref reload, options.Shader, options.EntryPoint, default);
    }

    public static void Poll()
    {
        if (!_isEnabled || !_reloads.IsAlive || _reloads.IsEmpty || Stopwatch.GetElapsedTime(_polledAt).TotalMilliseconds < PollMilliseconds)
        {
            return;
        }

        _polledAt = Stopwatch.GetTimestamp();
        var changesHash = ReadChangesHash();
        if (changesHash == _changesHash)
        {
            return;
        }

        _changesHash = changesHash;
        Reload();
    }

    public static void Reload()
    {
        if (!_reloads.IsAlive)
        {
            return;
        }

        var hasWaited = false;
        for (var i = _reloads.Count - 1; i >= 0; i--)
        {
            ref var reload = ref _reloads[i];
            if (!IsAlive(reload))
            {
                Memory.Allocator.Free(reload.Texts);
                _reloads.RemoveAtSwapBack(i);
                continue;
            }

            var opened = Files.OpenWithoutLog(FileFolder.Assets, reload.Path);
            if (opened.IsError)
            {
                continue;
            }

            var reader = opened.Value;
            var read = reader.ReadAll(Memory.Allocator, out var block);
            reader.Close();
            if (read.IsError)
            {
                continue;
            }

            var hash = StringUtf8.GetHash(block.IsEmpty ? default : block.Bytes);
            if (hash == reload.Hash)
            {
                Memory.Allocator.Free(block);
                continue;
            }

            reload.Hash = hash;
            if (!hasWaited)
            {
                GpuBackend.WaitIdle();
                hasWaited = true;
            }

            var shader = GpuShader.FromBlock(block);
            var remade = reload.IsCompute ? RemakeComputePipeline(reload, shader) : RemakeRenderPipeline(reload, shader);
            shader.Destroy();
            if (remade.IsError)
            {
                Log.Error("The shader '{0}' changed, but its pipeline couldn't be made again, so it keeps the one from before: {1}"u8, reload.Path, remade.Error);
                continue;
            }

            ReloadedCount++;
            Log.Info("The shader '{0}' was reloaded."u8, reload.Path);
        }
    }

    private static void Add(
        ref GpuShaderReload reload,
        GpuShader shader,
        ReadOnlySpan<byte> firstEntryPoint,
        ReadOnlySpan<byte> secondEntryPoint)
    {
        var path = shader.Path;
        if (!_isEnabled || path.IsEmpty)
        {
            return;
        }

        if (!_reloads.IsAlive)
        {
            _reloads = ArrayDynamic.Create<GpuShaderReload>(Memory.Allocator);
        }

        var texts = Memory.Allocator.Allocate(path.Length + firstEntryPoint.Length + secondEntryPoint.Length);
        if (texts.IsEmpty)
        {
            return;
        }

        path.CopyTo(texts.Bytes);
        firstEntryPoint.CopyTo(texts.Bytes[path.Length..]);
        secondEntryPoint.CopyTo(texts.Bytes[(path.Length + firstEntryPoint.Length)..]);
        reload.Texts = texts;
        reload.PathLength = path.Length;
        reload.FirstEntryPointLength = firstEntryPoint.Length;
        reload.Hash = StringUtf8.GetHash(shader.Bytes);
        if (!_reloads.Add(reload))
        {
            Memory.Allocator.Free(texts);
        }
    }

    private static bool IsAlive(in GpuShaderReload reload)
    {
        return reload.IsCompute ? new GpuComputePipeline(reload.ComputePipeline).IsAlive : new GpuRenderPipeline(reload.RenderPipeline).IsAlive;
    }

    private static Result RemakeRenderPipeline(in GpuShaderReload reload, GpuShader shader)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = reload.FirstEntryPoint,
            FragmentEntryPoint = reload.SecondEntryPoint,
            ColorFormat = reload.ColorFormat,
            DepthCompare = reload.DepthCompare,
            IsDepthWritten = reload.IsDepthWritten
        };
        var state = GpuDevice.GetRenderPipelineState(options);
        var created = GpuBackend.CreateRenderPipeline(options, ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        GpuDevice.Replace(GpuDevice.RenderPipelines, reload.RenderPipeline, state, out var old);
        GpuBackend.DestroyRenderPipeline(old);
        return Result.Success;
    }

    private static Result RemakeComputePipeline(in GpuShaderReload reload, GpuShader shader)
    {
        var options = new GpuComputePipelineOptions
        {
            Shader = shader,
            EntryPoint = reload.FirstEntryPoint,
            GroupWidth = reload.GroupWidth,
            GroupHeight = reload.GroupHeight
        };
        var created = GpuBackend.CreateComputePipeline(options, reload.GroupHeight == 0 ? 1 : reload.GroupHeight, out var state);
        if (created.IsError)
        {
            return created.Error;
        }

        GpuDevice.Replace(GpuDevice.ComputePipelines, reload.ComputePipeline, state, out var old);
        GpuBackend.DestroyComputePipeline(old);
        return Result.Success;
    }

    private static ulong ReadChangesHash()
    {
        var opened = Files.OpenWithoutLog(FileFolder.Assets, ChangesPath);
        if (opened.IsError)
        {
            return 0;
        }

        Span<byte> text = stackalloc byte[64];
        var reader = opened.Value;
        var read = reader.Read(text, 0);
        reader.Close();
        return read.IsError ? 0 : StringUtf8.GetHash(text[..read.Value]);
    }
}
