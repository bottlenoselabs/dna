// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct SavingGame : IApp
{
    public const int Width = 32;
    public const int Height = 16;
    public const int FrameCount = 5;
    private const int AskingFrame = 2;

    public static FileFolder Folder { get; set; }

    public static byte[][] Paths { get; set; } = [];

    public static List<AppImageStatus> Statuses { get; } = [];

    public static ErrorCode Refused { get; private set; }

    public static int Run()
    {
        Statuses.Clear();
        Refused = ErrorCode.None;
        App.IsRunningWhileHidden = true;
        while (Statuses.Count < FrameCount && App.BeginFrame(out var frame))
        {
            Statuses.Add(App.ImageStatus);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = GetColor(Statuses.Count)
                };
                frame.Commands.BeginRenderPass(renderPass);
                frame.Commands.EndRenderPass();
            }

            if (Statuses.Count >= AskingFrame && Statuses.Count - AskingFrame < Paths.Length)
            {
                var asked = App.SaveImage(Folder, Paths[Statuses.Count - AskingFrame]);
                Refused = asked.IsError ? asked.Error.Code : Refused;
            }

            frame.End();
        }

        return 0;
    }

    private static Vector4 GetColor(int frame)
    {
        return frame switch
        {
            AskingFrame => new Vector4(0, 1, 0, 1),
            AskingFrame + 1 => new Vector4(0, 0, 1, 1),
            _ => new Vector4(1, 0, 0, 1)
        };
    }
}
