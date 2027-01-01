// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class SelectedEntity
{
    public static void Show(
        World world,
        in GpuViewport gameArea,
        float stepFraction)
    {
        var camera = world.Get<Camera>();
        if (StudioSelection.TryTakeClick(out var click))
        {
            var position = camera.GetWorldPosition(click - gameArea.Position, gameArea.Size);
            var part = Sprites.FindAt(world, position, camera, stepFraction);
            StudioSelection.Select(world, FindWhole(part));
        }

        var isShown = Sprites.TryGetBounds(
            world,
            StudioSelection.Entity,
            camera,
            stepFraction,
            out var bounds);
        if (isShown)
        {
            AddOutline(bounds, camera, gameArea);
        }
    }

    private static Entity FindWhole(Entity part)
    {
        var whole = part;
        while (!part.IsNone)
        {
            whole = part;
            part = part.GetTarget<ChildOf>();
        }

        return whole;
    }

    private static void AddOutline(
        in Aabb bounds,
        Camera camera,
        in GpuViewport gameArea)
    {
        var topLeft = camera.GetPositionInImage(new Vector2(bounds.Minimum.X, bounds.Maximum.Y), gameArea.Size);
        var bottomRight = camera.GetPositionInImage(new Vector2(bounds.Maximum.X, bounds.Minimum.Y), gameArea.Size);
        var width = Ui.FrameSettings.FocusWidth;
        var outline = new UiRectangle
        {
            Position = ((gameArea.Position + topLeft) / Ui.Scale) - new Vector2(width),
            Size = ((bottomRight - topLeft) / Ui.Scale) + new Vector2(width * 2)
        };
        var options = new UiRectangleOptions
        {
            BorderWidth = width,
            BorderColor = Ui.Colors.Accent
        };
        var shownArea = new UiRectangle
        {
            Position = gameArea.Position / Ui.Scale,
            Size = gameArea.Size / Ui.Scale
        };
        Ui.PushClip(shownArea);
        Ui.AddRectangle(outline, default, options);
        Ui.PopClip();
    }
}
