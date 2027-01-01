// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct LineBuffer
{
    private MemoryBlock _bytes;
    private int _start;
    private int _end;

    public readonly bool IsAlive => !_bytes.IsEmpty;

    public static LineBuffer Create(int capacity)
    {
        return new LineBuffer { _bytes = Memory.Allocator.Allocate<byte>(capacity) };
    }

    public Span<byte> GetFree()
    {
        var bytes = _bytes.Bytes;
        bytes[_start.._end].CopyTo(bytes);
        _end -= _start;
        _start = 0;
        return bytes[_end..];
    }

    public void Advance(int length)
    {
        _end += length;
    }

    public bool TryTakeLine(out StringSpan line)
    {
        var waiting = _bytes.Bytes[_start.._end];
        var length = waiting.IndexOf((byte)'\n');
        var isFull = !waiting.IsEmpty && waiting.Length == _bytes.Length;
        if (length < 0 && !isFull)
        {
            line = default;
            return false;
        }

        var isWhole = length >= 0;
        line = (isWhole ? waiting[..length] : waiting).TrimEnd((byte)'\r');
        _start += isWhole ? length + 1 : waiting.Length;
        return true;
    }

    public StringSpan TakeRest()
    {
        var rest = _bytes.Bytes[_start.._end];
        _start = 0;
        _end = 0;
        return rest;
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_bytes);
        this = default;
    }
}
