// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenSaves = 60;
    private const int LayoutLineBytes = 64;

    private static ReadOnlySpan<byte> LayoutPath => "Editor.layout"u8;

    private static void LoadLayout()
    {
        State.FramesSinceSave = 0;
        State.IsLayoutKept = !Game.IsRecordingOrReplaying;
        if (!State.IsLayoutKept || !Files.Exists(FileFolder.Game, LayoutPath))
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
        var layout = CreateLayout();
        SetSavedLayout(layout);
        layout.Destroy();
    }

    private static void SaveLayoutNowAndThen()
    {
        State.FramesSinceSave++;
        if (State.FramesSinceSave >= FramesBetweenSaves)
        {
            State.FramesSinceSave = 0;
            SaveLayout();
        }
    }

    private static void SaveLayout()
    {
        if (!State.IsLayoutKept)
        {
            return;
        }

        var layout = CreateLayout();
        if (layout != State.SavedLayout)
        {
            ReplaceLayout(layout);
        }

        layout.Destroy();
    }

    private static void ReplaceLayout(StringBounded layout)
    {
        var written = Files.Replace(FileFolder.Game, LayoutPath, layout.AsUtf8());
        if (written.IsError)
        {
            Log.Error("The in-game editor's layout isn't saved from here on: {0}"u8, written.Error);
            State.IsLayoutKept = false;
            return;
        }

        SetSavedLayout(layout);
    }

    private static void SetSavedLayout(StringBounded layout)
    {
        State.SavedLayout.Destroy();
        State.SavedLayout = StringBounded.Create(Memory.Allocator, layout.Length);
        State.IsLayoutKept = State.SavedLayout.IsAlive && State.SavedLayout.Append(layout.AsUtf8());
    }

    private static void ResetLayout()
    {
        for (var i = 0; i < DockCount; i++)
        {
            State.Docks[i].ActiveWindow = -1;
            State.Docks[i].Size = GetFirstDockSize((EditorUiDock)i);
        }

        for (var i = 0; i < State.Windows.Count; i++)
        {
            ResetWindow(i);
        }
    }

    private static void DestroyLayout()
    {
        State.IsLayoutKept = false;
        State.SavedLayout.Destroy();
        State.SavedLayout = default;
    }

    private static StringBounded CreateLayout()
    {
        var titleBytes = 0;
        for (var i = 0; i < State.Windows.Count; i++)
        {
            titleBytes += GetWindowTitle(i).Length;
        }

        var lineCount = State.Windows.Count + DockCount;
        var layout = Memory.LocalStack.CreateStringBounded((lineCount * LayoutLineBytes) + (2 * titleBytes));
        for (var i = 0; i < State.Windows.Count; i++)
        {
            WriteWindow(i, layout);
        }

        WriteDock(EditorUiDock.Left, layout);
        WriteDock(EditorUiDock.Right, layout);
        WriteDock(EditorUiDock.Bottom, layout);
        return layout;
    }

    private static void WriteWindow(int index, StringBounded layout)
    {
        ref readonly var window = ref State.Windows[index];
        if (window.Dock == GetFirstDock(index) && window.IsOpen == IsOpenAtFirst(index) && window.Position == Vector2.Zero)
        {
            return;
        }

        _ = layout.AppendFormat(
            "window {0} {1} {2} {3} "u8,
            GetDockName(window.Dock),
            window.IsOpen ? "open"u8 : "closed"u8,
            (int)window.Position.X,
            (int)window.Position.Y);
        _ = layout.Append(GetWindowTitle(index));
        _ = layout.Append("\n"u8);
    }

    private static void WriteDock(EditorUiDock dock, StringBounded layout)
    {
        ref readonly var written = ref State.Docks[(int)dock];
        var firstWindow = FindOpenWindow(dock, 0);
        var hasChosenWindow = written.ActiveWindow > firstWindow && FindOpenWindow(dock, written.ActiveWindow) == written.ActiveWindow;
        if (written.Size == GetFirstDockSize(dock) && !hasChosenWindow)
        {
            return;
        }

        _ = layout.AppendFormat("dock {0} {1} "u8, GetDockName(dock), (int)written.Size);
        _ = layout.Append(hasChosenWindow ? GetWindowTitle(written.ActiveWindow) : default);
        _ = layout.Append("\n"u8);
    }

    private static int FindOpenWindow(EditorUiDock dock, int first)
    {
        for (var i = first; i < State.Windows.Count; i++)
        {
            if (State.Windows[i].Dock == dock && State.Windows[i].IsOpen)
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
            else if (kind.SequenceEqual("dock"u8) && dock != EditorUiDock.None)
            {
                ReadDock(dock, line);
            }
        }
    }

    private static void ReadWindow(EditorUiDock dock, ReadOnlySpan<byte> line)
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
            if (State.Windows.Count == State.Windows.Capacity || !AddWindow(line))
            {
                return;
            }

            index = State.Windows.Count - 1;
        }

        ref var window = ref State.Windows[index];
        window.Position = new Vector2(x, y);
        window.Dock = dock;
        window.IsOpen = isOpen;
    }

    private static void ReadDock(EditorUiDock dock, ReadOnlySpan<byte> line)
    {
        if (!TryReadNumber(TakeUntil((byte)' ', ref line), out var size) || size <= 0)
        {
            return;
        }

        State.Docks[(int)dock].Size = size;
        State.Docks[(int)dock].ActiveWindow = FindWindow(line, 0);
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

    private static ReadOnlySpan<byte> GetDockName(EditorUiDock dock)
    {
        return dock switch
        {
            EditorUiDock.Left => "left"u8,
            EditorUiDock.Right => "right"u8,
            EditorUiDock.Bottom => "bottom"u8,
            _ => "floating"u8
        };
    }

    private static bool TryFindDock(ReadOnlySpan<byte> name, out EditorUiDock dock)
    {
        for (var i = 0; i < DockCount; i++)
        {
            dock = (EditorUiDock)i;
            if (name.SequenceEqual(GetDockName(dock)))
            {
                return true;
            }
        }

        dock = default;
        return false;
    }
}
