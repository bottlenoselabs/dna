// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

internal struct WidgetGame : IApp
{
    private static readonly StudioUiWindowOptions BackOptions = new()
    {
        Position = new Vector2(10, 60),
        Size = new Vector2(150, 150)
    };

    private static readonly StudioUiWindowOptions FrontOptions = new()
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
        if (Ui.Initialize(GpuPixelFormat.Bgra8Srgb).IsError || StudioUi.Initialize().IsError)
        {
            return 2;
        }

        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                MousePositions.Add(inputEvent.MousePosition);
                _ = Ui.HandleEvent(inputEvent);
            }

            Ui.BeginFrame(
                256 * Scale,
                256 * Scale,
                Scale,
                frame.ElapsedTime);
            StudioUi.BeginFrame();
            ShowMenus();
            ShowWindows();
            frame.End();
        }

        StudioUi.Shutdown();
        return 0;
    }

    private static void ShowMenus()
    {
        StudioUi.BeginMenuBar();
        if (StudioUi.BeginMenu("File"u8))
        {
            NoteClick(StudioUi.MenuItem("Open"u8), "Open");
            NoteClick(StudioUi.MenuItem("Save as"u8), "Save as");
            StudioUi.EndMenu();
        }

        StudioUi.EndMenuBar();
    }

    private static void ShowWindows()
    {
        if (StudioUi.BeginWindow("Back"u8, BackOptions))
        {
            NoteClick(StudioUi.Button("Start"u8), "Start");
            for (var row = 0; row < 2; row++)
            {
                Ui.PushId(row);
                NoteClick(StudioUi.Button("Remove"u8), $"Remove {row}");
                Ui.PopId();
            }

            NoteClick(StudioUi.Button("Covered"u8), "Covered");
            for (var row = 0; row < 5; row++)
            {
                StudioUi.Text("A row"u8);
            }

            NoteClick(StudioUi.Button("Below"u8), "Below");
            StudioUi.EndWindow();
        }

        if (StudioUi.BeginWindow("Front"u8, FrontOptions))
        {
            StudioUi.EndWindow();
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
