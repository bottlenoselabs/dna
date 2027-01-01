// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class CapturedFrameFunctions
{
    public const int MaximumSide = 1568;

    private const int BytesPerPixel = 4;

    public static bool CanCapture(in GameRun run)
    {
        return run.View.Shown.IsAlive;
    }

    public static bool TryHandle(
        ref CapturedFrame frame,
        in GameRun run,
        in InputEvent inputEvent)
    {
        if (inputEvent is not { Type: InputEventType.KeyDown, Key: Key.F1 } || !CanCapture(run))
        {
            return false;
        }

        frame.IsCaptureAsked = true;
        return true;
    }

    public static bool Update(ref CapturedFrame frame, ref GameRun run)
    {
        if (frame.IsRemoveAsked)
        {
            Destroy(ref frame);
        }

        if (!frame.IsCaptureAsked)
        {
            return false;
        }

        frame.IsCaptureAsked = false;
        if (!CanCapture(run))
        {
            return false;
        }

        Capture(ref frame, run);
        if (run.Connection.State == GameClockState.Playing)
        {
            GameRunFunctions.Ask(run, GameConnectionFunctions.PauseRequest);
        }

        if (run.View.Control.IsTaken)
        {
            GameControlFunctions.GiveBack(ref run.View, run.Program);
        }

        return true;
    }

    public static void Destroy(ref CapturedFrame frame)
    {
        if (frame.Picture.IsAlive)
        {
            GpuDevice.WaitIdle();
            frame.Picture.Destroy();
        }

        Memory.Allocator.Free(frame.Png);
        frame.GameName.Destroy();
        var isCaptureAsked = frame.IsCaptureAsked;
        frame = default;
        frame.IsCaptureAsked = isCaptureAsked;
    }

    private static void Capture(ref CapturedFrame frame, in GameRun run)
    {
        Destroy(ref frame);
        var shown = run.View.Shown;
        var scale = Math.Min((float)MaximumSide / Math.Max(shown.Width, shown.Height), 1);
        var options = new GpuTextureOptions
        {
            Width = Math.Max((int)MathF.Round(shown.Width * scale), 1),
            Height = Math.Max((int)MathF.Round(shown.Height * scale), 1),
            Format = shown.Format
        };
        var pixels = Memory.Allocator.Allocate(options.Width * options.Height * BytesPerPixel);
        ReadPixels(shown, options, pixels.Bytes);
        var created = GpuTexture.CreateFromPixels(pixels.Bytes, options);
        if (created.IsError)
        {
            Log.Error("The game's frame couldn't be captured: {0}"u8, created.Error);
            Memory.Allocator.Free(pixels);
            frame.HasFailed = true;
            return;
        }

        frame.Picture = created.Value;
        frame.Png = Memory.Allocator.Allocate((int)Png.GetMostBytes(options.Width, options.Height));
        var pngLength = Png.Write(
            pixels.Bytes,
            options.Width,
            options.Height,
            options.Format == GpuFormat.Bgra8Srgb,
            frame.Png.Bytes);
        frame.Png = Memory.Allocator.Reallocate(frame.Png, pngLength);
        Memory.Allocator.Free(pixels);
        var gameName = GameListFunctions.GetName(run.Project);
        frame.GameName = StringBounded.Create(Memory.Allocator, gameName.Length);
        _ = frame.GameName.Append(gameName);
        frame.Time = LocalTime.Now;
    }

    private static void ReadPixels(
        GpuTexture shown,
        in GpuTextureOptions options,
        Span<byte> pixels)
    {
        if (options.Width == shown.Width && options.Height == shown.Height)
        {
            shown.ReadPixels(pixels);
            return;
        }

        var shownPixels = Memory.Allocator.Allocate(shown.Width * shown.Height * BytesPerPixel);
        shown.ReadPixels(shownPixels.Bytes);
        PixelFunctions.Shrink(
            shownPixels.Bytes,
            shown.Width,
            shown.Height,
            pixels,
            options.Width,
            options.Height);
        Memory.Allocator.Free(shownPixels);
    }
}
