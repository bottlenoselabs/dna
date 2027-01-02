// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal struct ShapesGame : IApp
{
    private const float RadiansPerSecond = 0.5f;

    public static int Run()
    {
        var batchOptions = new ShapeBatchOptions { ColorFormat = GpuPixelFormat.Bgra8Srgb };
        var created = ShapeBatch.Create(batchOptions);
        if (created.IsError)
        {
            Log.Error("The shapes couldn't be drawn: {0}"u8, created.Error);
            return 1;
        }

        var shapes = created.Value;
        var clearColor = Color.FromHex("#16181d"u8);
        var rotation = 0f;

        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    shapes.Destroy();
                    return 0;
                }
            }

            rotation = (rotation + ((float)frame.ElapsedTime.TotalSeconds * RadiansPerSecond)) % MathF.Tau;

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var imageSize = new Vector2(renderTarget.Width, renderTarget.Height);
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor
                };
                Gallery.Add(ref shapes, rotation);
                var drawer = shapes.CreateFrameDrawer(
                    Gallery.GetWorldToClip(imageSize),
                    imageSize,
                    frame.MemoryCpu,
                    frame.MemoryGpu);
                drawer.DrawLayers(frame.Commands);
                frame.Commands.BeginRenderPass(renderPass);
                drawer.Draw(frame.Commands);
                frame.Commands.EndRenderPass();
            }

            frame.End();
        }

        shapes.Destroy();
        return 0;
    }
}
