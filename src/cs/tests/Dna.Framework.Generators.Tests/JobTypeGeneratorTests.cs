// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class JobTypeGeneratorTests
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x)),
        MetadataReference.CreateFromFile(typeof(bottlenoselabs.Dna.Framework.Jobs).Assembly.Location)
    ];

    private const string Types = """
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        public struct Totals
        {
            public long Count;
        }

        public readonly struct Walking : IJob
        {
            public void Execute()
            {
            }
        }

        public readonly struct Growing : IJobBatch
        {
            public void Execute(int start, int end)
            {
            }
        }

        public readonly struct Counting : IJobResult<Totals>
        {
            public void Execute(int start, int end, out Totals result)
            {
                result = default;
            }

            public void Merge(ref Totals total, in Totals result)
            {
                total.Count += result.Count;
            }
        }

        public readonly struct Eating : IEntityJob
        {
            public void Execute(in EntityTable table, int start, int end)
            {
            }
        }

        public readonly struct Resting : IJob
        {
            public void Execute()
            {
            }
        }
        """;

    private const string Uses = """
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        internal static class Program
        {
            public static void Run(World world, EntityQuery query)
            {
                var walking = Jobs.Schedule(default(Walking));
                Jobs.ScheduleBatches(default(Growing), 10, 2, walking).Wait();
                Jobs.ScheduleBatches(default(Growing), 10, 5).Wait();
                _ = Jobs.ScheduleBatches<Counting, Totals>(default, 10, 2).TakeResult();
                world.Schedule(default(Eating), query, 4).Wait();
                Jobs.Schedule(default(Hiding)).Wait();
                ScheduleAny(default(Resting));
            }

            private static void ScheduleAny<TJob>(in TJob job)
                where TJob : unmanaged, IJob
            {
                Jobs.Schedule(job).Wait();
            }

            private readonly struct Hiding : IJob
            {
                public void Execute()
                {
                }
            }
        }
        """;

    [Fact]
    public void EachJobTypeThatIsScheduledIsRegisteredOnceWithItsNameInNameOrder()
    {
        var (diagnostics, source) = Generate(Types, Uses);

        string[] expected =
        [
            "global::bottlenoselabs.Dna.Framework.JobTypes.Register<global::Game.Counting>(\"Counting\"u8);",
            "global::bottlenoselabs.Dna.Framework.JobTypes.Register<global::Game.Eating>(\"Eating\"u8);",
            "global::bottlenoselabs.Dna.Framework.JobTypes.Register<global::Game.Growing>(\"Growing\"u8);",
            "global::bottlenoselabs.Dna.Framework.JobTypes.Register<global::Game.Walking>(\"Walking\"u8);"
        ];
        var registrations = source.Split('\n')
            .Select(static line => line.Trim())
            .Where(static line => line.Contains("JobTypes.Register<", StringComparison.Ordinal))
            .ToArray();
        Assert.Empty(diagnostics);
        Assert.Equal(expected, registrations);
        Assert.Contains("[global::System.Runtime.CompilerServices.ModuleInitializer]", source, StringComparison.Ordinal);
    }

    [Fact]
    public void NoNameIsRegisteredInAGameBuiltWithoutTheProfiler()
    {
        var (_, source) = Generate(Types, Uses);

        var guard = source.IndexOf("if (!global::bottlenoselabs.Dna.Framework.Profiler.IsEnabled)", StringComparison.Ordinal);
        var firstRegistration = source.IndexOf("JobTypes.Register<", StringComparison.Ordinal);
        Assert.True(guard >= 0);
        Assert.True(guard < firstRegistration);
    }

    [Fact]
    public void TypeParametersAndTypesThatOnlyTheirClassSeesAreLeftOut()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.DoesNotContain("<TJob>", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Resting", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Hiding", source, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingIsGeneratedWithoutJobs()
    {
        var (diagnostics, source) = Generate(Types);

        Assert.Empty(diagnostics);
        Assert.Equal(string.Empty, source);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string Source) Generate(params string[] files)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var trees = files.Select((file, i) => CSharpSyntaxTree.ParseText(file, parseOptions, $"/project/File{i}.cs", cancellationToken: TestContext.Current.CancellationToken));
        var compilation = CSharpCompilation.Create(
            "Snippet",
            trees,
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create([new JobTypeGenerator().AsSourceGenerator()], [], parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var generatorDiagnostics, TestContext.Current.CancellationToken);

        var diagnostics = generatorDiagnostics
            .Concat(outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken))
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .ToImmutableArray();
        var source = driver.GetRunResult().GeneratedTrees
            .Select(x => x.GetText(TestContext.Current.CancellationToken).ToString())
            .SingleOrDefault() ?? string.Empty;
        return (diagnostics, source);
    }
}
