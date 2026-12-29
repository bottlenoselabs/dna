// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class Menus
{
    public static void Show(ref Workspace workspace)
    {
        EditorUi.BeginMenuBar();
        ShowFile(ref workspace);
        ShowPlayback(ref workspace);
        ShowAssistant(ref workspace);
        ShowSound(ref workspace);
        ShowWindow(ref workspace.Panels);
        EditorUi.EndMenuBar();
    }

    private static void ShowFile(ref Workspace workspace)
    {
        if (!EditorUi.BeginMenu("File"u8))
        {
            return;
        }

        workspace.IsQuitting |= EditorUi.MenuItem("Quit"u8);
        EditorUi.EndMenu();
    }

    private static void ShowPlayback(ref Workspace workspace)
    {
        if (!EditorUi.BeginMenu("Playback"u8))
        {
            return;
        }

        ref var run = ref workspace.GameRun;
        ShowPlay(ref workspace);
        var stepOptions = new EditorUiMenuItemOptions { IsDisabled = !run.CanPause };
        if (EditorUi.MenuItem("Step Forward"u8, stepOptions))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.StepRequest);
        }

        var stopOptions = new EditorUiMenuItemOptions { IsDisabled = !run.IsRunning };
        if (EditorUi.MenuItem("Stop"u8, stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }

        var testOptions = new EditorUiMenuItemOptions { IsDisabled = !workspace.CanPlay };
        if (EditorUi.MenuItem("Test"u8, testOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                false);
        }

        var recordOptions = new EditorUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = workspace.Recordings.IsPlayRecorded
        };
        if (EditorUi.MenuItem("Record"u8, recordOptions))
        {
            workspace.Recordings.IsPlayRecorded = !workspace.Recordings.IsPlayRecorded;
        }

        var clearOptions = new EditorUiMenuItemOptions { IsDisabled = run.Diagnostics.Entries.IsEmpty };
        if (EditorUi.MenuItem("Clear Diagnostics"u8, clearOptions))
        {
            DiagnosticsFunctions.Clear(ref run.Diagnostics);
        }

        EditorUi.Separator();
        ShowGames(ref run);
        EditorUi.EndMenu();
    }

    private static void ShowPlay(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        if (!run.CanPause)
        {
            var playOptions = new EditorUiMenuItemOptions { IsDisabled = !workspace.CanPlay };
            if (EditorUi.MenuItem("Play"u8, playOptions))
            {
                workspace.Play();
            }

            return;
        }

        var isPaused = run.Connection.State == GameClockState.Paused;
        if (EditorUi.MenuItem(isPaused ? "Resume"u8 : "Pause"u8))
        {
            GameRunFunctions.Ask(run, isPaused ? GameConnectionFunctions.ResumeRequest : GameConnectionFunctions.PauseRequest);
        }
    }

    private static void ShowGames(ref GameRun run)
    {
        ReadOnlySpan<byte> games = run.Games.Bytes;
        for (var i = 0; GameListFunctions.TryTakeProject(ref games, out var project); i++)
        {
            var gameOptions = new EditorUiMenuItemOptions
            {
                IsCheckable = true,
                IsChecked = i == run.ChosenGame
            };
            Ui.PushId(i);
            if (EditorUi.MenuItem(GameListFunctions.GetName(project), gameOptions))
            {
                run.ChosenGame = i;
            }

            Ui.PopId();
        }
    }

    private static void ShowAssistant(ref Workspace workspace)
    {
        if (!EditorUi.BeginMenu("Assistant"u8))
        {
            return;
        }

        ref var chat = ref workspace.Chat;
        var sendOptions = new EditorUiMenuItemOptions { IsDisabled = !ChatFunctions.CanSend(chat) };
        if (EditorUi.MenuItem("Send Message"u8, sendOptions))
        {
            ChatFunctions.Send(ref chat, ClaudeCode.ProgramName);
        }

        var stopOptions = new EditorUiMenuItemOptions { IsDisabled = !chat.Program.IsAlive };
        if (EditorUi.MenuItem("Stop Answer"u8, stopOptions))
        {
            ChatFunctions.Stop(ref chat);
        }

        var retryOptions = new EditorUiMenuItemOptions { IsDisabled = !ChatFunctions.CanRetry(chat) };
        if (EditorUi.MenuItem("Retry Answer"u8, retryOptions))
        {
            ChatFunctions.Retry(ref chat, ClaudeCode.ProgramName);
        }

        EditorUi.Separator();
        ref var capture = ref workspace.Capture;
        var captureOptions = new EditorUiMenuItemOptions { IsDisabled = !FrameCaptureFunctions.CanCapture(capture, workspace.GameRun) };
        if (EditorUi.MenuItem("Capture Frame"u8, captureOptions))
        {
            FrameCaptureFunctions.Capture(ref capture, ref workspace.GameRun);
        }

        var removeOptions = new EditorUiMenuItemOptions { IsDisabled = !capture.Picture.IsAlive || capture.Status == FrameCaptureStatus.Waiting };
        capture.IsRemoveAsked |= EditorUi.MenuItem("Remove Frame"u8, removeOptions);

        EditorUi.Separator();
        var newChatOptions = new EditorUiMenuItemOptions { IsDisabled = chat.Messages.IsEmpty };
        chat.IsNewChatAsked |= EditorUi.MenuItem("New Chat"u8, newChatOptions);

        EditorUi.EndMenu();
    }

    private static void ShowSound(ref Workspace workspace)
    {
        if (!EditorUi.BeginMenu("Sound"u8))
        {
            return;
        }

        ref var sound = ref workspace.Sound;
        var playOptions = new EditorUiMenuItemOptions { IsDisabled = !sound.IsCooked };
        if (EditorUi.MenuItem("Play Sound"u8, playOptions))
        {
            workspace.Player.Play();
        }

        var stopOptions = new EditorUiMenuItemOptions { IsDisabled = !sound.IsBeingMade };
        if (EditorUi.MenuItem("Stop Making Sound"u8, stopOptions))
        {
            SoundDraftFunctions.Stop(ref sound);
        }

        var project = workspace.GameRun.ChosenProject;
        var keepOptions = new EditorUiMenuItemOptions { IsDisabled = !sound.IsCooked || project.IsEmpty };
        if (EditorUi.MenuItem("Keep in Game"u8, keepOptions))
        {
            workspace.Panels.Open(Panel.Sound);
            SoundKeeping.Keep(ref sound, project);
        }

        EditorUi.EndMenu();
    }

    private static void ShowWindow(ref PanelPlaces panels)
    {
        if (!EditorUi.BeginMenu("Window"u8))
        {
            return;
        }

        ShowPanel(
            ref panels,
            Panel.Recordings,
            ref panels.Recordings.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Sound,
            ref panels.Sound.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Diagnostics,
            ref panels.Diagnostics.IsOpen);
        EditorUi.Separator();
        if (EditorUi.MenuItem("Reset Layout"u8))
        {
            panels = PanelPlaces.Create();
        }

        EditorUi.EndMenu();
    }

    private static void ShowPanel(
        ref PanelPlaces panels,
        Panel panel,
        ref bool isOpen)
    {
        var options = new EditorUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = isOpen
        };
        if (!EditorUi.MenuItem(PanelPlaces.GetTitle(panel), options))
        {
            return;
        }

        if (isOpen)
        {
            isOpen = false;
        }
        else
        {
            panels.Open(panel);
        }
    }
}
