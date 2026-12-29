// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;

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
        NativeLibraries.CoreGraphics,
        NativeLibraries.CoreFoundation,
        NativeLibraries.AudioToolbox,
    ];

    private static readonly string[] _librariesOnWindows =
    [
        NativeLibraries.Kernel32,
        NativeLibraries.User32,
        NativeLibraries.Ntdll,
        NativeLibraries.Winsock,
        NativeLibraries.Bcrypt,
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
    public void WhenTheNativeFunctionsAreRead_ThenEachIsFromALibraryInNativeLibraries()
    {
        var unknown = GetImports()
            .Where(import => !_librariesOnMacOS.Contains(import.Library) && !_librariesOnWindows.Contains(import.Library) && !_librariesInBrowser.Contains(import.Library) && !_vulkanLoaders.Contains(import.Library) && import.Library != NativeLibraries.ZeroCSharp)
            .Select(import => $"{import.Library} {import.Function}");

        Assert.Empty(unknown);
    }

    [Fact]
    public void GivenMacOS_WhenTheNativeFunctionsAreRead_ThenEachIsInAStandInForZeroCSharp()
    {
        var missing = new List<string>();
        var importsOnMacOS = GetImports().Where(import => import.IsOnMacOS && _librariesOnMacOS.Contains(import.Library));
        foreach (var import in importsOnMacOS)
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
    public void GivenWindows_WhenTheNativeLibrariesAreRead_ThenEachIsCalledDirectlyInZeroCSharp()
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
    public void WhenThePagesFunctionsAreRead_ThenEachIsInItsScriptWithTheSameParameterCount()
    {
        var script = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dna.js"));
        var functions = GetImports().Where(import => import.Library == NativeLibraries.Page).ToArray();

        Assert.NotEmpty(functions);
        Assert.All(functions, import => Assert.Equal(import.ParameterCount, CountParametersInScript(script, import.Function)));
    }

    private static int? CountParametersInScript(string script, string function)
    {
        var pattern = $@"^    (async )?{function}(\((?<parameters>[^)]*)\) \{{|: (\((?<parameters>[^)]*)\)|(?<parameters>\w+)) =>)";
        var match = Regex.Match(script, pattern, RegexOptions.Multiline | RegexOptions.ExplicitCapture);
        return match.Success ? match.Groups["parameters"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries).Length : null;
    }

    private static List<(string Library, string Function, bool IsOnMacOS, int ParameterCount)> GetImports()
    {
        var imports = new List<(string Library, string Function, bool IsOnMacOS, int ParameterCount)>();
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var type in DnaTypes.GetAll())
        {
            foreach (var method in type.GetMethods(flags))
            {
                var import = method.GetCustomAttribute<DllImportAttribute>();
                if (import != null)
                {
                    var platforms = method.GetCustomAttributes<SupportedOSPlatformAttribute>().Select(platform => platform.PlatformName).ToArray();
                    var isOnMacOS = platforms.Length == 0 || platforms.Contains("macos");
                    imports.Add((import.Value, import.EntryPoint ?? method.Name, isOnMacOS, method.GetParameters().Length));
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
            NativeLibraries.CoreGraphics => "CoreGraphics.tbd",
            NativeLibraries.CoreFoundation => "CoreFoundation.tbd",
            NativeLibraries.AudioToolbox => "AudioToolbox.tbd",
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
