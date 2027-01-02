// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuShaderReloads
{
    private static GpuReloadList _reloads;
    private static int _assetChangeCount;
    private static bool _isEnabled;

    public static int ReloadedCount { get; private set; }

    public static void Initialize()
    {
        _isEnabled = Assets.HasRaw();
        _assetChangeCount = HotReload.AssetChangeCount;
    }

    public static void Shutdown()
    {
        var block = _reloads.TakeAll();
        while (!block.IsEmpty)
        {
            var next = block.GetRef<GpuShaderReload>(0).Next;
            Free(block);
            block = next;
        }

        _isEnabled = false;
    }

    public static void Add(scoped in GpuRenderPipelineOptions options, Handle<GpuRenderPipelineState> handle)
    {
        var reload = new GpuShaderReload
        {
            RenderPipeline = handle,
            ColorFormat = options.ColorFormat,
            IsMultisampled = options.IsMultisampled,
            DepthCompare = options.DepthCompare,
            IsDepthWritten = options.IsDepthWritten,
            Blend = options.Blend,
            Cull = options.Cull
        };
        Add(ref reload, options.Shader, options.VertexEntryPoint, options.FragmentEntryPoint);
    }

    public static void Add(scoped in GpuComputePipelineOptions options, Handle<GpuComputePipelineState> handle)
    {
        var reload = new GpuShaderReload
        {
            ComputePipeline = handle,
            IsCompute = true,
            GroupWidth = options.GroupWidth,
            GroupHeight = options.GroupHeight
        };
        Add(ref reload, options.Shader, options.EntryPoint, default);
    }

    public static void Poll()
    {
        if (_assetChangeCount != HotReload.AssetChangeCount)
        {
            _assetChangeCount = HotReload.AssetChangeCount;
            Reload();
        }
    }

    public static void Reload()
    {
        var hasWaited = false;
        var block = _reloads.TakeAll();
        while (!block.IsEmpty)
        {
            ref var reload = ref block.GetRef<GpuShaderReload>(0);
            var next = reload.Next;
            if (IsAlive(reload))
            {
                Reload(ref reload, ref hasWaited);
                _reloads.Add(block, ref reload.Next);
            }
            else
            {
                Free(block);
            }

            block = next;
        }
    }

    private static void Free(MemoryBlock block)
    {
        Memory.Allocator.Free(block.GetRef<GpuShaderReload>(0).Texts);
        Memory.Allocator.Free(block);
    }

    private static void Reload(ref GpuShaderReload reload, ref bool hasWaited)
    {
        var opened = Assets.OpenWithoutLog(reload.Path);
        if (opened.IsError)
        {
            return;
        }

        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out var block);
        reader.Close();
        if (read.IsError)
        {
            return;
        }

        var bytes = block.IsEmpty ? default : block.Bytes;
        var hash = Utf8.GetHash(bytes);
        if (hash == reload.Hash)
        {
            Memory.Allocator.Free(block);
            return;
        }

        reload.Hash = hash;
        if (!hasWaited)
        {
            Gpu.WaitIdle();
            hasWaited = true;
        }

        var shader = GpuShader.FromBytes(bytes);
        Memory.Allocator.Free(block);
        var remade = reload.IsCompute ? RemakeComputePipeline(reload, shader) : RemakeRenderPipeline(reload, shader);
        shader.Destroy();
        if (remade.IsError)
        {
            Log.Error("The shader '{0}' changed, but its pipeline couldn't be made again, so it keeps the one from before: {1}"u8, reload.Path, remade.Error);
            return;
        }

        ReloadedCount++;
        Log.Info("The shader '{0}' was reloaded."u8, reload.Path);
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, reload.Path));
    }

    private static void Add(
        ref GpuShaderReload reload,
        GpuShader shader,
        StringSpan firstEntryPoint,
        StringSpan secondEntryPoint)
    {
        var path = shader.Path;
        if (!_isEnabled || path.IsEmpty)
        {
            return;
        }

        var texts = Memory.Allocator.Allocate(path.Length + firstEntryPoint.Length + secondEntryPoint.Length);
        path.AsUtf8().CopyTo(texts.Bytes);
        firstEntryPoint.AsUtf8().CopyTo(texts.Bytes[path.Length..]);
        secondEntryPoint.AsUtf8().CopyTo(texts.Bytes[(path.Length + firstEntryPoint.Length)..]);
        reload.Texts = texts;
        reload.PathLength = path.Length;
        reload.FirstEntryPointLength = firstEntryPoint.Length;
        reload.Hash = Utf8.GetHash(shader.Bytes);
        var block = Memory.Allocator.Allocate<GpuShaderReload>(1);
        block.GetRef<GpuShaderReload>(0) = reload;
        _reloads.Add(block, ref block.GetRef<GpuShaderReload>(0).Next);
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
            IsMultisampled = reload.IsMultisampled,
            DepthCompare = reload.DepthCompare,
            IsDepthWritten = reload.IsDepthWritten,
            Blend = reload.Blend,
            Cull = reload.Cull
        };
        var state = Gpu.GetRenderPipelineState(options);
        var created = GpuBackend.CreateRenderPipeline(options, ref state);
        if (created.IsError)
        {
            return created.Error;
        }

        Gpu.Replace(Gpu.RenderPipelines, reload.RenderPipeline, state, out var old);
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

        Gpu.Replace(Gpu.ComputePipelines, reload.ComputePipeline, state, out var old);
        GpuBackend.DestroyComputePipeline(old);
        return Result.Success;
    }
}
