// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaPlatform0003;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaPlatform0003;

public sealed class NativeCallAnalyzerTests
{
    private const string Module = "bottlenoselabs.Dna.Framework.Memory";
    private const string ModulePath = "/dna/production/framework/Dna.Framework.Memory/Memory.cs";
    private const string Call = "Unix.GetPageSize();";

    [Theory]
    [InlineData(Call, "Unix.GetPageSize")]
    [InlineData("_ = Selectors.Alloc;", "Selectors.Alloc")]
    [InlineData("unsafe { delegate*<int> function = &Unix.GetPageSize; }", "Unix.GetPageSize")]
    [InlineData("var size = default(CGSize); size.Width = 1;", "CGSize.Width")]
    public async Task GivenAUseOfTheOperatingSystem_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string statement, string name)
    {
        var diagnostic = Assert.Single(await RunAsync(statement, Module, ModulePath));

        Assert.Equal("DnaPlatform0003", diagnostic.Id);
        Assert.StartsWith($"'{name}' is the operating system's", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenAUseOfWhatEveryModuleCanUse_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning()
    {
        Assert.Empty(await RunAsync("System.Console.WriteLine();", Module, ModulePath));
    }

    [Theory]
    [InlineData("/dna/production/framework/Dna.Framework.Memory/Cpu/CpuMemoryInfo.cs")]
    [InlineData("C:\\dna\\production\\framework\\Dna.Framework.Memory\\Cpu\\CpuMemoryInfo.cs")]
    [InlineData("/dna/production/framework/Dna.Framework.Memory/Pages/MemoryPages.Unix.cs")]
    public async Task GivenAFolderThatWrapsTheOperatingSystem_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string path)
    {
        Assert.Empty(await RunAsync(Call, Module, path));
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Framework.Audio", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Display", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Errors", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Files", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Gpu", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Network", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Plugins", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Process", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Threads", 0)]
    [InlineData("bottlenoselabs.Dna.Tools", 0)]
    [InlineData("Dna.Framework.App.Tests", 0)]
    [InlineData("bottlenoselabs.Dna.Framework.Memory", 1)]
    public async Task GivenAProject_WhenTheCodeIsAnalyzed_ThenItHasAWarningUnlessItWrapsTheOperatingSystemOrIsATest(string assemblyName, int count)
    {
        Assert.Equal(count, (await RunAsync(Call, assemblyName, "/dna/File.cs")).Length);
    }

    [Theory]
    [InlineData("bottlenoselabs.Dna.Native", 1)]
    [InlineData("Made.Up", 0)]
    public async Task GivenAUseOfATypeFromDnaNative_WhenTheCodeIsAnalyzed_ThenItHasAWarningOnlyIfItIsInDnasNamespace(string namespaceName, int count)
    {
        var tree = CSharpSyntaxTree.ParseText($"namespace {namespaceName}; public static class StandIn {{ public const int Value = 1; }}", cancellationToken: TestContext.Current.CancellationToken);
        var native = CSharpCompilation.Create(
            "bottlenoselabs.Dna.Native.MadeUp",
            [tree],
            AnalyzerRunner.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var diagnostics = await AnalyzerRunner.RunAsync(
            new NativeCallAnalyzer(),
            $"static class C {{ static int M() => {namespaceName}.StandIn.Value; }}",
            path: ModulePath,
            assemblyName: Module,
            reference: native.ToMetadataReference());

        Assert.Equal(count, diagnostics.Length);
    }

    private static Task<System.Collections.Immutable.ImmutableArray<Diagnostic>> RunAsync(
        string statement,
        string assemblyName,
        string path)
    {
        return AnalyzerRunner.RunAsync(
            new NativeCallAnalyzer(),
            $"using bottlenoselabs.Dna.Native; static class C {{ static void M() {{ {statement} }} }}",
            path: path,
            assemblyName: assemblyName);
    }
}
