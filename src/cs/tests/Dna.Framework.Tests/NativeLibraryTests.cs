// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class NativeLibraryTests
{
    private static readonly string[] _librariesOnMacOS =
    [
        NativeLibraries.C,
        NativeLibraries.System,
        NativeLibraries.ObjectiveC,
        NativeLibraries.Metal,
        NativeLibraries.Carbon,
    ];

    private static readonly string[] _librariesOnWindows =
    [
        NativeLibraries.Kernel32,
        NativeLibraries.Advapi32,
        NativeLibraries.User32,
        NativeLibraries.Ntdll,
    ];

    private static readonly string[] _librariesInBrowser =
    [
        NativeLibraries.C,
        NativeLibraries.Page,
    ];

    private static readonly string[] _vulkanLoaders =
    [
        NativeLibraries.VulkanOnWindows,
        NativeLibraries.VulkanOnLinux,
        NativeLibraries.VulkanOnMacOS,
    ];

    [Fact]
    public void EveryFunctionIsFromALibraryInNativeLibraries()
    {
        var unknown = GetImports()
            .Where(import => !_librariesOnMacOS.Contains(import.Library) && !_librariesOnWindows.Contains(import.Library) && !_librariesInBrowser.Contains(import.Library) && !_vulkanLoaders.Contains(import.Library))
            .Select(import => $"{import.Library} {import.Function}");

        Assert.Empty(unknown);
    }

    [Fact]
    public void EveryFunctionCalledOnMacOSIsInAStandInForZeroCSharp()
    {
        var missing = new List<string>();
        foreach (var import in GetImports().Where(import => import.IsOnMacOS && _librariesOnMacOS.Contains(import.Library)))
        {
            var standIn = GetStandInFileName(import.Library);
            var symbols = ReadSymbols(standIn);
            if (!symbols.Contains("_" + import.Function))
            {
                missing.Add($"{import.Function} in Apple/{standIn}");
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryLibraryCalledOnWindowsIsCalledDirectlyInZeroCSharp()
    {
        var targets = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ZeroCSharp.targets"));
        var dllImports = targets.Split("<ZeroDllImports>")[1].Split("</ZeroDllImports>")[0].Split(';');
        var missing = GetImports()
            .Select(import => import.Library)
            .Where(library => _librariesOnWindows.Contains(library))
            .Distinct()
            .Where(library => !dllImports.Contains(library));

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryFunctionOfThePageIsInItsScript()
    {
        var script = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dna.js"));
        var missing = GetImports()
            .Where(import => import.Library == NativeLibraries.Page && !script.Contains(import.Function, StringComparison.Ordinal))
            .Select(import => import.Function);

        Assert.Empty(missing);
    }

    private static List<(string Library, string Function, bool IsOnMacOS)> GetImports()
    {
        var imports = new List<(string Library, string Function, bool IsOnMacOS)>();
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var type in typeof(NativeLibraries).Assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(flags))
            {
                var import = method.GetCustomAttribute<DllImportAttribute>();
                if (import != null)
                {
                    var platforms = method.GetCustomAttributes<SupportedOSPlatformAttribute>().Select(platform => platform.PlatformName).ToArray();
                    var isOnMacOS = platforms.Length == 0 || platforms.Contains("macos");
                    imports.Add((import.Value, import.EntryPoint ?? method.Name, isOnMacOS));
                }
            }
        }

        Assert.NotEmpty(imports);
        return imports;
    }

    private static string GetStandInFileName(string library)
    {
        return library switch
        {
            NativeLibraries.ObjectiveC => "libobjc.tbd",
            NativeLibraries.Metal => "Metal.tbd",
            NativeLibraries.Carbon => "Carbon.tbd",
            _ => "libSystem.tbd",
        };
    }

    private static string[] ReadSymbols(string fileName)
    {
        var text = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Apple", fileName));
        var separators = new[] { ' ', ',', '[', ']', '\n', '\r', '\'' };
        return text.Split(separators, StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.StartsWith('_', StringComparison.Ordinal))
            .ToArray();
    }
}
