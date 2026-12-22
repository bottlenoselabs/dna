// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenSaves = 60;

    private static StringDynamic _layout;
    private static StringDynamic _savedLayout;
    private static int _framesSinceSave;
    private static bool _isLayoutKept;

    private static ReadOnlySpan<byte> LayoutPath => "Editor.layout"u8;

    private static void LoadLayout()
    {
        _framesSinceSave = 0;
        _isLayoutKept = !Game.IsRecordingOrReplaying;
        if (!_isLayoutKept || !Files.Exists(FileFolder.Game, LayoutPath))
        {
            return;
        }

        var file = Files.Open(FileFolder.Game, LayoutPath);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            Log.Error("The in-game editor's layout couldn't be read: {0}"u8, read.Error);
            return;
        }

        ReadLayout(block.Bytes);
        Memory.Allocator.Free(block);
        _ = WriteLayout(_savedLayout);
    }

    private static void SaveLayoutNowAndThen()
    {
        _framesSinceSave++;
        if (_framesSinceSave >= FramesBetweenSaves)
        {
            _framesSinceSave = 0;
            SaveLayout();
        }
    }

    private static void SaveLayout()
    {
        if (!_isLayoutKept || !WriteLayout(_layout) || _layout == _savedLayout)
        {
            return;
        }

        var file = Files.Create(FileFolder.Game, LayoutPath);
        var written = file.Write(_layout.AsUtf8());
        file.Close();
        if (written.IsError)
        {
            Log.Error("The in-game editor's layout isn't saved from here on: {0}"u8, written.Error);
            _isLayoutKept = false;
            return;
        }

        _savedLayout.Clear();
        _ = _savedLayout.Append(_layout.AsUtf8());
    }

    private static void ResetLayout()
    {
        for (var i = 0; i < _docks.Count; i++)
        {
            _docks[i].ActiveWindow = -1;
            _docks[i].Size = GetFirstDockSize((UiDock)i);
        }

        for (var i = 0; i < _windows.Count; i++)
        {
            ResetWindow(i);
        }
    }

    private static void DestroyLayout()
    {
        _isLayoutKept = false;
        _layout.Destroy();
        _layout = default;
        _savedLayout.Destroy();
        _savedLayout = default;
    }

    private static bool WriteLayout(StringDynamic text)
    {
        text.Clear();
        var isWhole = true;
        for (var i = 0; i < _windows.Count; i++)
        {
            isWhole &= WriteWindow(i, text);
        }

        return isWhole &&
            WriteDock(UiDock.Left, text) &&
            WriteDock(UiDock.Right, text) &&
            WriteDock(UiDock.Bottom, text);
    }

    private static bool WriteWindow(int index, StringDynamic text)
    {
        ref readonly var window = ref _windows[index];
        if (window.Dock == GetFirstDock(index) && window.IsOpen == IsOpenAtFirst(index) && window.Position == Vector2.Zero)
        {
            return true;
        }

        return text.AppendFormat(
                "window {0} {1} {2} {3} "u8,
                GetDockName(window.Dock),
                window.IsOpen ? "open"u8 : "closed"u8,
                (int)window.Position.X,
                (int)window.Position.Y) &&
            text.Append(window.Title.AsUtf8()) &&
            text.Append("\n"u8);
    }

    private static bool WriteDock(UiDock dock, StringDynamic text)
    {
        ref readonly var written = ref _docks[(int)dock];
        var firstWindow = FindOpenWindow(dock, 0);
        var hasChosenWindow = written.ActiveWindow > firstWindow && FindOpenWindow(dock, written.ActiveWindow) == written.ActiveWindow;
        if (written.Size == GetFirstDockSize(dock) && !hasChosenWindow)
        {
            return true;
        }

        var title = hasChosenWindow ? _windows[written.ActiveWindow].Title.AsUtf8() : default;
        return text.AppendFormat(
                "dock {0} {1} "u8,
                GetDockName(dock),
                (int)written.Size) &&
            text.Append(title) &&
            text.Append("\n"u8);
    }

    private static int FindOpenWindow(UiDock dock, int first)
    {
        for (var i = first; i < _windows.Count; i++)
        {
            if (_windows[i].Dock == dock && _windows[i].IsOpen)
            {
                return i;
            }
        }

        return -1;
    }

    private static void ReadLayout(ReadOnlySpan<byte> text)
    {
        while (!text.IsEmpty)
        {
            var line = TakeUntil((byte)'\n', ref text);
            if (line.EndsWith("\r"u8))
            {
                line = line[..^1];
            }

            var kind = TakeUntil((byte)' ', ref line);
            if (!TryFindDock(TakeUntil((byte)' ', ref line), out var dock))
            {
                continue;
            }

            if (kind.SequenceEqual("window"u8))
            {
                ReadWindow(dock, line);
            }
            else if (kind.SequenceEqual("dock"u8) && dock != UiDock.None)
            {
                ReadDock(dock, line);
            }
        }
    }

    private static void ReadWindow(UiDock dock, ReadOnlySpan<byte> line)
    {
        var isOpen = TakeUntil((byte)' ', ref line).SequenceEqual("open"u8);
        var isWhole = TryReadNumber(TakeUntil((byte)' ', ref line), out var x);
        isWhole &= TryReadNumber(TakeUntil((byte)' ', ref line), out var y);
        if (!isWhole || line.IsEmpty)
        {
            return;
        }

        var index = FindWindow(line, 0);
        if (index < 0)
        {
            if (_windows.Count == _windows.Capacity || !AddWindow(line))
            {
                return;
            }

            index = _windows.Count - 1;
        }

        ref var window = ref _windows[index];
        window.Position = new Vector2(x, y);
        window.Dock = dock;
        window.IsOpen = isOpen;
    }

    private static void ReadDock(UiDock dock, ReadOnlySpan<byte> line)
    {
        if (!TryReadNumber(TakeUntil((byte)' ', ref line), out var size) || size <= 0)
        {
            return;
        }

        _docks[(int)dock].Size = size;
        _docks[(int)dock].ActiveWindow = FindWindow(line, 0);
    }

    private static ReadOnlySpan<byte> TakeUntil(byte end, scoped ref ReadOnlySpan<byte> text)
    {
        var length = text.IndexOf(end);
        var taken = length < 0 ? text : text[..length];
        text = length < 0 ? default : text[(length + 1)..];
        return taken;
    }

    private static bool TryReadNumber(ReadOnlySpan<byte> text, out int number)
    {
        const int maximumDigitCount = 9;

        number = 0;
        var isNegative = text.StartsWith("-"u8);
        var digits = isNegative ? text[1..] : text;
        if (digits.IsEmpty || digits.Length > maximumDigitCount)
        {
            return false;
        }

        foreach (var digit in digits)
        {
            if (digit is < (byte)'0' or > (byte)'9')
            {
                return false;
            }

            number = (number * 10) + digit - '0';
        }

        number = isNegative ? -number : number;
        return true;
    }

    private static ReadOnlySpan<byte> GetDockName(UiDock dock)
    {
        return dock switch
        {
            UiDock.Left => "left"u8,
            UiDock.Right => "right"u8,
            UiDock.Bottom => "bottom"u8,
            _ => "floating"u8
        };
    }

    private static bool TryFindDock(ReadOnlySpan<byte> name, out UiDock dock)
    {
        for (var i = 0; i < DockCount; i++)
        {
            dock = (UiDock)i;
            if (name.SequenceEqual(GetDockName(dock)))
            {
                return true;
            }
        }

        dock = default;
        return false;
    }
}
