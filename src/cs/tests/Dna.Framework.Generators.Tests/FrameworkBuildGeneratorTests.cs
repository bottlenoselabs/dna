// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class FrameworkBuildGeneratorTests
{
    private static readonly SourceFile Memory = new("/framework/Memory.cs", "struct Memory { int _count; }");
    private static readonly SourceFile Ui = new("/framework/Ui.cs", "struct Ui { int _count; }");

    [Fact]
    public void GivenTheSameFilesInAnotherOrder_WhenTheHashIsGenerated_ThenItIsTheSame()
    {
        var build = Generate([Memory, Ui]);

        Assert.Contains("public static ulong Hash => 0x", build, StringComparison.Ordinal);
        Assert.Equal(build, Generate([Ui, Memory]));
    }

    [Fact]
    public void WhenAFileChanges_ThenTheHashChanges()
    {
        var build = Generate([Memory, Ui]);

        Assert.NotEqual(build, Generate([new SourceFile(Memory.Path, "struct Memory { long _count; }"), Ui]));
    }

    [Fact]
    public void WhenAFileIsAdded_ThenTheHashChanges()
    {
        var build = Generate([Memory, Ui]);

        Assert.NotEqual(build, Generate([Memory, Ui, new SourceFile("/framework/Log.cs", "struct Log;")]));
    }

    [Fact]
    public void WhenAConstantChanges_ThenTheHashChanges()
    {
        Assert.NotEqual(Generate([Memory], "DNA_LOG_DEBUG"), Generate([Memory], "DNA_LOG_ERROR"));
    }

    [Fact]
    public void GivenAnotherProject_WhenTheHashIsGenerated_ThenThereIsNone()
    {
        Assert.Empty(Generate([Memory], assemblyName: "Game"));
    }

    private static string Generate(
        AdditionalText[] files,
        string constant = "DEBUG",
        string assemblyName = FrameworkBuildGenerator.AssemblyName)
    {
        var compilation = CSharpCompilation.Create(assemblyName);
        var driver = CSharpGeneratorDriver.Create(
            [new FrameworkBuildGenerator().AsSourceGenerator()],
            files,
            CSharpParseOptions.Default.WithPreprocessorSymbols(constant));
        var trees = driver.RunGenerators(compilation, TestContext.Current.CancellationToken).GetRunResult().GeneratedTrees;
        return trees.IsEmpty ? string.Empty : trees[0].ToString();
    }
}
