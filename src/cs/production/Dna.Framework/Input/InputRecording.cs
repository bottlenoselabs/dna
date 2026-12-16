// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecording
{
    private const int FrameLength = InputText.MaximumLineLength * (InputQueue.Capacity + 2);
    private const int BufferLength = FrameLength * 2;

    private MemoryBlock _buffer;
    private File _file;
    private int _length;
    private long _frame;
    private Vector2 _mousePosition;

    public readonly bool IsAlive => !_buffer.IsEmpty;

    public static Result Create(ReadOnlySpan<byte> path, out InputRecording recording)
    {
        recording = default;
        var created = File.Create(path);
        if (created.IsError)
        {
            return created.Error;
        }

        var file = created.Value;

        var buffer = Memory.Allocator.Allocate(BufferLength);
        if (buffer.IsEmpty)
        {
            file.Close();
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

    public void WriteState(ulong stateHash)
    {
        _length += InputText.WriteState(_frame, stateHash, _buffer.Bytes[_length..]);
    }

    public bool Destroy()
    {
        if (!IsAlive)
        {
            return true;
        }

        var isFlushed = Flush();
        _file.Close();
        Memory.Allocator.Free(_buffer);
        this = default;
        return isFlushed;
    }

    private bool Flush()
    {
        var isWritten = !_file.Write(_buffer.Bytes[.._length]).IsError;
        _length = 0;
        return isWritten;
    }
}
