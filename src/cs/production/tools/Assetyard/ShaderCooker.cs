// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;

namespace bottlenoselabs.Assetyard;

internal static class ShaderCooker
{
    public const string CookedExtension = ".shader";

    private const string RawExtension = ".slang";

    public static string IncludeFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Shaders");

    public static string IncludePath { get; } = Path.Combine(IncludeFolder, "Dna.slang");

    public static bool IsShader(string path)
    {
        return Path.GetExtension(path).Equals(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Cook(
        string rawPath,
        string cookedPath,
        CookOptions options)
    {
        if (options.GpuApi == GpuApi.None)
        {
            File.WriteAllBytes(cookedPath, []);
            return true;
        }

        var compilingPath = cookedPath + ".cooking";
        var startInfo = new ProcessStartInfo(options.SlangCompiler)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        AddArguments(startInfo.ArgumentList, rawPath, compilingPath, options.GpuApi);

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            Console.Error.WriteLine($"{rawPath}: error: '{options.SlangCompiler}' couldn't be started to cook the shader, so install Slang's slangc, or name it with --slangc: {exception.Message}");
            return false;
        }

        if (process == null)
        {
            Console.Error.WriteLine($"{rawPath}: error: '{options.SlangCompiler}' couldn't be started to cook the shader.");
            return false;
        }

        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        WriteLines(output);
        WriteLines(errors.Result);
        var isCompiled = process.ExitCode == 0 && File.Exists(compilingPath);
        process.Dispose();
        if (!isCompiled)
        {
            File.Delete(compilingPath);
            Console.Error.WriteLine($"{rawPath}: error: The shader couldn't be compiled for {options.GpuApi}, so its cooked file is the one from before.");
            return false;
        }

        File.Move(compilingPath, cookedPath, true);
        return true;
    }

    private static void AddArguments(
        Collection<string> arguments,
        string rawPath,
        string compilingPath,
        GpuApi gpuApi)
    {
        arguments.Add(rawPath);
        arguments.Add("-target");
        arguments.Add(GetTarget(gpuApi));
        arguments.Add($"-DDNA_GPU_{gpuApi.ToString().ToUpperInvariant()}");
        if (gpuApi == GpuApi.Vulkan)
        {
            arguments.Add("-fvk-use-entrypoint-name");
        }

        arguments.Add("-diagnostic-format");
        arguments.Add("vs");
        arguments.Add("-matrix-layout-column-major");
        arguments.Add("-line-directive-mode");
        arguments.Add("none");
        arguments.Add("-I");
        arguments.Add(IncludeFolder);
        arguments.Add("-o");
        arguments.Add(compilingPath);
    }

    private static string GetTarget(GpuApi gpuApi)
    {
        return gpuApi switch
        {
            GpuApi.Metal => "metal",
            GpuApi.WebGpu => "wgsl",
            _ => "spirv"
        };
    }

    private static void WriteLines(string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            Console.Error.WriteLine(text.TrimEnd());
        }
    }
}
