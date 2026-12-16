// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuTimeline
{
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    private readonly Handle<GpuTimelineState> _handle;

    internal GpuTimeline(Handle<GpuTimelineState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => GpuDevice.Timelines.IsAlive && GpuDevice.Timelines.Contains(_handle);

    public ulong CompletedValue => (ulong)ObjectiveC.Send(SharedEvent, Selectors.SignaledValue);

    internal nint SharedEvent => State.SharedEvent;

    private ref GpuTimelineState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTimeline was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTimelineState>();
            }

            return ref GpuDevice.Timelines.Get(_handle);
        }
    }

    public void Wait(ulong value)
    {
        _ = ObjectiveC.SendByte(SharedEvent, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public void Destroy()
    {
        if (GpuDevice.Remove(GpuDevice.Timelines, _handle, out var state))
        {
            Objects.Release(state.SharedEvent);
        }
    }
}
