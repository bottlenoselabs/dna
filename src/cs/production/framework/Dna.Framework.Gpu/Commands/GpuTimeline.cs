// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuTimeline
{
    private readonly Handle<GpuTimelineState> _handle;

    internal GpuTimeline(Handle<GpuTimelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Timelines.IsAlive && Gpu.Timelines.Contains(_handle);

    public ulong CompletedValue => GpuBackend.GetCompletedValue(ref State);

    internal ref GpuTimelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTimeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTimelineState>();
            }

            return ref Gpu.Timelines.Get(_handle);
        }
    }

    public void Wait(ulong value)
    {
        GpuBackend.WaitForTimeline(State, value);
    }

    public void Destroy()
    {
        if (Gpu.Remove(Gpu.Timelines, _handle, out var state))
        {
            GpuBackend.DestroyTimeline(state);
        }
    }
}
