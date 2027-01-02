// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct DrawPlanet : IDrawJob
{
    private static readonly Color SpaceColor = Color.FromHex("#0d0f1d"u8);

    public static float BudgetShare => 0.01f;

    public GpuViewport Area { get; init; }

    public GpuTexture ColorTarget { get; init; }

    public GpuTexture DepthTarget { get; init; }

    public SpaceFrameDrawer SpaceDrawer { get; init; }

    public GlobeFrameDrawer GlobeDrawer { get; init; }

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
        var renderPass = new GpuRenderPass
        {
            ColorTarget = ColorTarget,
            ClearColor = SpaceColor,
            ResolveTarget = renderTarget,
            DepthTarget = DepthTarget
        };
        commands.BeginRenderPass(renderPass);
        commands.SetViewport(Area);
        SpaceDrawer.Draw(commands);
        GlobeDrawer.Draw(commands);
        commands.SetViewport(GpuViewport.Create(renderTarget));
        UiDrawer.Draw(commands);
        commands.EndRenderPass();
    }
}
