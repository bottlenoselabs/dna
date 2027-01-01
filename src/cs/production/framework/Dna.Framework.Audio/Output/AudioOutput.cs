// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal partial struct AudioOutput
{
    public const int BufferCount = 4;
    public const int BufferSampleCount = 240;
    public const int BufferLength = BufferSampleCount * AudioMixer.ChannelCount;

    private int _signal;
    private int _heardCount;
    private int _sentCount;

    public static bool IsSupported => TargetPlatform.IsMacOS || TargetPlatform.IsWindows;

    public readonly bool HasDevice => (TargetPlatform.IsMacOS && _queue != 0) || (TargetPlatform.IsWindows && _client != 0);

    public Result Create()
    {
        return TargetPlatform.IsWindows ? CreateOnWindows() : Result.Success;
    }

    public void Destroy()
    {
        if (TargetPlatform.IsWindows)
        {
            DestroyOnWindows();
        }
    }

    public Result Open()
    {
        if (TargetPlatform.IsMacOS)
        {
            return OpenOnMacOS();
        }

        return TargetPlatform.IsWindows ? OpenOnWindows() : new Error(ErrorCode.NotSupported, "DNA can't play sounds on this platform."u8);
    }

    public void Close()
    {
        if (TargetPlatform.IsMacOS)
        {
            CloseOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            CloseOnWindows();
        }
    }

    public bool TryGetBuffer(out Span<float> buffer)
    {
        if (TargetPlatform.IsWindows)
        {
            return TryGetBufferOnWindows(out buffer);
        }

        buffer = default;
        if (_sentCount - Volatile.Read(ref _heardCount) == BufferCount)
        {
            return false;
        }

        if (TargetPlatform.IsMacOS)
        {
            buffer = GetBufferOnMacOS(GetBufferIndex());
        }

        return true;
    }

    public Result Send()
    {
        var index = GetBufferIndex();
        _sentCount++;
        if (TargetPlatform.IsWindows)
        {
            SendOnWindows();
        }

        return TargetPlatform.IsMacOS ? SendOnMacOS(index) : Result.Success;
    }

    private readonly int GetBufferIndex()
    {
        return (int)((uint)_sentCount % BufferCount);
    }

    public int GetSignal()
    {
        return Volatile.Read(ref _signal);
    }

    public void Wait(int signal)
    {
        if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.WaitForHandle(_event, LongestWaitMilliseconds);
            return;
        }

        unsafe
        {
            ThreadSignal.Wait((int*)Unsafe.AsPointer(ref _signal), signal);
        }
    }

    public void Wake()
    {
        if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.SetEvent(_event);
            return;
        }

        _ = Interlocked.Increment(ref _signal);
        unsafe
        {
            ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref _signal));
        }
    }
}
