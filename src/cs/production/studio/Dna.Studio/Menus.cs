// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class Menus
{
    public static void Show(ref Workspace workspace)
    {
        StudioUi.BeginMenuBar();
        ShowFile(ref workspace);
        ShowPlayback(ref workspace);
        ShowAssistant(ref workspace);
        ShowSound(ref workspace);
        ShowWindow(ref workspace.Panels);
        StudioUi.EndMenuBar();
    }

    private static void ShowFile(ref Workspace workspace)
    {
        if (!StudioUi.BeginMenu("File"u8))
        {
            return;
        }

        workspace.IsQuitting |= StudioUi.MenuItem("Quit"u8);
        StudioUi.EndMenu();
    }

    private static void ShowPlayback(ref Workspace workspace)
    {
        if (!StudioUi.BeginMenu("Playback"u8))
        {
            return;
        }

        ref var run = ref workspace.GameRun;
        ShowPlay(ref workspace);
        var stepOptions = new StudioUiMenuItemOptions { IsDisabled = !run.CanPause };
        if (StudioUi.MenuItem("Step Forward"u8, stepOptions))
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.StepRequest);
        }

        var stopOptions = new StudioUiMenuItemOptions { IsDisabled = !run.IsRunning };
        if (StudioUi.MenuItem("Stop"u8, stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }

        var testOptions = new StudioUiMenuItemOptions { IsDisabled = !workspace.CanPlay };
        if (StudioUi.MenuItem("Test"u8, testOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                false);
        }

        var recordOptions = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = workspace.Recordings.IsPlayRecorded
        };
        if (StudioUi.MenuItem("Record"u8, recordOptions))
        {
            workspace.Recordings.IsPlayRecorded = !workspace.Recordings.IsPlayRecorded;
        }

        var viewOptions = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = run.IsShownInStudio,
            IsDisabled = !GpuSharedTextures.IsSupported
        };
        if (StudioUi.MenuItem("Show Game in DNA Studio"u8, viewOptions))
        {
            run.IsShownInStudio = !run.IsShownInStudio;
        }

        var clearOptions = new StudioUiMenuItemOptions { IsDisabled = run.Diagnostics.Entries.IsEmpty };
        if (StudioUi.MenuItem("Clear Diagnostics"u8, clearOptions))
        {
            DiagnosticsFunctions.Clear(ref run.Diagnostics);
        }

        StudioUi.Separator();
        ShowGames(ref run);
        StudioUi.EndMenu();
    }

    private static void ShowPlay(ref Workspace workspace)
    {
        ref var run = ref workspace.GameRun;
        if (!run.CanPause)
        {
            var playOptions = new StudioUiMenuItemOptions { IsDisabled = !workspace.CanPlay };
            if (StudioUi.MenuItem("Play"u8, playOptions))
            {
                workspace.Play();
            }

            return;
        }

        var isPaused = run.Connection.State == GameClockState.Paused;
        if (StudioUi.MenuItem(isPaused ? "Resume"u8 : "Pause"u8))
        {
            GameRunFunctions.Ask(run, isPaused ? GameConnectionFunctions.ResumeRequest : GameConnectionFunctions.PauseRequest);
        }
    }

    private static void ShowGames(ref GameRun run)
    {
        ReadOnlySpan<byte> games = run.Games.Bytes;
        for (var i = 0; GameListFunctions.TryTakeProject(ref games, out var project); i++)
        {
            var gameOptions = new StudioUiMenuItemOptions
            {
                IsCheckable = true,
                IsChecked = i == run.ChosenGame
            };
            Ui.PushId(i);
            if (StudioUi.MenuItem(GameListFunctions.GetName(project), gameOptions))
            {
                run.ChosenGame = i;
            }

            Ui.PopId();
        }
    }

    private static void ShowAssistant(ref Workspace workspace)
    {
        if (!StudioUi.BeginMenu("Assistant"u8))
        {
            return;
        }

        ref var chat = ref workspace.Chat;
        var captureOptions = new StudioUiMenuItemOptions
        {
            IsDisabled = !CapturedFrameFunctions.CanCapture(workspace.GameRun),
            Shortcut = "F1"u8
        };
        chat.Frame.IsCaptureAsked |= StudioUi.MenuItem("Capture Frame"u8, captureOptions);

        var sendOptions = new StudioUiMenuItemOptions { IsDisabled = !ChatFunctions.CanSend(chat) };
        if (StudioUi.MenuItem("Send Message"u8, sendOptions))
        {
            workspace.Panels.Open(Panel.Assistant);
            ChatFunctions.Send(ref chat, ClaudeCode.ProgramName);
        }

        var stopOptions = new StudioUiMenuItemOptions { IsDisabled = !chat.Program.IsAlive };
        if (StudioUi.MenuItem("Stop Answer"u8, stopOptions))
        {
            ChatFunctions.Stop(ref chat);
        }

        var retryOptions = new StudioUiMenuItemOptions { IsDisabled = !ChatFunctions.CanRetry(chat) };
        if (StudioUi.MenuItem("Retry Answer"u8, retryOptions))
        {
            workspace.Panels.Open(Panel.Assistant);
            ChatFunctions.Retry(ref chat, ClaudeCode.ProgramName);
        }

        StudioUi.Separator();
        var newChatOptions = new StudioUiMenuItemOptions { IsDisabled = chat.Messages.IsEmpty };
        chat.IsNewChatAsked |= StudioUi.MenuItem("New Chat"u8, newChatOptions);

        StudioUi.EndMenu();
    }

    private static void ShowSound(ref Workspace workspace)
    {
        if (!StudioUi.BeginMenu("Sound"u8))
        {
            return;
        }

        ref var sound = ref workspace.Sound;
        var playOptions = new StudioUiMenuItemOptions { IsDisabled = !sound.IsCooked };
        if (StudioUi.MenuItem("Play Sound"u8, playOptions))
        {
            workspace.Player.Play();
        }

        var stopOptions = new StudioUiMenuItemOptions { IsDisabled = !sound.IsBeingMade };
        if (StudioUi.MenuItem("Stop Making Sound"u8, stopOptions))
        {
            SoundDraftFunctions.Stop(ref sound);
        }

        var project = workspace.GameRun.ChosenProject;
        var keepOptions = new StudioUiMenuItemOptions { IsDisabled = !sound.IsCooked || project.IsEmpty };
        if (StudioUi.MenuItem("Keep in Game"u8, keepOptions))
        {
            workspace.Panels.Open(Panel.Sound);
            SoundKeeping.Keep(ref sound, project);
        }

        StudioUi.EndMenu();
    }

    private static void ShowWindow(ref PanelPlaces panels)
    {
        if (!StudioUi.BeginMenu("Window"u8))
        {
            return;
        }

        ShowPanel(
            ref panels,
            Panel.Assistant,
            ref panels.Assistant.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Recordings,
            ref panels.Recordings.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Entities,
            ref panels.Entities.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Sound,
            ref panels.Sound.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Diagnostics,
            ref panels.Diagnostics.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Performance,
            ref panels.Performance.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Memory,
            ref panels.Memory.IsOpen);
        ShowPanel(
            ref panels,
            Panel.Snapshots,
            ref panels.Snapshots.IsOpen);
        StudioUi.Separator();
        if (StudioUi.MenuItem("Reset Layout"u8))
        {
            panels = PanelPlaces.Create();
        }

        StudioUi.EndMenu();
    }

    private static void ShowPanel(
        ref PanelPlaces panels,
        Panel panel,
        ref bool isOpen)
    {
        var options = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = isOpen
        };
        if (!StudioUi.MenuItem(PanelPlaces.GetTitle(panel), options))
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
