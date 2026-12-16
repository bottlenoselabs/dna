// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecording
{
    private const int FrameLength = InputText.MaximumLineLength * (InputQueue.Capacity + 1);
    private const int BufferLength = FrameLength * 2;

    private MemoryBlock _buffer;
    private nint _file;
    private int _length;
    private long _frame;
    private Vector2 _mousePosition;

    public readonly bool IsAlive => !_buffer.IsEmpty;

    public static Result Create(ReadOnlySpan<byte> path, out InputRecording recording)
    {
        recording = default;
        var created = Files.Create(path, out var file);
        if (created.IsError)
        {
            return created.Error;
        }

        var buffer = Memory.Allocator.Allocate(BufferLength);
        if (buffer.IsEmpty)
        {
            Files.Close(file);
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to record the input."u8);
        }

        recording._file = file;
        recording._buffer = buffer;
        return Result.Success;
    }

    public bool BeginFrame(long frame, TimeSpan elapsedTime)
    {
        if (BufferLength - _length < FrameLength && !Flush())
        {
            return false;
        }

        _frame = frame;
        _length += InputText.WriteTime(frame, elapsedTime, _buffer.Bytes[_length..]);
        return true;
    }

    public void WriteEvent(in InputEvent inputEvent)
    {
        _length += InputText.WriteEvent(_frame, inputEvent, ref _mousePosition, _buffer.Bytes[_length..]);
    }

    public bool Destroy()
    {
        if (!IsAlive)
        {
            return true;
        }

        var isFlushed = Flush();
        Files.Close(_file);
        Memory.Allocator.Free(_buffer);
        this = default;
        return isFlushed;
    }

    private bool Flush()
    {
        var isWritten = Files.Write(_file, _buffer.Bytes[.._length]);
        _length = 0;
        return isWritten;
    }
}
