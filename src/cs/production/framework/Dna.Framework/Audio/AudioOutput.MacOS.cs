// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal partial struct AudioOutput
{
    private nint _queue;
    private AudioOutputBuffers _buffers;

    [SupportedOSPlatform("macos")]
    private Result CreateOnMacOS()
    {
        const int SampleBytes = AudioMixer.ChannelCount * sizeof(float);
        var format = new AudioFormat
        {
            SamplesPerSecond = AudioMixer.SamplesPerSecond,
            Id = AudioQueue.LinearSamples,
            Flags = AudioQueue.FloatSamples | AudioQueue.PackedSamples,
            PacketBytes = SampleBytes,
            SamplesPerPacket = 1,
            SampleBytes = SampleBytes,
            ChannelCount = AudioMixer.ChannelCount,
            BitsPerChannel = 8 * sizeof(float)
        };
        unsafe
        {
            nint queue = 0;
            var result = AudioQueue.Create(&format, &MarkHeard, (nint)Unsafe.AsPointer(ref this), 0, 0, 0, &queue);
            if (result != 0)
            {
                return Fail(result);
            }

            _queue = queue;
            for (var i = 0; i < BufferCount; i++)
            {
                AudioQueueBuffer* buffer = null;
                result = AudioQueue.AllocateBuffer(_queue, BufferLength * sizeof(float), &buffer);
                if (result != 0)
                {
                    return Fail(result);
                }

                _buffers[i] = (nint)buffer;
                GetBufferOnMacOS(i).Clear();
                var sent = Send();
                if (sent.IsError)
                {
                    return sent.Error;
                }
            }

            result = AudioQueue.Start(_queue, 0);
            return result == 0 ? Result.Success : Fail(result);
        }
    }

    [SupportedOSPlatform("macos")]
    private void DestroyOnMacOS()
    {
        if (_queue != 0)
        {
            _ = AudioQueue.Destroy(_queue, 1);
            _queue = 0;
        }
    }

    [SupportedOSPlatform("macos")]
    private readonly Span<float> GetBufferOnMacOS(int index)
    {
        unsafe
        {
            return new Span<float>(((AudioQueueBuffer*)_buffers[index])->Data, BufferLength);
        }
    }

    [SupportedOSPlatform("macos")]
    private readonly Result SendOnMacOS(int index)
    {
        unsafe
        {
            var buffer = (AudioQueueBuffer*)_buffers[index];
            buffer->DataBytes = BufferLength * sizeof(float);
            var result = AudioQueue.Enqueue(_queue, buffer, 0, 0);
            return result == 0 ? Result.Success : Fail(result);
        }
    }

    [SupportedOSPlatform("macos")]
    [UnmanagedCallersOnly]
    private static void MarkHeard(
        nint output,
        nint queue,
        AudioQueueBuffer* buffer)
    {
        unsafe
        {
            ref var state = ref *(AudioOutput*)output;
            _ = Interlocked.Increment(ref state._heardCount);
            state.Wake();
        }
    }

    [SupportedOSPlatform("macos")]
    private static Error Fail(int result)
    {
        return Error.Create(ErrorCode.NativeFunctionFailed, "macOS gave error {0}."u8, result);
    }
}
