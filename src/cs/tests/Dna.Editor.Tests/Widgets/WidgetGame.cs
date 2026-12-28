// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

internal struct WidgetGame : IGame
{
    private static readonly EditorUiWindowOptions BackOptions = new()
    {
        Position = new Vector2(10, 60),
        Size = new Vector2(150, 150)
    };

    private static readonly EditorUiWindowOptions FrontOptions = new()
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
        if (Ui.Initialize(GpuFormat.Bgra8Srgb).IsError || EditorUi.Initialize().IsError)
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
            EditorUi.BeginFrame();
            ShowMenus();
            ShowWindows();
            frame.End();
        }

        EditorUi.Shutdown();
        return 0;
    }

    private static void ShowMenus()
    {
        EditorUi.BeginMenuBar();
        if (EditorUi.BeginMenu("File"u8))
        {
            NoteClick(EditorUi.MenuItem("Open"u8), "Open");
            NoteClick(EditorUi.MenuItem("Save as"u8), "Save as");
            EditorUi.EndMenu();
        }

        EditorUi.EndMenuBar();
    }

    private static void ShowWindows()
    {
        if (EditorUi.BeginWindow("Back"u8, BackOptions))
        {
            NoteClick(EditorUi.Button("Start"u8), "Start");
            for (var row = 0; row < 2; row++)
            {
                Ui.PushId(row);
                NoteClick(EditorUi.Button("Remove"u8), $"Remove {row}");
                Ui.PopId();
            }

            NoteClick(EditorUi.Button("Covered"u8), "Covered");
            for (var row = 0; row < 5; row++)
            {
                EditorUi.Text("A row"u8);
            }

            NoteClick(EditorUi.Button("Below"u8), "Below");
            EditorUi.EndWindow();
        }

        if (EditorUi.BeginWindow("Front"u8, FrontOptions))
        {
            EditorUi.EndWindow();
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
