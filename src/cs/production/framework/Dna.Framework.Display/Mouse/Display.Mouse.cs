// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static MemoryLock _mouseAreaLock;
    private static DisplayArea _mouseArea;
    private static bool _isMouseAreaChanged;
    private static bool _wasMouseToKeep;
    private static bool _wasMouseToHide;

    public static DisplayArea MouseArea
    {
        get
        {
            _mouseAreaLock.Enter();
            var area = _mouseArea;
            _mouseAreaLock.Exit();
            return area;
        }

        set
        {
            _mouseAreaLock.Enter();
            var isChanged = _mouseArea.Position != value.Position || _mouseArea.Size != value.Size;
            _mouseArea = value;
            _mouseAreaLock.Exit();
            if (isChanged)
            {
                Volatile.Write(ref _isMouseAreaChanged, true);
            }
        }
    }

    private static bool IsMouseToHide => IsMouseHidden && !Settings.IsReplaying;

    private static bool IsMouseToKeep => (IsMouseHidden || IsMouseKeptInWindow) && !Settings.IsReplaying;

    private static bool IsMouseToChange =>
        Volatile.Read(ref _wasMouseToKeep) != IsMouseToKeep
        || Volatile.Read(ref _wasMouseToHide) != IsMouseToHide
        || Volatile.Read(ref _isMouseAreaChanged);

    private static void KeepMouse()
    {
        var isToHide = IsMouseToHide;
        var isToKeep = IsMouseToKeep;
        Volatile.Write(ref _isMouseAreaChanged, false);
        Volatile.Write(ref _wasMouseToKeep, isToKeep);
        Volatile.Write(ref _wasMouseToHide, isToHide);
        foreach (var entry in Windows)
        {
            if (TargetPlatform.IsWindows)
            {
                WindowsMouse.Update(entry.Value, isToKeep, isToHide);
            }
            else if (TargetPlatform.IsMacOS)
            {
                ref readonly var state = ref entry.Value;
                var area = MouseArea;
                AppleMouse.Update(
                    state.Window,
                    isToKeep && !state.IsChangingFullScreen,
                    isToHide,
                    area.Position,
                    area.Size);
            }
        }
    }
}
