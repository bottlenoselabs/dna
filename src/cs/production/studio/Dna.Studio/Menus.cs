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
        ShowAssistant(ref workspace.Chat);
        ShowSound(ref workspace);
        ShowWindow(ref workspace.SoundPlace);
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
        var playOptions = new EditorUiMenuItemOptions { IsDisabled = !workspace.CanPlay };
        if (EditorUi.MenuItem("Play"u8, playOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                true);
        }

        var stopOptions = new EditorUiMenuItemOptions { IsDisabled = !run.IsRunning };
        if (EditorUi.MenuItem("Stop"u8, stopOptions))
        {
            GameRunFunctions.Stop(ref run);
        }

        if (EditorUi.MenuItem("Test"u8, playOptions))
        {
            GameRunFunctions.Start(
                ref run,
                run.ChosenProject,
                false);
        }

        EditorUi.Separator();
        ShowGames(ref run);
        EditorUi.EndMenu();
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

    private static void ShowAssistant(ref Chat chat)
    {
        if (!EditorUi.BeginMenu("Assistant"u8))
        {
            return;
        }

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
            workspace.SoundPlace.IsOpen = true;
            SoundKeeping.Keep(ref sound, project);
        }

        EditorUi.EndMenu();
    }

    private static void ShowWindow(ref PanelPlace soundPlace)
    {
        if (!EditorUi.BeginMenu("Window"u8))
        {
            return;
        }

        var soundOptions = new EditorUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = soundPlace.IsOpen
        };
        if (EditorUi.MenuItem("Sound"u8, soundOptions))
        {
            soundPlace.IsOpen = !soundPlace.IsOpen;
        }

        EditorUi.Separator();
        if (EditorUi.MenuItem("Reset Layout"u8))
        {
            soundPlace = PanelPlace.Create();
        }

        EditorUi.EndMenu();
    }
}
