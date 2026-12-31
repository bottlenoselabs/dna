// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Modules
{
    public static bool IsInitialized { get; private set; }

    public static Result Initialize(scoped in ModulesOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The modules are already initialized: shut them down before initializing them again."u8);
            return Result.Success;
        }

        if (Memory.IsInitialized || Jobs.IsInitialized || Input.IsInitialized || Audio.IsInitialized || Display.IsInitialized || GpuDevice.IsInitialized)
        {
            return new Error(ErrorCode.NotSupported, "The modules are initialized together, the memory, the jobs, the input, the sounds, the display and the GPU, and one of them already is."u8);
        }

        IsInitialized = true;
        var result = Start(options);
        if (result.IsError)
        {
            Shutdown();
            return result.Error;
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        Jobs.Shutdown();
        DevUi.Shutdown();
        GameUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Audio.Shutdown();
        HotReload.Shutdown();
        Assets.CloseMainBundle();
        Display.Shutdown();
        Input.Shutdown();
        GameLibrary.Unload();
        MemoryWarnings.LogNewlyOverBudget();
        Memory.Shutdown();
        IsInitialized = false;
    }

    private static Result Start(scoped in ModulesOptions options)
    {
        var result = Memory.Initialize(options.Memory);
        if (result.IsError)
        {
            return result.Error;
        }

        MemoryWarnings.LogSizeProblems();
        result = Jobs.Initialize(options.Jobs);
        if (result.IsError)
        {
            return result.Error;
        }

        result = Assets.OpenMainBundle();
        if (result.IsError)
        {
            return result.Error;
        }

        GameLibrary.Load();
        result = HotReload.Initialize();
        if (result.IsError)
        {
            Log.Warning("Assets won't be reloaded when they're cooked again: {0}"u8, result.Error);
        }

        result = Input.Initialize();
        if (result.IsError)
        {
            return result.Error;
        }

        if (options.HasWindow)
        {
            result = Display.Initialize(options.Window);
            if (result.IsError)
            {
                return result.Error;
            }
        }

        result = Audio.Initialize(options.HasSound);
        if (result.IsError)
        {
            return result.Error;
        }

        var gpuOptions = new GpuOptions
        {
            Surface = Display.Window.IsAlive ? new GpuSurface(Display.Window.SurfaceHandle) : default,
            SwapchainFormat = options.SwapchainFormat,
            IsWithoutGpu = options.IsWithoutGpu
        };
        return GpuDevice.Initialize(gpuOptions);
    }
}
