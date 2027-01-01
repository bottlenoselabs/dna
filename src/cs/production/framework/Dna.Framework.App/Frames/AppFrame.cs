// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct AppFrame
{
    private readonly long _number;

    internal AppFrame(long number)
    {
        _number = number;
    }

    public GpuCommands Commands => App.GetFrame(_number).Commands;

    public MemoryAllocatorLinearCpu MemoryCpu => new(App.GetStack(ref App.GetFrame(_number)));

    public MemoryAllocatorLinearGpu MemoryGpu => Commands.MemoryGpu;

    public TimeSpan ElapsedTime => App.GetFrame(_number).ElapsedTime;

    public ReadOnlySpan<InputEvent> InputEvents
    {
        get
        {
            ref var state = ref App.GetFrame(_number);
            return state.InputEvents.AsSpan()[..state.InputEventCount];
        }
    }

    public bool TryGetRenderTarget(out GpuTexture renderTarget)
    {
        ref var state = ref App.GetFrame(_number);
        renderTarget = state.RenderTarget;
        return renderTarget.IsAlive;
    }

    public void AddToStateHash(World world)
    {
        ref var state = ref App.GetFrame(_number);
        if (state.IsStateChecked)
        {
            AddToStateHash(world.GetStateHash());
        }
    }

    public void AddToStateHash<T>(in T value)
        where T : unmanaged
    {
        unsafe
        {
            App.GetFrame(_number).AddToStateHash(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
        }
    }

    public void AddToStateHash<T>(ReadOnlySpan<T> values)
        where T : unmanaged
    {
        unsafe
        {
            App.GetFrame(_number).AddToStateHash(MemoryMarshal.AsBytes(values));
        }
    }

    public void EndUpdate()
    {
        App.EndUpdate(_number);
    }

    public void BeginDraw()
    {
        App.BeginDraw(_number);
    }

    [EndsRef]
    public void Draw<TDraw>(in TDraw draw)
        where TDraw : unmanaged, IDrawJob
    {
        App.DrawFrame(_number, draw);
    }

    [EndsRef]
    public void End()
    {
        App.EndFrame(_number);
    }
}
