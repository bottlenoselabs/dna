// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class CommandLine
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int Misused = 2;

    private const string Usage = """
        Cooks a game's assets: from the files you edit, in assets/raw, to the files the game loads, in assets/cooked.

        Usage: assetyard cook [<folder>] [--gpu-api Metal|Vulkan|WebGpu|None] [--slangc <path>]
               assetyard watch [<folder>] [--gpu-api Metal|Vulkan|WebGpu|None] [--slangc <path>] [--until-input-ends]
               assetyard pack [<folder>] --output <folder> [--gpu-api Metal|Vulkan|WebGpu|None] [--without-music]

          cook         Cooks what changed, then stops.
          watch        Cooks what changed, then again each time a raw file changes, until Ctrl+C. A game that was built, not published, reloads its shaders when they're cooked.
          pack         Packs the cooked assets of one game into the bundles that a published game reads: assets.bundle, and one in assets for each folder whose name ends with .bundle.
          <folder>     Cooks every assets/raw in this folder and the folders in it, or packs the game whose project folder it is. The working directory if left out.
          --gpu-api    The GPU API to cook shaders for, or to pack the assets of. The same default as DNA's build: Metal on macOS, Vulkan on Windows, None elsewhere.
          --slangc     The Slang compiler to cook shaders with. slangc on the PATH if left out.
          --output     The folder to write the bundles into.
          --without-music  Leaves out the music, for a browser, where games have no sound.
          --until-input-ends  Stops watching when the standard input ends too, as it does when the program that started Assetyard ends.
        """;

    public static int Run(string[] arguments)
    {
        if (arguments.Length == 0 || arguments[0] is "--help" or "-h")
        {
            Console.WriteLine(Usage);
            return arguments.Length == 0 ? Misused : Success;
        }

        var command = arguments[0];
        if (command is not "cook" and not "watch" and not "pack")
        {
            return Misuse($"There's no command '{arguments[0]}'.");
        }

        string? folder = null;
        var gpuApi = GetDefaultGpuApi();
        var slangCompiler = "slangc";
        string? outputFolder = null;
        var isUntilInputEnds = false;
        var hasMusic = true;
        for (var i = 1; i < arguments.Length; i++)
        {
            var argument = arguments[i];
            if (argument == "--gpu-api" || (argument == "--slangc" && command != "pack") || (argument == "--output" && command == "pack"))
            {
                if (i + 1 >= arguments.Length)
                {
                    return Misuse($"{argument} needs a value.");
                }

                var value = arguments[++i];
                if (argument == "--slangc")
                {
                    slangCompiler = value;
                }
                else if (argument == "--output")
                {
                    outputFolder = value;
                }
                else if (!Enum.TryParse(value, true, out gpuApi) || !Enum.IsDefined(gpuApi))
                {
                    return Misuse($"--gpu-api is '{value}', but it can only be Metal, Vulkan, WebGpu or None.");
                }
            }
            else if (argument == "--until-input-ends" && command == "watch")
            {
                isUntilInputEnds = true;
            }
            else if (argument == "--without-music" && command == "pack")
            {
                hasMusic = false;
            }
            else if (argument.StartsWith('-', StringComparison.Ordinal) || folder != null)
            {
                return Misuse($"'{argument}' isn't an option of {command}.");
            }
            else
            {
                folder = argument;
            }
        }

        var fullFolder = Path.GetFullPath(folder ?? Directory.GetCurrentDirectory());
        if (command == "pack")
        {
            if (outputFolder == null)
            {
                return Misuse("pack needs --output.");
            }

            return AssetBundlePacker.Pack(
                fullFolder,
                gpuApi,
                Path.GetFullPath(outputFolder),
                hasMusic);
        }

        var options = new CookOptions
        {
            Folder = fullFolder,
            GpuApi = gpuApi,
            SlangCompiler = slangCompiler,
            DnaAssetsFolder = Cooker.DnaAssetsFolder
        };
        using var inputToEndWith = isUntilInputEnds ? Console.OpenStandardInput() : null;
        return command == "watch" ? Watcher.Watch(options, inputToEndWith) : Cooker.Cook(options);
    }

    private static GpuApi GetDefaultGpuApi()
    {
        return OperatingSystem.IsMacOS() ? GpuApi.Metal : GpuApi.Vulkan;
    }

    private static int Misuse(string message)
    {
        Console.Error.WriteLine($"assetyard: {message} See assetyard --help.");
        return Misused;
    }
}
