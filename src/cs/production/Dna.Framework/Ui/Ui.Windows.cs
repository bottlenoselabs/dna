// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumWindowCount = 32;
    private const float WindowPadding = 4;
    private const float FramePaddingX = 3;
    private const float FramePaddingY = 2;
    private const float FrameHeight = UiFont.Height + (FramePaddingY * 2);
    private const float TitleHeight = FrameHeight;
    private const float ArrowOffset = (FrameHeight - UiFont.Width) / 2;
    private const float FirstWindowOffset = 16;
    private const float MinimumWindowWidth = 32;
    private const float ScreenMargin = 16;
    private const float ScrollbarWidth = 6;
    private const float MinimumGrabHeight = 8;
    private const float LinesPerWheelNotch = 3;

    private static ArrayFixed<UiWindow> _windows;
    private static int _windowIndex = -1;
    private static int _topOrder;
    private static uint _windowUnderMouseId;

    public static bool BeginWindow(ReadOnlySpan<byte> title, in UiWindowOptions options)
    {
        if (_windowIndex >= 0)
        {
            Checks.Fail("Ui.BeginWindow was called again before Ui.EndWindow: windows can't be inside each other."u8);
            return false;
        }

        var id = GetId(title);
        var index = FindOrAddWindow(id, options);
        if (index < 0)
        {
            return false;
        }

        _windowIndex = index;
        ref var window = ref _windows[index];
        window.IsHidden = window.LastFrame == 0 && options.Size == Vector2.Zero;
        window.LastFrame = _frameCount;
        window.QuadStart = _windowQuads.Count;
        if (_isPressed && _windowUnderMouseId == id)
        {
            _topOrder++;
            window.Order = _topOrder;
        }

        var label = GetLabel(title);
        window.Size = GetWindowSize(ref window, options, label);
        PushHash(id);
        HandleTitle(ref window);
        DrawTitle(window, label);
        if (window.IsCollapsed)
        {
            _ids.RemoveAt(_ids.Count - 1);
            EndWindowQuads(ref window);
            return false;
        }

        var body = new UiRectangle
        {
            Position = window.Position + new Vector2(0, TitleHeight),
            Size = window.Size - new Vector2(0, TitleHeight)
        };
        AddRectangle(body, UiColors.WindowBackground);
        var contentWidth = window.Size.X - (WindowPadding * 2);
        if (Scroll(ref window, body))
        {
            contentWidth -= ScrollbarWidth;
            body = body with
            {
                Size = body.Size - new Vector2(ScrollbarWidth, 0)
            };
        }

        PushClip(body);
        BeginLayout(body.Position + new Vector2(WindowPadding, WindowPadding - window.Scroll), contentWidth);
        return true;
    }

    public static void EndWindow()
    {
        if (_windowIndex < 0)
        {
            Checks.Fail("Ui.EndWindow was called without a Ui.BeginWindow that returned true."u8);
            return;
        }

        ref var window = ref _windows[_windowIndex];
        window.ContentSize = EndLayout();
        if (window.IsFitted)
        {
            window.Size = GetFittedSize(window);
        }

        PopClip();
        _ids.RemoveAt(_ids.Count - 1);
        EndWindowQuads(ref window);
    }

    private static void InitializeWindows()
    {
        _windows = ArrayFixed.Create<UiWindow>(Memory.Allocator, MaximumWindowCount);
        _ids = ArrayFixed.Create<uint>(Memory.Allocator, MaximumIdDepth);
        _windowIndex = -1;
        _topOrder = 0;
        _windowUnderMouseId = 0;
    }

    private static void ShutdownWindows()
    {
        _ids.Destroy();
        _windows.Destroy();
        _ids = default;
        _windows = default;
    }

    private static void BeginWindows()
    {
        _windowIndex = -1;
        _ids.Clear();
        _windowUnderMouseId = 0;
        var topOrder = int.MinValue;
        foreach (ref readonly var window in _windows)
        {
            if (window.LastFrame == _frameCount - 1 && !window.IsHidden && window.Order > topOrder && Contains(GetWindowRectangle(window), _mousePosition))
            {
                topOrder = window.Order;
                _windowUnderMouseId = window.Id;
            }
        }
    }

    private static bool IsOverWindow(Vector2 position)
    {
        foreach (ref readonly var window in _windows)
        {
            if (window.LastFrame == _frameCount && !window.IsHidden && Contains(GetWindowRectangle(window), position))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInWindowUnderMouse()
    {
        return _windowIndex >= 0 && _windows[_windowIndex].Id == _windowUnderMouseId;
    }

    private static int CopyWindowQuads(Span<UiQuad> destination, int count)
    {
        var quads = _windowQuads.AsSpan();
        var previousOrder = int.MinValue;
        while (true)
        {
            var next = -1;
            for (var i = 0; i < _windows.Count; i++)
            {
                ref readonly var window = ref _windows[i];
                var isDrawn = window.LastFrame == _frameCount && window.Order > previousOrder;
                if (isDrawn && (next < 0 || window.Order < _windows[next].Order))
                {
                    next = i;
                }
            }

            if (next < 0)
            {
                return count;
            }

            ref readonly var nextWindow = ref _windows[next];
            quads.Slice(nextWindow.QuadStart, nextWindow.QuadCount).CopyTo(destination[count..]);
            count += nextWindow.QuadCount;
            previousOrder = nextWindow.Order;
        }
    }

    private static int FindOrAddWindow(uint id, in UiWindowOptions options)
    {
        for (var i = 0; i < _windows.Count; i++)
        {
            if (_windows[i].Id == id)
            {
                return i;
            }
        }

        var offset = FirstWindowOffset * (_windows.Count + 1);
        _topOrder++;
        var window = new UiWindow
        {
            Id = id,
            Position = options.Position == Vector2.Zero ? new Vector2(offset) : options.Position,
            Order = _topOrder
        };
        if (!_windows.Add(window))
        {
            Checks.Fail("The Ui has {0} windows, as many as it can hold."u8, MaximumWindowCount);
            return -1;
        }

        return _windows.Count - 1;
    }

    private static Vector2 GetWindowSize(
        ref UiWindow window,
        in UiWindowOptions options,
        ReadOnlySpan<byte> label)
    {
        window.TitleWidth = TitleHeight + MeasureText(label).X + FramePaddingX;
        window.IsFitted = options.Size == Vector2.Zero;
        var size = window.IsFitted ? GetFittedSize(window) : options.Size;
        if (window.IsCollapsed)
        {
            size.Y = TitleHeight;
        }

        return new Vector2(Math.Max(size.X, MinimumWindowWidth), Math.Max(size.Y, TitleHeight));
    }

    private static Vector2 GetFittedSize(in UiWindow window)
    {
        var scrollbarWidth = window.IsScrolling ? ScrollbarWidth : 0;
        var width = Math.Max(window.ContentSize.X + (WindowPadding * 2) + scrollbarWidth, window.TitleWidth);
        var height = TitleHeight + window.ContentSize.Y + (WindowPadding * 2);
        var lowest = TitleHeight + FrameHeight + (WindowPadding * 2);
        var highest = Math.Max(Size.Y - window.Position.Y - ScreenMargin, lowest);
        return new Vector2(Math.Max(width, MinimumWindowWidth), Math.Min(height, highest));
    }

    private static bool Scroll(ref UiWindow window, in UiRectangle body)
    {
        var visibleHeight = body.Size.Y - (WindowPadding * 2);
        var hiddenHeight = window.ContentSize.Y - visibleHeight;
        window.IsScrolling = hiddenHeight > 0;
        if (!window.IsScrolling)
        {
            window.Scroll = 0;
            return false;
        }

        if (window.Id == _windowUnderMouseId)
        {
            window.Scroll -= _wheel * LinesPerWheelNotch * UiFont.LineHeight;
        }

        var track = new UiRectangle
        {
            Position = new Vector2(body.Position.X + body.Size.X - ScrollbarWidth, body.Position.Y),
            Size = new Vector2(ScrollbarWidth, body.Size.Y)
        };
        var grabHeight = Math.Max(track.Size.Y * visibleHeight / window.ContentSize.Y, MinimumGrabHeight);
        var grabRange = Math.Max(track.Size.Y - grabHeight, 1);
        _ = Press(
            GetId("#scrollbar"u8),
            track,
            out var isHovered,
            out var isHeld);
        if (isHeld)
        {
            var grabbed = (_mousePosition.Y - track.Position.Y - (grabHeight / 2)) / grabRange;
            window.Scroll = Math.Clamp(grabbed, 0, 1) * hiddenHeight;
        }

        window.Scroll = Math.Clamp(window.Scroll, 0, hiddenHeight);
        var grab = new UiRectangle
        {
            Position = track.Position + new Vector2(1, window.Scroll / hiddenHeight * grabRange),
            Size = new Vector2(ScrollbarWidth - 2, grabHeight)
        };
        AddRectangle(track, GetFrameColor(isHovered, false));
        AddRectangle(grab, isHeld ? UiColors.SliderGrabHeld : UiColors.SliderGrab);
        return true;
    }

    private static void HandleTitle(ref UiWindow window)
    {
        var arrow = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(TitleHeight)
        };
        if (Press(
            GetId("#arrow"u8),
            arrow,
            out _,
            out _))
        {
            window.IsCollapsed = !window.IsCollapsed;
        }

        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, TitleHeight)
        };
        _ = Press(
            GetId("#title"u8),
            title,
            out _,
            out var isMoving);
        if (isMoving && !_isPressed)
        {
            window.Position += _mouseMovement;
        }
    }

    private static void DrawTitle(in UiWindow window, ReadOnlySpan<byte> label)
    {
        var border = new UiRectangle
        {
            Position = window.Position - Vector2.One,
            Size = window.Size + new Vector2(2)
        };
        var title = new UiRectangle
        {
            Position = window.Position,
            Size = new Vector2(window.Size.X, TitleHeight)
        };
        var isOnTop = window.Order == _topOrder;
        AddRectangle(border, UiColors.Border);
        AddRectangle(title, isOnTop ? UiColors.TitleOnTop : UiColors.Title);
        var arrowPosition = window.Position + new Vector2(ArrowOffset, FramePaddingY);
        AddText(arrowPosition, window.IsCollapsed ? ">"u8 : "v"u8, UiColors.Text);
        PushClip(title);
        AddText(window.Position + new Vector2(TitleHeight, FramePaddingY), label, UiColors.Text);
        PopClip();
    }

    private static void EndWindowQuads(ref UiWindow window)
    {
        window.QuadCount = window.IsHidden ? 0 : _windowQuads.Count - window.QuadStart;
        _windowIndex = -1;
    }

    private static UiRectangle GetWindowRectangle(in UiWindow window)
    {
        return new UiRectangle
        {
            Position = window.Position,
            Size = window.Size
        };
    }
}
