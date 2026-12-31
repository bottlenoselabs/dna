// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct DrawArena : IDrawJob
{
    public static float BudgetShare => 0.02f;

    public GpuViewport Area { get; init; }

    public Color BackgroundColor { get; init; }

    public WorldFrameDrawer WorldDrawer { get; init; }

    public GlowFrameDrawer GlowDrawer { get; init; }

    public UiFrameDrawer UiDrawer { get; init; }

    public void Draw(in DrawFrame frame)
    {
        if (frame.TryGetRenderTarget(out var renderTarget))
        {
            Draw(frame.Commands, renderTarget);
        }
    }

    private void Draw(GpuCommands commands, GpuTexture renderTarget)
    {
        commands.BeginRenderPass(GlowDrawer.WorldPass);
        WorldDrawer.Draw(commands);
        commands.EndRenderPass();
        GlowDrawer.Blur(commands, WorldDrawer);

        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = BackgroundColor
        };
        commands.BeginRenderPass(renderPass);
        commands.SetViewport(Area);
        GlowDrawer.Draw(commands, WorldDrawer);

        commands.SetViewport(GpuViewport.Create(renderTarget));
        UiDrawer.Draw(commands);
        commands.EndRenderPass();
    }
}
