// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct StudioGame : IGame
{
    private const float FontPixelsPerScreen = 900;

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
        if (gameRun.IsAlive && chat.IsAlive)
        {
            Show(ref gameRun, ref chat);
            GpuDevice.WaitIdle();
        }
        else
        {
            Log.Error("There's no memory left for DNA Studio."u8);
        }

        var exitCode = gameRun.IsAlive && chat.IsAlive ? 0 : 1;
        chat.Destroy();
        gameRun.Destroy();
        EditorUi.Shutdown();
        return exitCode;
    }

    private static void Show(ref GameRun gameRun, ref Chat chat)
    {
        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                _ = Ui.HandleEvent(inputEvent);
            }

            GameRunFunctions.Update(ref gameRun);
            ChatFunctions.ReadAnswer(ref chat);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Ui.BeginFrame(
                    renderTarget.Width,
                    renderTarget.Height,
                    (int)MathF.Round(renderTarget.Height / FontPixelsPerScreen),
                    frame.ElapsedTime);
                EditorUi.BeginFrame();
                ShowWindow(ref gameRun, ref chat);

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
        }
    }

    private static void ShowWindow(ref GameRun gameRun, ref Chat chat)
    {
        var windowOptions = new EditorUiWindowOptions { IsFilling = true };
        if (!EditorUi.BeginWindow("DNA Studio"u8, windowOptions))
        {
            return;
        }

        var panelOptions = new EditorUiPanelOptions { IsPadded = true };
        if (EditorUi.BeginPanel("Game"u8, panelOptions))
        {
            GamePanel.Show(ref gameRun);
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
