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
    public async Task FindsANativeFunction(string code)
    {
        var diagnostic = Assert.Single(await RunAsync(code, "bottlenoselabs.Dna.Framework"));

        Assert.Equal("DnaPlatform0002", diagnostic.Id);
        Assert.StartsWith("'getpid' is a native function", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Runtime.Bedrock")]
    [InlineData("bottlenoselabs.Dna.Runtime.Bedrock.Metal")]
    [InlineData("Dna.Framework.Tests")]
    public async Task IgnoresBedrockAndTests(string assemblyName)
    {
        Assert.Empty(await RunAsync(Import, assemblyName));
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Runtime.BedrockTools")]
    [InlineData("bottlenoselabs.Dna.Runtime.Memory")]
    [InlineData("Game")]
    public async Task ChecksEveryOtherProject(string assemblyName)
    {
        Assert.Single(await RunAsync(Import, assemblyName));
    }

    [Fact]
    public async Task IgnoresAFunctionThatIsNotNative()
    {
        Assert.Empty(await RunAsync("static class C { [UnmanagedCallersOnly] static int M() => 0; }", "Game"));
    }

    private static Task<System.Collections.Immutable.ImmutableArray<Microsoft.CodeAnalysis.Diagnostic>> RunAsync(string code, string assemblyName)
    {
        return AnalyzerRunner.RunAsync(
            new NativeFunctionAnalyzer(),
            Interop + code,
            assemblyName: assemblyName);
    }
}
