// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class App
{
    private static GpuTexture _image;

    public static AppImageStatus ImageStatus => SharedState.ImageStatus;

    public static Result SaveImage(FileFolder folder, StringSpan path)
    {
        if (TargetPlatform.IsBrowser || GpuDevice.Api == GpuApi.None)
        {
            return new Error(ErrorCode.NotSupported, "A game can't save images in a browser, or without a GPU."u8);
        }

        ref var shared = ref SharedState;
        if (shared.ImageStatus == AppImageStatus.Waiting)
        {
            return Error.Create(ErrorCode.NotSupported, "The image '{0}' can't be saved before '{1}' is."u8, path, shared.ImagePath);
        }

        var imagePath = StringBounded.Create(Memory.Allocator, path.Length);
        if (!imagePath.Append(path))
        {
            imagePath.Destroy();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the path of the game's image."u8);
        }

        shared.ImagePath = imagePath;
        shared.ImageFolder = folder;
        shared.ImageStatus = AppImageStatus.Waiting;
        return Result.Success;
    }

    private static void CreateImage(GpuSwapchainFrame swapchainFrame)
    {
        if (!Display.Window.TryGetDrawableSize(out var width, out var height))
        {
            return;
        }

        if (swapchainFrame.IsAcquired)
        {
            width = swapchainFrame.RenderTarget.Width;
            height = swapchainFrame.RenderTarget.Height;
        }

        if (!_imageView.IsAlive)
        {
            var viewCreated = AppImageView.Create(_swapchainFormat, out _imageView);
            if (viewCreated.IsError)
            {
                FailImage(viewCreated.Error);
                return;
            }
        }

        var created = GpuDevice.CreateRenderTexture(width, height, _swapchainFormat);
        if (created.IsError)
        {
            FailImage(created.Error);
            return;
        }

        _image = created.Value;
    }

    private static void SaveFrame()
    {
        _completion.Wait(_submittedCount);
        ref var shared = ref SharedState;
        var written = AppImageWriter.Create(_frame.RenderTarget, out var writer);
        if (!written.IsError)
        {
            written = Files.Replace(shared.ImageFolder, shared.ImagePath, writer.WritePng(_frame.RenderTarget));
        }

        writer.Destroy();
        _image.Destroy();
        _image = default;
        if (written.IsError)
        {
            FailImage(written.Error);
            return;
        }

        LogSavedImage(shared.ImageFolder, shared.ImagePath);
        FinishImage(AppImageStatus.Saved);
    }

    private static void LogSavedImage(FileFolder folder, StringSpan path)
    {
        Span<byte> systemPath = stackalloc byte[Files.MaximumPathLength];
        var written = Files.WriteSystemPath(path, systemPath);
        var isInPlayerData = folder == FileFolder.PlayerData && !written.IsError;
        Log.Info("Saved an image of the game: {0}"u8, isInPlayerData ? systemPath[..written.Value] : path);
    }

    private static void FailImage(in Error error)
    {
        Log.Write(LogLevel.Error, "The image '{0}' couldn't be saved: {1}"u8, SharedState.ImagePath, error);
        FinishImage(AppImageStatus.Failed);
    }

    private static void ForgetImage()
    {
        if (ImageStatus == AppImageStatus.Waiting)
        {
            Log.Warning("The image '{0}' wasn't saved, because the game ended first."u8, SharedState.ImagePath);
        }

        FinishImage(AppImageStatus.None);
    }

    private static void FinishImage(AppImageStatus status)
    {
        ref var shared = ref SharedState;
        shared.ImagePath.Destroy();
        shared.ImagePath = default;
        shared.ImageStatus = status;
    }
}
