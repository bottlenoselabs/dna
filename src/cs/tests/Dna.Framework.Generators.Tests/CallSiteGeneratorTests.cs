// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class CallSiteGeneratorTests
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x)),
        MetadataReference.CreateFromFile(typeof(bottlenoselabs.Dna.Runtime.LogCallSite).Assembly.Location)
    ];

    private const string Snippet = """
        using bottlenoselabs.Dna.Framework;
        using bottlenoselabs.Dna.Runtime;

        namespace Game;

        internal static class Program
        {
            public static void Run(MemoryHeap heap, MemoryStack stack, MemoryCallSite callSite)
            {
                var block = heap.Allocate(16);
                var numbers = heap.Allocate<long>(4);
                heap.Free(numbers, callSite);
                heap.Free(block);
                Log.Error("Lost"u8);
                Log.Error("{0} lost {1}"u8, 3, callSite);
                var near = stack.CreateArrayBounded<int>(16);
                var far = MemoryStackCollections.CreateArrayBounded<long>(stack, 16);
                var given = stack.CreateArrayBounded<int>(16, callSite);
                var counted = stack.CreateItems<int>(16);
                var countedAndGiven = stack.CreateItems<int>(16, callSite);
            }
        }

        internal static class StackExtensions
        {
            public static int CreateItems<T>(this MemoryStack stack, int count, MemoryCallSite callSite = default)
                where T : unmanaged
            {
                return stack.IsAlive ? count : 0;
            }
        }
        """;

    [Fact]
    public void GivenCallsThatLeaveOutTheirCallSite_WhenTheGeneratorRuns_ThenTheyAreGivenOne()
    {
        var (diagnostics, source) = Generate(isEnabledChecks: true);

        Assert.Empty(diagnostics);
        Assert.Equal(8, source.Split("[global::System.Runtime.CompilerServices.InterceptsLocationAttribute(").Length - 1);
        Assert.Contains("\"Systems/Game.cs\"u8, 10)", source, StringComparison.Ordinal);
        Assert.Contains("\"Systems/Game.cs\"u8, 11)", source, StringComparison.Ordinal);
        Assert.Contains("\"Systems/Game.cs\"u8, 13)", source, StringComparison.Ordinal);
        Assert.Contains("LogCallSite.Get(ref _callSite3, \"Systems/Game.cs\"u8, 14)", source, StringComparison.Ordinal);
        Assert.Contains("@value0, in @value1, global::bottlenoselabs.Dna.Runtime.LogCallSite.Get(ref _callSite4, \"Systems/Game.cs\"u8, 15)", source, StringComparison.Ordinal);
        Assert.Contains("(this global::bottlenoselabs.Dna.Runtime.MemoryStack @stack, ", source, StringComparison.Ordinal);
        Assert.Contains("MemoryStackCollections.CreateArrayBounded<T>(@stack, @capacity, global::bottlenoselabs.Dna.Runtime.MemoryCallSite.Get(ref _callSite5, \"Systems/Game.cs\"u8, 16))", source, StringComparison.Ordinal);
        Assert.Contains("MemoryStackCollections.CreateArrayBounded<T>(@stack, @capacity, global::bottlenoselabs.Dna.Runtime.MemoryCallSite.Get(ref _callSite6, \"Systems/Game.cs\"u8, 17))", source, StringComparison.Ordinal);
        Assert.Contains("StackExtensions.CreateItems<T>(@stack, @count, global::bottlenoselabs.Dna.Runtime.MemoryCallSite.Get(ref _callSite7, \"Systems/Game.cs\"u8, 19))", source, StringComparison.Ordinal);
        Assert.DoesNotContain("/project", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoChecks_WhenTheGeneratorRuns_ThenNothingIsGenerated()
    {
        var (diagnostics, source) = Generate(isEnabledChecks: false);

        Assert.Empty(diagnostics);
        Assert.Equal(string.Empty, source);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string Source) Generate(bool isEnabledChecks)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest)
            .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", CallSiteGenerator.GeneratedNamespace)]);
        var compilation = CSharpCompilation.Create(
            "Snippet",
            [CSharpSyntaxTree.ParseText(Snippet, parseOptions, "/project/Systems/Game.cs", cancellationToken: TestContext.Current.CancellationToken)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var options = new TestOptionsProvider(new Dictionary<string, string>
        {
            ["build_property.IsEnabledChecks"] = isEnabledChecks ? "true" : "false",
            ["build_property.ProjectDir"] = "/project/"
        });

        var driver = CSharpGeneratorDriver.Create([new CallSiteGenerator().AsSourceGenerator()], [], parseOptions, options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var generatorDiagnostics, TestContext.Current.CancellationToken);

        var diagnostics = generatorDiagnostics
            .Concat(outputCompilation.Emit(Stream.Null, cancellationToken: TestContext.Current.CancellationToken).Diagnostics)
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .ToImmutableArray();
        var source = driver.GetRunResult().GeneratedTrees
            .Select(x => x.GetText(TestContext.Current.CancellationToken).ToString())
            .SingleOrDefault() ?? string.Empty;
        return (diagnostics, source);
    }
}
