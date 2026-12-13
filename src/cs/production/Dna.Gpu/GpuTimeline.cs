// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuTimeline : IEquatable<GpuTimeline>
{
    private const ulong WaitForeverMilliseconds = ulong.MaxValue;

    internal GpuTimeline(nint handle)
    {
        Handle = handle;
    }

    public static bool operator ==(GpuTimeline left, GpuTimeline right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuTimeline left, GpuTimeline right)
    {
        return !left.Equals(right);
    }

    public bool IsCreated => Handle != 0;

    public ulong CompletedValue => (ulong)ObjectiveC.Send(Handle, Selectors.SignaledValue);

    internal nint Handle { get; }

    public void Wait(ulong value)
    {
        _ = ObjectiveC.SendByte(Handle, Selectors.WaitUntilSignaledValueTimeoutMS, (nint)value, unchecked((nint)WaitForeverMilliseconds));
    }

    public bool Equals(GpuTimeline other)
    {
        return Handle == other.Handle;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuTimeline other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Handle.GetHashCode();
    }

    public void Destroy()
    {
        Objects.Release(Handle);
    }
}
