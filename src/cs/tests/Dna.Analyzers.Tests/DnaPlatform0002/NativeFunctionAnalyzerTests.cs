// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaPlatform0002;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaPlatform0002;

public sealed class NativeFunctionAnalyzerTests
{
    private const string Interop = "using System.Runtime.InteropServices; ";
    private const string Import = "static class C { [DllImport(\"libc\")] static extern int getpid(); }";

    [Theory]
    [InlineData(Import)]
    [InlineData("static partial class C { [LibraryImport(\"libc\")] internal static partial int getpid(); internal static partial int getpid() => 0; }")]
    [InlineData("static class C { static void M() { getpid(); [DllImport(\"libc\")] static extern int getpid(); } }")]
    public async Task GivenANativeFunction_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string code)
    {
        var diagnostic = Assert.Single(await RunAsync(code, "bottlenoselabs.Dna.Framework.App"));

        Assert.Equal("DnaPlatform0002", diagnostic.Id);
        Assert.StartsWith("'getpid' is a native function", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Framework.Bedrock")]
    [InlineData("bottlenoselabs.Dna.Framework.Bedrock.Metal")]
    [InlineData("Dna.Framework.App.Tests")]
    public async Task GivenANativeFunctionInBedrockOrTests_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string assemblyName)
    {
        Assert.Empty(await RunAsync(Import, assemblyName));
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Framework.BedrockTools")]
    [InlineData("bottlenoselabs.Dna.Framework.Memory")]
    [InlineData("Game")]
    public async Task GivenANativeFunctionInAnotherProject_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string assemblyName)
    {
        Assert.Single(await RunAsync(Import, assemblyName));
    }

    [Theory]
    [InlineData("/dna/src/cs/scripts/StopGame.cs")]
    [InlineData("C:\\dna\\src\\cs\\scripts\\StopGame.cs")]
    public async Task GivenANativeFunctionInAScript_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string path)
    {
        Assert.Empty(await RunAsync(Import, "StopGame", path));
    }

    [Theory]
    [InlineData("/dna/src/cs/production/tools/BrowserPlay/BrowserPlay.cs")]
    [InlineData("/dna/src/cs/games/ArenaOS/scripts/Scripts.cs")]
    public async Task GivenANativeFunctionOutsideOfTheScriptsFolder_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string path)
    {
        Assert.Single(await RunAsync(Import, "Program", path));
    }

    [Fact]
    public async Task GivenAFunctionThatIsNotNative_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning()
    {
        Assert.Empty(await RunAsync("static class C { [UnmanagedCallersOnly] static int M() => 0; }", "Game"));
    }

    private static Task<System.Collections.Immutable.ImmutableArray<Microsoft.CodeAnalysis.Diagnostic>> RunAsync(
        string code,
        string assemblyName,
        string path = "/project/Game.cs")
    {
        return AnalyzerRunner.RunAsync(
            new NativeFunctionAnalyzer(),
            Interop + code,
            path: path,
            assemblyName: assemblyName);
    }
}
