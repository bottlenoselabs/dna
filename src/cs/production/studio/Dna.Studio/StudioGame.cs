// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct StudioGame : IGame
{
    private const float FontPixelsPerScreen = 900;
    private const long LongestWaitForAProgramTicks = TimeSpan.TicksPerSecond / 10;

    public static int Run()
    {
        var uiResult = Ui.Initialize(GpuFormat.Bgra8Srgb);
        var widgetsResult = EditorUi.Initialize();
        if (uiResult.IsError || widgetsResult.IsError)
        {
            Log.Error("DNA Studio couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : widgetsResult.Error);
            EditorUi.Shutdown();
            return 1;
        }

        var gameRun = GameRun.Create();
        var chat = Chat.Create();
        var sound = SoundDraft.Create();
        var player = SoundPlayer.Create();
        var isAlive = gameRun.IsAlive && chat.IsAlive && sound.IsAlive;
        if (isAlive)
        {
            Show(
                ref gameRun,
                ref chat,
                ref sound,
                ref player);
            GpuDevice.WaitIdle();
        }
        else
        {
            Log.Error("There's no memory left for DNA Studio."u8);
        }

        player.Destroy();
        sound.Destroy();
        chat.Destroy();
        gameRun.Destroy();
        EditorUi.Shutdown();
        return isAlive ? 0 : 1;
    }

    private static void Show(
        ref GameRun gameRun,
        ref Chat chat,
        ref SoundDraft sound,
        ref SoundPlayer player)
    {
        var wasProgramRunning = false;
        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                _ = Ui.HandleEvent(inputEvent);
            }

            GameRunFunctions.Update(ref gameRun);
            ChatFunctions.ReadAnswer(ref chat);
            SoundDraftFunctions.Update(ref sound, !gameRun.IsUsingAssetyard);
            player.Update(ref sound);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Ui.BeginFrame(
                    renderTarget.Width,
                    renderTarget.Height,
                    (int)MathF.Round(renderTarget.Height / FontPixelsPerScreen),
                    frame.ElapsedTime);
                EditorUi.BeginFrame();
                ShowWindow(
                    ref gameRun,
                    ref chat,
                    ref sound,
                    player);

                var commands = frame.Commands;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = new Vector4(0, 0, 0, 1)
                };
                commands.BeginRenderPass(renderPass);
                Ui.Draw(commands);
                commands.EndRenderPass();
            }

            frame.End();
            var isProgramRunning = gameRun.IsRunning || chat.Program.IsAlive || sound.IsBeingMade;
            var isWaitShort = isProgramRunning || wasProgramRunning;
            Game.WaitForInput(isWaitShort ? TimeSpan.FromTicks(LongestWaitForAProgramTicks) : TimeSpan.MaxValue);
            wasProgramRunning = isProgramRunning;
        }
    }

    private static void ShowWindow(
        ref GameRun gameRun,
        ref Chat chat,
        ref SoundDraft sound,
        in SoundPlayer player)
    {
        var windowOptions = new EditorUiWindowOptions { IsFilling = true };
        if (!EditorUi.BeginWindow("DNA Studio"u8, windowOptions))
        {
            return;
        }

        var panelOptions = new EditorUiPanelOptions { IsPadded = true };
        if (EditorUi.BeginPanel("Game"u8, panelOptions))
        {
            GamePanel.Show(ref gameRun, !sound.IsUsingAssetyard);
            EditorUi.EndPanel();
        }

        if (EditorUi.BeginPanel("Sound"u8, panelOptions))
        {
            SoundPanel.Show(
                ref sound,
                player,
                GameListFunctions.GetProject(gameRun.Games.Bytes, gameRun.ChosenGame));
            EditorUi.EndPanel();
        }

        if (EditorUi.BeginPanel("Chat"u8, panelOptions))
        {
            ChatPanel.Show(ref chat);
            EditorUi.EndPanel();
        }

        EditorUi.EndWindow();
    }
}
