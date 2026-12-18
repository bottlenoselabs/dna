// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class EntityTypeGeneratorTests
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x)),
        MetadataReference.CreateFromFile(typeof(bottlenoselabs.Dna.Framework.World).Assembly.Location)
    ];

    private const string Types = """
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        public enum Mood
        {
            Calm,
            Still = Calm,
            Wild
        }

        public struct Zebra
        {
            public int Carbon;
            public float Speed;
            public Mood Mood;
            public Vector3 Direction;
            public Entity Herd;
            public ArrayFixed<float> Heights;
            private readonly int _hidden;

            public Zebra(int hidden)
            {
                _hidden = hidden;
            }

            public uint Seed { get; init; }

            public readonly int GetHidden()
            {
                return _hidden;
            }
        }

        public readonly struct Apple;

        public readonly struct Mango;

        public readonly struct Queried;

        public struct Totals
        {
            public long Count;
        }

        public struct Walking : ISystem
        {
            public int Steps;

            public void Run(World world)
            {
            }

            public void Destroy()
            {
            }
        }
        """;

    private const string Uses = """
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        internal static class Program
        {
            public static void Run(World world)
            {
                var target = world.CreateEntity();
                _ = world.CreateEntity().Set(default(Zebra)).Add<Apple>().Add<Mango>(target);
                world.Set(default(Totals));
                world.AddSystem(default(Walking));
                foreach (var table in world.Query<Zebra>().With<Queried>())
                {
                    _ = table.GetTargets<Mango>();
                }

                SetAsComponent<Apple>(target);
            }

            private static void SetAsComponent<T>(Entity entity)
                where T : unmanaged
            {
                _ = entity.Set(default(T));
            }
        }
        """;

    [Fact]
    public void TypesAreAddedInNameOrderWithTheirKinds()
    {
        var (diagnostics, source) = Generate(Types, Uses);

        Assert.Empty(diagnostics);
        var apple = source.IndexOf("registry.AddTag<global::Game.Apple,", StringComparison.Ordinal);
        var mango = source.IndexOf("registry.AddRelationship<global::Game.Mango,", StringComparison.Ordinal);
        var totals = source.IndexOf("registry.AddComponent<global::Game.Totals,", StringComparison.Ordinal);
        var walking = source.IndexOf("registry.AddSystem<global::Game.Walking,", StringComparison.Ordinal);
        var zebra = source.IndexOf("registry.AddComponent<global::Game.Zebra,", StringComparison.Ordinal);
        Assert.True(apple >= 0);
        Assert.True(apple < mango && mango < totals && totals < walking && walking < zebra);
    }

    [Fact]
    public void TypesOnlyQueriedAndTypeParametersAreLeftOut()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.DoesNotContain("Queried", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<T,", source, StringComparison.Ordinal);
    }

    [Fact]
    public void FieldsAreDescribedByName()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("public global::System.ReadOnlySpan<byte> Name => \"Zebra\"u8;", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Carbon\"u8, value.Carbon);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Speed\"u8, value.Speed);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Direction\"u8, value.Direction);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Herd\"u8, value.Herd);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Seed\"u8, value.Seed);", source, StringComparison.Ordinal);
        Assert.Contains("fields.AddTypeName(\"Heights\"u8, \"ArrayFixed<float>\"u8);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Steps\"u8, value.Steps);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_hidden", source, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnumIsDescribedByTheNameOfItsValue()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("fields.Add(\"Mood\"u8, \"Calm\"u8);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Mood\"u8, \"Wild\"u8);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Still\"u8", source, StringComparison.Ordinal);
        Assert.Contains("fields.Add(\"Mood\"u8, (int)value.Mood);", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeUsedAsTwoKindsIsAnError()
    {
        const string misuse = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            internal static class Misuse
            {
                public static void Run(Entity entity)
                {
                    _ = entity.Set(default(Apple));
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, Uses, misuse);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.TwoKindsId, diagnostic.Id);
        Assert.Contains("'Apple' is used as a component here, but as a tag elsewhere", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("global::Game.Apple", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ATagWithFieldsIsAnError()
    {
        const string misuse = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Heavy
            {
                public int Weight;
            }

            internal static class Misuse
            {
                public static void Run(Entity entity)
                {
                    _ = entity.Add<Heavy>();
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, Uses, misuse);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.TagWithFieldsId, diagnostic.Id);
        Assert.DoesNotContain("global::Game.Heavy", source, StringComparison.Ordinal);
    }

    [Fact]
    public void NothingIsGeneratedWithoutEntities()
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

        var driver = CSharpGeneratorDriver.Create([new EntityTypeGenerator().AsSourceGenerator()], [], parseOptions)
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
