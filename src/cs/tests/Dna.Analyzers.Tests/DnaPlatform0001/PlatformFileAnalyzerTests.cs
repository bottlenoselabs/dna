// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaPlatform0001;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaPlatform0001;

public sealed class PlatformFileAnalyzerTests
{
    private const string Versioning = "using System.Runtime.Versioning; ";

    [Theory]
    [InlineData("/project/Thread.Linux.cs", "static partial class C { static void WaitOnLinux() { } }", "WaitOnLinux", "Linux", "[SupportedOSPlatform(\"linux\")]")]
    [InlineData("/project/Thread.MacOS.cs", "static partial class C { static int Count => 1; }", "Count", "macOS", "[SupportedOSPlatform(\"macos\")]")]
    [InlineData("/project/Thread.Windows.cs", "sealed class C { C() { } }", "C", "Windows", "[SupportedOSPlatform(\"windows\")]")]
    [InlineData("/project/Thread.Unix.cs", "static partial class C { static void YieldOnUnix() { } }", "YieldOnUnix", "Linux and macOS", "[SupportedOSPlatform(\"linux\")] and [SupportedOSPlatform(\"macos\")]")]
    [InlineData("/project/Thread.Browser.cs", "static partial class C { static void ReadInBrowser() { } }", "ReadInBrowser", "a browser", "[SupportedOSPlatform(\"browser\")]")]
    public async Task GivenPlatformCodeWithoutItsPlatform_WhenTheCodeIsAnalyzed_ThenTheWarningSaysWhatItNeeds(
        string path,
        string code,
        string name,
        string platform,
        string attributes)
    {
        var diagnostic = Assert.Single(await RunAsync(code, path));

        Assert.Equal("DnaPlatform0001", diagnostic.Id);
        Assert.Equal($"'{name}' is in a file for {platform}, so it needs {attributes}", diagnostic.GetMessage(null));
    }

    [Theory]
    [InlineData("/project/Thread.Linux.cs", "static partial class C { [SupportedOSPlatform(\"windows\")] static void M() { } }")]
    [InlineData("/project/Thread.Browser.cs", "static partial class C { [SupportedOSPlatform(\"linux\")] static void M() { } }")]
    [InlineData("/project/Thread.Unix.cs", "static partial class C { [SupportedOSPlatform(\"browser\")] static void M() { } }")]
    [InlineData("/project/Thread.Unix.cs", "static partial class C { [SupportedOSPlatform(\"linux\")] [SupportedOSPlatform(\"windows\")] static void M() { } }")]
    [InlineData("/project/Thread.MacOS.cs", "[SupportedOSPlatform(\"linux\")] static class C { [SupportedOSPlatform(\"windows\")] static void M() { } }")]
    public async Task GivenPlatformCodeWithTheWrongPlatform_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string path, string code)
    {
        Assert.Single(await RunAsync(code, path));
    }

    [Theory]
    [InlineData("/project/Thread.Linux.cs", "static partial class C { [SupportedOSPlatform(\"linux\")] static void M() { } }")]
    [InlineData("/project/Thread.MacOS.cs", "static partial class C { [SupportedOSPlatform(\"macOS14.0\")] static void M() { } }")]
    [InlineData("/project/Thread.MacOS.cs", "static partial class C { [SupportedOSPlatform(\"osx\")] static int Count => 1; }")]
    [InlineData("/project/Thread.Unix.cs", "static partial class C { [SupportedOSPlatform(\"linux\")] [SupportedOSPlatform(\"macos\")] static void M() { } }")]
    [InlineData("/project/Thread.Unix.cs", "static partial class C { [SupportedOSPlatform(\"linux\")] static void ReadOnLinux() { } }")]
    [InlineData("/project/Thread.Browser.cs", "static partial class C { [SupportedOSPlatform(\"browser\")] static void M() { } }")]
    [InlineData("/project/Win32.Windows.cs", "[SupportedOSPlatform(\"windows\")] static class C { static void M() { } static int Count => 1; }")]
    [InlineData("/project/Thread.Windows.cs", "static partial class C { const int Count = 1; static int _value; }")]
    [InlineData("/project/Thread.cs", "static partial class C { static void M() { } }")]
    [InlineData("/project/Windows/Kernel32.cs", "static partial class C { static void M() { } }")]
    public async Task GivenPlatformCodeWithItsPlatformOrOtherCode_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string path, string code)
    {
        Assert.Empty(await RunAsync(code, path));
    }

    private static Task<System.Collections.Immutable.ImmutableArray<Microsoft.CodeAnalysis.Diagnostic>> RunAsync(string code, string path)
    {
        return AnalyzerRunner.RunAsync(
            new PlatformFileAnalyzer(),
            Versioning + code,
            path: path);
    }
}
