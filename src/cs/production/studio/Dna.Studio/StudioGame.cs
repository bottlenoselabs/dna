// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct StudioGame : IApp
{
    private const float FontPixelsPerScreen = 900;
    private const long LongestWaitForAProgramTicks = TimeSpan.TicksPerSecond / 10;
    private const long LongestWaitForMotionTicks = TimeSpan.TicksPerSecond / 30;

    public static int Run()
    {
        var uiResult = Ui.Initialize(GpuPixelFormat.Bgra8Srgb);
        var widgetsResult = StudioUi.Initialize();
        if (uiResult.IsError || widgetsResult.IsError)
        {
            Log.Error("DNA Studio couldn't be drawn: {0}"u8, uiResult.IsError ? uiResult.Error : widgetsResult.Error);
            StudioUi.Shutdown();
            return 1;
        }

        var workspace = Workspace.Create();
        var isAlive = workspace.IsAlive;
        if (isAlive)
        {
            Show(ref workspace);
            Gpu.WaitIdle();
        }
        else
        {
            Log.Error("There's no memory left for DNA Studio."u8);
        }

        workspace.Destroy();
        StudioUi.Shutdown();
        return isAlive ? 0 : 1;
    }

    private static void Show(ref Workspace workspace)
    {
        var wasProgramRunning = false;
        while (!workspace.IsQuitting && App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                var isCapture = CapturedFrameFunctions.TryHandle(
                    ref workspace.Chat.Frame,
                    workspace.GameRun,
                    inputEvent);
                var isForGame = !isCapture && GameControlFunctions.TryHandle(
                    ref workspace.GameRun.View,
                    workspace.GameRun.Program,
                    inputEvent);
                if (!isCapture && !isForGame)
                {
                    _ = Ui.HandleEvent(inputEvent);
                }
            }

            workspace.Update();
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Ui.BeginFrame(
                    renderTarget.Width,
                    renderTarget.Height,
                    (int)MathF.Round(renderTarget.Height / FontPixelsPerScreen),
                    frame.ElapsedTime);
                StudioUi.BeginFrame();
                ShowPanels(ref workspace);

                var commands = frame.Commands;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = new Color(0, 0, 0)
                };
                commands.BeginRenderPass(renderPass);
                Ui.Draw(commands);
                commands.EndRenderPass();
            }

            GameControlFunctions.Update(ref workspace.GameRun.View, workspace.GameRun.Program);
            frame.End();
            var isProgramRunning = workspace.IsProgramRunning;
            App.WaitForInput(GetLongestWait(workspace, isProgramRunning || wasProgramRunning));
            wasProgramRunning = isProgramRunning;
        }
    }

    private static TimeSpan GetLongestWait(in Workspace workspace, bool isWaitingForAProgram)
    {
        ref readonly var run = ref workspace.GameRun;
        if (workspace.Chat.Question.IsAlive || run.View.Control.IsTaken || (run.View.IsAlive && run.Connection.State == GameClockState.Playing))
        {
            return TimeSpan.Zero;
        }

        if (workspace.Chat.IsAnswering)
        {
            return TimeSpan.FromTicks(LongestWaitForMotionTicks);
        }

        return isWaitingForAProgram ? TimeSpan.FromTicks(LongestWaitForAProgramTicks) : TimeSpan.MaxValue;
    }

    private static void ShowPanels(ref Workspace workspace)
    {
        Menus.Show(ref workspace);
        GameToolbar.Show(ref workspace);
        StatusBar.Show(ref workspace);
        workspace.Panels.ShowDocks(workspace.GameRun.Diagnostics.ErrorCount);
        GameViewPanel.Show(ref workspace);
        if (workspace.Panels.BeginWindow(Panel.Assistant))
        {
            ChatPanel.Show(ref workspace.Chat, workspace.GameRun);
            StudioUi.EndWindow();
        }

        if (workspace.Panels.BeginWindow(Panel.Sound))
        {
            SoundPanel.Show(
                ref workspace.Sound,
                workspace.Player,
                workspace.GameRun.ChosenProject);
            StudioUi.EndWindow();
        }

        if (workspace.Panels.BeginWindow(Panel.Recordings))
        {
            RecordingPanel.Show(
                ref workspace.Recordings,
                ref workspace.GameRun,
                workspace.CanPlay);
            StudioUi.EndWindow();
        }

        if (workspace.Panels.BeginWindow(Panel.Diagnostics))
        {
            DiagnosticsPanel.Show(ref workspace.GameRun.Diagnostics);
            StudioUi.EndWindow();
        }

        var isMetricsVisible = workspace.Panels.IsVisible(Panel.Performance) || workspace.Panels.IsVisible(Panel.Memory);
        GameMetricsFunctions.Update(
            ref workspace.GameRun.Metrics,
            workspace.GameRun.Program,
            workspace.GameRun.Step == GameRunStep.Playing && workspace.GameRun.Connection.IsAlive,
            isMetricsVisible,
            DateTime.Now);
        if (workspace.Panels.BeginWindow(Panel.Performance))
        {
            PerformancePanel.Show(ref workspace.GameRun.Metrics, workspace.GameRun);
            StudioUi.EndWindow();
        }

        if (workspace.Panels.BeginWindow(Panel.Memory))
        {
            MemoryPanel.Show(ref workspace.GameRun.Metrics, workspace.GameRun);
            StudioUi.EndWindow();
        }

        if (workspace.Panels.BeginWindow(Panel.Snapshots))
        {
            MemorySnapshotPanel.Show(ref workspace.GameRun.Snapshots);
            StudioUi.EndWindow();
        }

        GameEntitiesFunctions.Update(
            ref workspace.GameRun.Entities,
            workspace.GameRun.Program,
            workspace.GameRun.Step == GameRunStep.Playing && workspace.GameRun.Connection.IsAlive,
            workspace.Panels.IsVisible(Panel.Entities),
            DateTime.Now);
        if (workspace.Panels.BeginWindow(Panel.Entities))
        {
            EntitiesPanel.Show(ref workspace.GameRun.Entities, workspace.GameRun);
            StudioUi.EndWindow();
        }

        ChatPanel.ShowNewChatQuestion(ref workspace.Chat);
    }
}
