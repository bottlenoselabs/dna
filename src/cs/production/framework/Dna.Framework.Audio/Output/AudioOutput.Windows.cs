// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal partial struct AudioOutput
{
    private const uint LongestWaitMilliseconds = 250;
    private const int BuffersPerDeviceCheck = AudioMixer.SamplesPerSecond / BufferSampleCount;

    private nint _event;
    private nint _devices;
    private nint _deviceId;
    private nint _client;
    private nint _writer;
    private uint _deviceSampleCount;
    private int _deviceResult;

    [SupportedOSPlatform("windows")]
    private Result CreateOnWindows()
    {
        _event = Kernel32.CreateEvent(0, 0, 0, 0);
        return _event != 0 ? Result.Success : FailOnWindows(Kernel32.GetLastError());
    }

    [SupportedOSPlatform("windows")]
    private Result OpenOnWindows()
    {
        var result = Ole32.Start(0, 0);
        if (result < 0)
        {
            return FailOnWindows(result);
        }

        result = WindowsAudio.CreateDevices(out _devices);
        if (result < 0)
        {
            Ole32.Stop();
            return FailOnWindows(result);
        }

        return Result.Success;
    }

    [SupportedOSPlatform("windows")]
    private void CloseOnWindows()
    {
        if (_devices != 0)
        {
            CloseDevice();
            WindowsAudio.Release(ref _devices);
            Ole32.Stop();
        }
    }

    [SupportedOSPlatform("windows")]
    private void DestroyOnWindows()
    {
        if (_event != 0)
        {
            _ = Kernel32.CloseHandle(_event);
            _event = 0;
        }
    }

    [SupportedOSPlatform("windows")]
    private bool TryGetBufferOnWindows(out Span<float> buffer)
    {
        buffer = default;
        if (!HasDevice && !TryOpenDevice())
        {
            return false;
        }

        var result = WindowsAudio.GetWaitingSampleCount(_client, out var waitingCount);
        if (result >= 0 && _deviceSampleCount - waitingCount < BufferSampleCount)
        {
            return false;
        }

        nint samples = 0;
        if (result >= 0)
        {
            result = WindowsAudio.GetBuffer(_writer, BufferSampleCount, out samples);
        }

        if (result < 0)
        {
            CloseDevice();
            return false;
        }

        unsafe
        {
            buffer = new Span<float>((void*)samples, BufferLength);
        }

        return true;
    }

    [SupportedOSPlatform("windows")]
    private void SendOnWindows()
    {
        var result = WindowsAudio.SendBuffer(_writer, BufferSampleCount);
        if (result < 0 || (_sentCount % BuffersPerDeviceCheck == 0 && IsAnotherDeviceDefault()))
        {
            CloseDevice();
        }
    }

    [SupportedOSPlatform("windows")]
    private bool TryOpenDevice()
    {
        var result = OpenDevice();
        if (result < 0)
        {
            CloseDevice();
        }

        if (result < 0 && result != _deviceResult && result != WindowsAudio.NoDevice)
        {
            Log.Info("The game has no sound for now: Windows gave error {0}."u8, result);
        }

        _deviceResult = result;
        return result >= 0;
    }

    [SupportedOSPlatform("windows")]
    private int OpenDevice()
    {
        var result = WindowsAudio.GetDefaultDevice(_devices, out var device);
        if (result < 0)
        {
            return result;
        }

        result = WindowsAudio.GetDeviceId(device, out _deviceId);
        if (result >= 0)
        {
            result = WindowsAudio.CreateClient(device, out _client);
        }

        WindowsAudio.Release(ref device);
        return result < 0 ? result : StartClient();
    }

    [SupportedOSPlatform("windows")]
    private int StartClient()
    {
        const int SampleBytes = AudioMixer.ChannelCount * sizeof(float);
        var format = new WindowsAudioFormat
        {
            Id = WindowsAudio.FloatSamples,
            ChannelCount = AudioMixer.ChannelCount,
            SamplesPerSecond = AudioMixer.SamplesPerSecond,
            BytesPerSecond = AudioMixer.SamplesPerSecond * SampleBytes,
            SampleBytes = SampleBytes,
            BitsPerChannel = 8 * sizeof(float)
        };
        var result = WindowsAudio.InitializeClient(_client, in format);
        if (result >= 0)
        {
            result = WindowsAudio.GetBufferSampleCount(_client, out _deviceSampleCount);
        }

        if (result >= 0)
        {
            result = WindowsAudio.SetEvent(_client, _event);
        }

        if (result >= 0)
        {
            result = WindowsAudio.CreateWriter(_client, out _writer);
        }

        if (result >= 0)
        {
            result = SendSilence();
        }

        return result < 0 ? result : WindowsAudio.Start(_client);
    }

    [SupportedOSPlatform("windows")]
    private readonly int SendSilence()
    {
        var result = WindowsAudio.GetBuffer(_writer, BufferSampleCount, out var samples);
        if (result < 0)
        {
            return result;
        }

        unsafe
        {
            new Span<float>((void*)samples, BufferLength).Clear();
        }

        return WindowsAudio.SendBuffer(_writer, BufferSampleCount);
    }

    [SupportedOSPlatform("windows")]
    private void CloseDevice()
    {
        if (_client != 0)
        {
            _ = WindowsAudio.Stop(_client);
        }

        WindowsAudio.Release(ref _writer);
        WindowsAudio.Release(ref _client);
        Ole32.Free(_deviceId);
        _deviceId = 0;
    }

    [SupportedOSPlatform("windows")]
    private readonly bool IsAnotherDeviceDefault()
    {
        if (WindowsAudio.GetDefaultDevice(_devices, out var device) < 0)
        {
            return false;
        }

        var result = WindowsAudio.GetDeviceId(device, out var id);
        WindowsAudio.Release(ref device);
        if (result < 0)
        {
            return false;
        }

        bool isAnother;
        unsafe
        {
            var defaultId = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((char*)id);
            var openId = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((char*)_deviceId);
            isAnother = !defaultId.SequenceEqual(openId);
        }

        Ole32.Free(id);
        return isAnother;
    }

    [SupportedOSPlatform("windows")]
    private static Error FailOnWindows(int result)
    {
        return Error.Create(ErrorCode.NativeFunctionFailed, "Windows gave error {0}."u8, result);
    }
}
