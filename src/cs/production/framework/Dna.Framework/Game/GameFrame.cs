// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GameFrame
{
    private readonly long _number;

    internal GameFrame(long number)
    {
        _number = number;
    }

    public GpuCommands Commands => Game.GetFrame(_number).Commands;

    public TimeSpan ElapsedTime => Game.GetFrame(_number).ElapsedTime;

    public bool TryGetRenderTarget(out GpuTexture renderTarget)
    {
        ref var state = ref Game.GetFrame(_number);
        renderTarget = state.RenderTarget;
        return renderTarget.IsAlive;
    }

    public void AddToStateHash(World world)
    {
        ref var state = ref Game.GetFrame(_number);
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
            Game.GetFrame(_number).AddToStateHash(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
        }
    }

    public void AddToStateHash<T>(ReadOnlySpan<T> values)
        where T : unmanaged
    {
        unsafe
        {
            Game.GetFrame(_number).AddToStateHash(MemoryMarshal.AsBytes(values));
        }
    }

    public void End()
    {
        Game.EndFrame(_number);
    }
}
