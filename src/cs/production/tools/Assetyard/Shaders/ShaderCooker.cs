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

    private static readonly string _includeFolder = Path.Combine(AppContext.BaseDirectory, "Shaders");
    private static readonly string _webGpuIncludeFolder = Path.Combine(_includeFolder, "WebGpu");

    public static string GetIncludePath(GpuApi gpuApi)
    {
        return Path.Combine(GetIncludeFolder(gpuApi), "Dna.slang");
    }

    public static bool IsShader(string path)
    {
        return Path.GetExtension(path).Equals(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static string GetFolderName(GpuApi gpuApi)
    {
        return Cooker.ToLowerCase(gpuApi.ToString());
    }

    public static string GetCookedPath(string relativePath, GpuApi gpuApi)
    {
        var folder = Path.GetDirectoryName(relativePath)!;
        var name = Path.ChangeExtension(Path.GetFileName(relativePath), CookedExtension);
        return Path.Combine(folder, GetFolderName(gpuApi), name);
    }

    public static bool IsCookedForAnotherApi(string cookedPath, GpuApi gpuApi)
    {
        var folderName = Path.GetFileName(Path.GetDirectoryName(cookedPath));
        return cookedPath.EndsWith(CookedExtension, StringComparison.Ordinal)
            && Enum.GetValues<GpuApi>().Any(api => api != gpuApi && folderName == GetFolderName(api));
    }

    public static string GetPathForApi(string cookedPath, GpuApi gpuApi)
    {
        var folder = Path.GetDirectoryName(Path.GetDirectoryName(cookedPath))!;
        return Path.Combine(folder, GetFolderName(gpuApi), Path.GetFileName(cookedPath));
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

        var startInfo = new ProcessStartInfo(options.SlangCompiler)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        AddArguments(startInfo.ArgumentList, rawPath, cookedPath, options.GpuApi);

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            CookProblems.Write($"{rawPath}: error: '{options.SlangCompiler}' couldn't be started to cook the shader, so install Slang's slangc, or name it with --slangc: {exception.Message}");
            return false;
        }

        if (process == null)
        {
            CookProblems.Write($"{rawPath}: error: '{options.SlangCompiler}' couldn't be started to cook the shader.");
            return false;
        }

        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        WriteLines(output);
        WriteLines(errors.Result);
        var isCompiled = process.ExitCode == 0 && File.Exists(cookedPath);
        process.Dispose();
        if (!isCompiled)
        {
            File.Delete(cookedPath);
            CookProblems.Write($"{rawPath}: error: The shader couldn't be compiled for {options.GpuApi}, so its cooked file is the one from before.");
            return false;
        }

        return true;
    }

    private static void AddArguments(
        Collection<string> arguments,
        string rawPath,
        string cookedPath,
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
        arguments.Add(GetIncludeFolder(gpuApi));
        arguments.Add("-o");
        arguments.Add(cookedPath);
    }

    private static string GetIncludeFolder(GpuApi gpuApi)
    {
        return gpuApi == GpuApi.WebGpu ? _webGpuIncludeFolder : _includeFolder;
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
            CookProblems.Write(text.TrimEnd());
        }
    }
}
