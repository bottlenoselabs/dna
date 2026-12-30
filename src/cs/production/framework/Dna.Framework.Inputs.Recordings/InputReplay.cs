// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputReplay
{
    private MemoryBlock _text;
    private bool _isAlive;
    private bool _hasSize;
    private bool _hasWidget;
    private bool _isWidgetNew;
    private int _position;
    private long _stateFrame;
    private ulong _stateHash;
    private Vector2 _mousePosition;

    public readonly bool IsAlive => _isAlive;

    public long FrameCount { get; private set; }

    public readonly MemoryBlock Text => _text;

    public readonly bool HasSize => _hasSize;

    public int Width { get; private set; }

    public int Height { get; private set; }

    public readonly bool IsWithoutImage => HasSize && Width == 0;

    public readonly bool HasWidget => _hasWidget;

    public static Result Create(StringSpan path, out InputReplay replay)
    {
        replay = default;
        var read = ReadText(path, out var text, out var frameCount);
        if (read.IsError)
        {
            return read.Error;
        }

        replay._text = text;
        replay._isAlive = true;
        replay.FrameCount = frameCount;
        replay._isWidgetNew = true;
        return Result.Success;
    }

    public static Result ReadText(
        StringSpan path,
        out MemoryBlock text,
        out long frameCount)
    {
        frameCount = 0;
        var read = ReadFile(path, out text);
        if (read.IsError)
        {
            return read.Error;
        }

        if (InputRecordingFile.IsBinary(text.Bytes))
        {
            var file = text;
            var converted = InputRecordingFile.ToText(file.Bytes, path, out text);
            Memory.Allocator.Free(file);
            if (converted.IsError)
            {
                return converted.Error;
            }
        }

        var checkedText = Check(text.Bytes, path, out frameCount);
        if (checkedText.IsError)
        {
            Memory.Allocator.Free(text);
            text = default;
            return checkedText.Error;
        }

        return Result.Success;
    }

    public static ReadOnlySpan<byte> GetLine(
        ReadOnlySpan<byte> text,
        int position,
        out int next)
    {
        var rest = text[position..];
        var end = rest.IndexOf((byte)'\n');
        next = end < 0 ? text.Length : position + end + 1;
        return end < 0 ? rest : rest[..end];
    }

    public bool TryTakeNewWidget(out ReadOnlySpan<byte> names)
    {
        names = default;
        if (!_isWidgetNew)
        {
            return false;
        }

        _isWidgetNew = false;
        _hasWidget = TryFindWidget(out names);
        return _hasWidget;
    }

    public Result ReadFrame(
        long frame,
        Vector2? widgetPosition,
        ref TimeSpan elapsedTime)
    {
        var text = _text.Bytes;
        while (_position < text.Length)
        {
            var line = GetLine(text, _position, out var next);
            var mousePosition = _mousePosition;
            var kind = InputText.ReadLine(line, ref mousePosition, out var lineFrame, out var lineTime, out var lineStateHash, out var inputEvent);
            if (kind != InputTextLine.Empty && lineFrame > frame)
            {
                return Result.Success;
            }

            _position = next;
            _mousePosition = mousePosition;
            if (kind == InputTextLine.Time)
            {
                elapsedTime = lineTime;
            }
            else if (kind == InputTextLine.Size)
            {
                InputText.GetSize(line, out var width, out var height);
                _hasSize = true;
                Width = width;
                Height = height;
            }
            else if (kind == InputTextLine.State)
            {
                _stateFrame = lineFrame;
                _stateHash = lineStateHash;
            }
            else if (kind == InputTextLine.Event)
            {
                Input.Replay(inputEvent);
            }
            else if (kind == InputTextLine.Widget)
            {
                if (widgetPosition is not { } position)
                {
                    return Error.Create(ErrorCode.NotFound, "The Ui didn't show the widget {0} in the frame before, or it can't be clicked, is out of sight, or is behind a window."u8, InputText.GetWidgetNames(line));
                }

                MoveMouseTo(position);
                _isWidgetNew = true;
            }
        }

        return Result.Success;
    }

    public readonly bool TryGetStateHash(long frame, out ulong stateHash)
    {
        stateHash = _stateHash;
        return _stateFrame == frame && frame != 0;
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_text);
        this = default;
    }

    private void MoveMouseTo(Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position,
            MouseMovement = position - _mousePosition
        };
        Input.Replay(inputEvent);
        _mousePosition = position;
    }

    private readonly bool TryFindWidget(out ReadOnlySpan<byte> names)
    {
        var text = _text.Bytes;
        var position = _position;
        while (position < text.Length)
        {
            var line = GetLine(text, position, out position);
            var mousePosition = Vector2.Zero;
            var kind = InputText.ReadLine(line, ref mousePosition, out _, out _, out _, out _);
            if (kind == InputTextLine.Widget)
            {
                names = InputText.GetWidgetNames(line);
                return true;
            }
        }

        names = default;
        return false;
    }

    private static Result ReadFile(StringSpan path, out MemoryBlock bytes)
    {
        bytes = default;
        var opened = Files.OpenWithoutLog(FileFolder.System, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out bytes);
        reader.Close();
        return read.IsError ? read.Error : Result.Success;
    }

    private static Result Check(
        ReadOnlySpan<byte> text,
        StringSpan path,
        out long frameCount)
    {
        frameCount = 0;
        var mousePosition = Vector2.Zero;
        var position = 0;
        var lineNumber = 0;
        var widgetFrame = 0L;
        while (position < text.Length)
        {
            lineNumber++;
            var line = GetLine(text, position, out position);
            var kind = InputText.ReadLine(line, ref mousePosition, out var frame, out _, out _, out _);
            if (kind == InputTextLine.Damaged)
            {
                return Error.Create(ErrorCode.NotParsed, "Line {0} of the input recording '{1}' isn't a frame's time, size, state, input event, widget or part of a match: '{2}'."u8, lineNumber, path, line);
            }

            if (kind != InputTextLine.Empty && frame < frameCount)
            {
                return Error.Create(ErrorCode.NotParsed, "Line {0} of the input recording '{1}' is for frame {2}, after a line for frame {3}."u8, lineNumber, path, frame, frameCount);
            }

            if (kind == InputTextLine.Widget && frame == widgetFrame)
            {
                return Error.Create(ErrorCode.NotParsed, "Line {0} of the input recording '{1}' moves the mouse to a second widget in frame {2}, and a frame can have one."u8, lineNumber, path, frame);
            }

            widgetFrame = kind == InputTextLine.Widget ? frame : widgetFrame;
            frameCount = Math.Max(frameCount, frame);
        }

        return Result.Success;
    }
}
