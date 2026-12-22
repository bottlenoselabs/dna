// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct WidgetGame : IGame
{
    private static readonly UiWindowOptions BackOptions = new()
    {
        Position = new Vector2(10, 60),
        Size = new Vector2(150, 150)
    };

    private static readonly UiWindowOptions FrontOptions = new()
    {
        Position = new Vector2(10, 170),
        Size = new Vector2(150, 60)
    };

    public static List<string> Clicks { get; } = [];

    public static List<Vector2> MousePositions { get; } = [];

    public static int Scale { get; set; } = 1;

    public static int Run()
    {
        Clicks.Clear();
        MousePositions.Clear();
        if (Ui.Initialize(GpuFormat.Bgra8Srgb).IsError)
        {
            return 2;
        }

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                MousePositions.Add(inputEvent.MousePosition);
                _ = Ui.HandleEvent(inputEvent);
            }

            Ui.BeginFrame(
                256 * Scale,
                256 * Scale,
                Scale,
                frame.ElapsedTime);
            ShowMenus();
            ShowWindows();
            frame.End();
        }

        return 0;
    }

    private static void ShowMenus()
    {
        Ui.BeginMenuBar();
        if (Ui.BeginMenu("File"u8))
        {
            NoteClick(Ui.MenuItem("Open"u8), "Open");
            NoteClick(Ui.MenuItem("Save as"u8), "Save as");
            Ui.EndMenu();
        }

        Ui.EndMenuBar();
    }

    private static void ShowWindows()
    {
        if (Ui.BeginWindow("Back"u8, BackOptions))
        {
            NoteClick(Ui.Button("Start"u8), "Start");
            for (var row = 0; row < 2; row++)
            {
                Ui.PushId(row);
                NoteClick(Ui.Button("Remove"u8), $"Remove {row}");
                Ui.PopId();
            }

            NoteClick(Ui.Button("Covered"u8), "Covered");
            for (var row = 0; row < 5; row++)
            {
                Ui.Text("A row"u8);
            }

            NoteClick(Ui.Button("Below"u8), "Below");
            Ui.EndWindow();
        }

        if (Ui.BeginWindow("Front"u8, FrontOptions))
        {
            Ui.EndWindow();
        }
    }

    private static void NoteClick(bool isClicked, string name)
    {
        if (isClicked)
        {
            Clicks.Add(name);
        }
    }
}
