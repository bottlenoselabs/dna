// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("browser")]
internal static partial class BrowserInput
{
    private const int CodeCapacity = 32;

    public static void PumpEvents()
    {
        Span<byte> code = stackalloc byte[CodeCapacity];
        while (TryTake(code, out var inputEvent))
        {
            Handle(inputEvent, code[..inputEvent.CodeLength]);
        }
    }

    private static void Handle(in BrowserInputEvent inputEvent, ReadOnlySpan<byte> code)
    {
        switch (inputEvent.Type)
        {
            case BrowserInputType.KeyDown:
                Input.SetKey(BrowserKeys.ToKey(code), true);
                break;
            case BrowserInputType.KeyRepeat:
                Input.RepeatKey(BrowserKeys.ToKey(code));
                break;
            case BrowserInputType.KeyUp:
                Input.SetKey(BrowserKeys.ToKey(code), false);
                break;
            case BrowserInputType.MouseDown or BrowserInputType.MouseUp:
                Input.SetMousePosition(inputEvent.Position);
                Input.SetMouseButton(GetMouseButton(inputEvent.Button), inputEvent.Type == BrowserInputType.MouseDown);
                break;
            case BrowserInputType.MouseMove:
                Input.MoveMouse(inputEvent.Position, inputEvent.Delta);
                break;
            case BrowserInputType.MouseWheel:
                Input.SetMousePosition(inputEvent.Position);
                Input.TurnMouseWheel(inputEvent.Delta);
                break;
            case BrowserInputType.ReleaseAll:
                Input.ReleaseAll();
                break;
            default:
                break;
        }
    }

    private static MouseButton GetMouseButton(int button)
    {
        return button switch
        {
            0 => MouseButton.Left,
            1 => MouseButton.Middle,
            2 => MouseButton.Right,
            3 => MouseButton.Back,
            4 => MouseButton.Forward,
            _ => MouseButton.None
        };
    }

    private static bool TryTake(Span<byte> code, out BrowserInputEvent inputEvent)
    {
        inputEvent = default;
        fixed (BrowserInputEvent* result = &inputEvent)
        fixed (byte* codeStart = code)
        {
            unsafe
            {
                return TakeInputEvent(result, codeStart, code.Length) != 0;
            }
        }
    }

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "takeInputEvent")]
    private static unsafe partial int TakeInputEvent(
        BrowserInputEvent* result,
        byte* code,
        int codeCapacity);
}
