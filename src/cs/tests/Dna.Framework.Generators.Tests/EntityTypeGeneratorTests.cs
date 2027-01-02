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
            [NotState]
            public ArrayBounded<float> Heights;

            public bool IsGrazing;
            public Vector2 Spot;
            public Vector4 Stripes;
            public Quaternion Turn;
            public Matrix3x2 Place;
            public readonly long Born;
            public readonly Mood Temper;
            private readonly int _hidden;

            public Zebra(int hidden)
            {
                _hidden = hidden;
                Born = hidden;
                Temper = Mood.Wild;
            }

            public uint Seed { get; init; }

            public float Weight { get; set; }

            public readonly float Half => Speed / 2;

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

    private const string Layouts = """
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        public enum Kind
        {
            Small
        }

        public struct Part
        {
            public byte Size;
            public Kind Kind;
        }

        public struct Cell
        {
            public bool IsBlocked;
        }

        public struct Whole(float speed)
        {
            public const int Step = 1;
            private static readonly int s_count = 1;

            public int Count;
            public Part Part;
            private bottlenoselabs.Dna.Framework.MemoryBlock _cells;

            public readonly float Speed => speed;

            public readonly Cell First => _cells.AsSpan<Cell>()[0];

            public static void Run(World world)
            {
                _ = world.Get<Whole>();
            }
        }
        """;

    [Fact]
    public void GivenTypesOfSeveralKinds_WhenTheCodeIsGenerated_ThenTheyAreAddedInNameOrderWithTheirKinds()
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
    public void GivenAParallelSystem_WhenTheCodeIsGenerated_ThenItIsRegisteredAsOne()
    {
        const string flying = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Flying : IParallelSystem
            {
                public void Run(in EntityBatch batch)
                {
                }

                public static void Add(World world)
                {
                    world.AddSystem(default(Flying), world.Query());
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, flying);

        Assert.Empty(diagnostics);
        Assert.Contains("registry.AddParallelSystem<global::Game.Flying,", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Read<Zebra>()", "registry.AddComponent<global::Game.Zebra,")]
    [InlineData("Write<Zebra>()", "registry.AddComponent<global::Game.Zebra,")]
    [InlineData("GetSingleton<Totals>()", "registry.AddComponent<global::Game.Totals,")]
    [InlineData("GetTargets<Mango>()", "registry.AddRelationship<global::Game.Mango,")]
    public void GivenATypeOnlyUsedInABatch_WhenTheCodeIsGenerated_ThenItIsRegistered(string call, string registration)
    {
        var reading = $$"""
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public static class Reading
            {
                public static void Read(in EntityBatch batch)
                {
                    _ = batch.{{call}};
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, reading);

        Assert.Empty(diagnostics);
        Assert.Contains(registration, source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAGameLibrary_WhenTheCodeIsGenerated_ThenItRegistersTheTypes()
    {
        const string library = """
            namespace Game;

            public partial struct Library : bottlenoselabs.Dna.Framework.IGameLibrary;
            """;

        var (diagnostics, source) = Generate(Types, Uses + library.Replace("namespace Game;", string.Empty, StringComparison.Ordinal));

        Assert.Empty(diagnostics);
        Assert.Contains("partial struct Library", source, StringComparison.Ordinal);
        Assert.Contains("public static void RegisterEntityTypes(global::bottlenoselabs.Dna.Framework.EntityRegistry registry)", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public int Count;", "public float Count;")]
    [InlineData("public int Count;", "public int Number;")]
    [InlineData("public int Count;", "public int Count;\n    public int Other;")]
    [InlineData("public Part Part;", "public Part Part;\n    private byte _last;")]
    [InlineData("public byte Size;", "public sbyte Size;")]
    [InlineData("Small", "Tiny, Small")]
    [InlineData("public bool IsBlocked;", "public byte Blocked;")]
    [InlineData("Whole(float speed)", "Whole(int speed)")]
    public void GivenAType_WhenAFieldChanges_ThenItsLayoutChanges(string before, string after)
    {
        Assert.NotEqual(GetLayouts(Layouts), GetLayouts(Layouts.Replace(before, after, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("Step = 1", "Step = 2")]
    [InlineData("s_count = 1", "s_count = 2")]
    [InlineData("_ = world.Get<Whole>();", "_ = world.Get<Whole>().Count;")]
    [InlineData("_cells.AsSpan<Cell>()[0];", "_cells.AsSpan<Cell>()[_cells.AsSpan<Cell>().Length - 1];")]
    public void GivenAType_WhenAConstantOrAFunctionChanges_ThenItsLayoutStaysTheSame(string before, string after)
    {
        Assert.Contains(before, Layouts, StringComparison.Ordinal);
        Assert.Equal(GetLayouts(Layouts), GetLayouts(Layouts.Replace(before, after, StringComparison.Ordinal)));
    }

    [Fact]
    public void WhenCodeIsGeneratedForAGameAndItsLibrary_ThenTheirLayoutsAreTheSame()
    {
        var game = RunGenerator(CreateCompilation("Games.Snippet", [Layouts]), out _);
        var library = RunGenerator(CreateCompilation("Game", [Layouts]), out _);

        Assert.Equal(GetLayoutLines(game), GetLayoutLines(library));
    }

    [Fact]
    public void GivenATypeOfAReferencedProject_WhenTheCodeIsGenerated_ThenItHasAKeyOfItsOwn()
    {
        const string use = "using bottlenoselabs.Dna.Framework; static class Use { static void Run(World world) { _ = world.Get<Game.Whole>(); } }";
        var engine = CreateCompilation("Engine", [Layouts]);
        var game = CreateCompilation("Games.Snippet", [use]).AddReferences(engine.ToMetadataReference());

        Assert.NotEqual(GetLayoutLines(RunGenerator(engine, out _))[0], GetLayoutLines(RunGenerator(game, out _))[0]);
    }

    [Fact]
    public void GivenAType_WhenItsKindChanges_ThenItsLayoutChanges()
    {
        const string component = "using bottlenoselabs.Dna.Framework; namespace Game; public struct One; static class Use { static void Run(Entity entity) { _ = entity.Set(default(One)); } }";

        Assert.NotEqual(GetLayouts(component), GetLayouts(component.Replace("Set(default(One))", "Add<One>()", StringComparison.Ordinal)));
    }

    [Fact]
    public void GivenATypeThatIsOnlyQueried_WhenTheCodeIsGenerated_ThenItHasOnlyItsName()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("registry.AddName<global::Game.Queried>(0x", source, StringComparison.Ordinal);
        Assert.DoesNotContain("IEntityTypeDescriber<global::Game.Queried>", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenATypeParameter_WhenTheCodeIsGenerated_ThenItIsLeftOut()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.DoesNotContain("<T,", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenFieldsThatCanBeEdited_WhenTheCodeIsGenerated_ThenTheyAreEdited()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("public global::bottlenoselabs.Dna.Framework.StringSpan Name => \"Zebra\"u8;", source, StringComparison.Ordinal);
        Assert.Contains("ref global::Game.Zebra value,", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"Carbon\"u8, ref value.Carbon);", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"Speed\"u8, ref value.Speed);", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"Direction\"u8, ref value.Direction);", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"IsGrazing\"u8, ref value.IsGrazing);", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"Spot\"u8, ref value.Spot);", source, StringComparison.Ordinal);
        Assert.Contains("_ = fields.Edit(\"Steps\"u8, ref value.Steps);", source, StringComparison.Ordinal);
        Assert.Contains("var edited = value.Weight;", source, StringComparison.Ordinal);
        Assert.Contains("if (fields.Edit(\"Weight\"u8, ref edited))", source, StringComparison.Ordinal);
        Assert.Contains("value.Weight = edited;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenFieldsThatCannotBeEdited_WhenTheCodeIsGenerated_ThenTheyAreShown()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("fields.Show(\"Herd\"u8, value.Herd);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Stripes\"u8, value.Stripes);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Turn\"u8, value.Turn);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Place\"u8, value.Place);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Seed\"u8, value.Seed);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Born\"u8, value.Born);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Half\"u8, value.Half);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Count\"u8, value.Count);", source, StringComparison.Ordinal);
        Assert.Contains("fields.ShowTypeName(\"Heights\"u8, \"ArrayBounded<float>\"u8);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_hidden", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fields.Show(\"Half\"u8", true)]
    [InlineData("fields.ShowTypeName(\"Heights\"u8", true)]
    [InlineData("fields.Show(\"Seed\"u8", false)]
    [InlineData("fields.Show(\"Herd\"u8", false)]
    public void WhenTheCodeIsGenerated_ThenOnlyWhatIsNotStoredStateIsLeftOutOfTheState(string call, bool isLeftOut)
    {
        var (_, source) = Generate(Types, Uses);

        var lines = source.Split('\n');
        var line = Array.FindIndex(lines, x => x.Contains(call, StringComparison.Ordinal));
        Assert.Equal(isLeftOut, lines[line - 2].Contains("if (!fields.IsStateOnly)", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAnEnum_WhenTheCodeIsGenerated_ThenItIsEditedWithADropdownOfItsNames()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("global::Game.Mood.Calm => \"Calm\"u8,", source, StringComparison.Ordinal);
        Assert.Contains("if (fields.BeginEnum(\"Mood\"u8, current))", source, StringComparison.Ordinal);
        Assert.Contains("if (fields.EnumOption(\"Wild\"u8, value.Mood == global::Game.Mood.Wild))", source, StringComparison.Ordinal);
        Assert.Contains("value.Mood = global::Game.Mood.Wild;", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Still\"u8", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnEnumThatCannotChange_WhenTheCodeIsGenerated_ThenItIsShownByTheNameOfItsValue()
    {
        var (_, source) = Generate(Types, Uses);

        Assert.Contains("fields.Show(\"Temper\"u8, \"Calm\"u8);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Temper\"u8, \"Wild\"u8);", source, StringComparison.Ordinal);
        Assert.Contains("fields.Show(\"Temper\"u8, (int)value.Temper);", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenATypeUsedAsTwoKinds_WhenTheCodeIsGenerated_ThenItIsAnError()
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
    public void GivenASystemAddedAsAParallelSystemToo_WhenTheCodeIsGenerated_ThenItIsAnError()
    {
        const string misuse = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Both : ISystem, IParallelSystem
            {
                public static int ProgressesPerRun => 1;

                public static float BudgetShare => 0;

                public void Run(World world)
                {
                }

                public void Destroy()
                {
                }

                public void Run(in EntityBatch batch)
                {
                }

                public static void Add(World world)
                {
                    world.AddSystem(default(Both));
                    world.AddSystem(default(Both), world.Query());
                }
            }
            """;

        var (diagnostics, _) = Generate(Types, misuse);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.TwoKindsId, diagnostic.Id);
        Assert.Contains("a parallel system here, but as a system elsewhere", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[System.Runtime.CompilerServices.InlineArray(3)] public struct Three { private short _first; }")]
    [InlineData("[bottlenoselabs.Dna.Framework.ArrayFixed<short>(3)] public partial struct Three;")]
    public void GivenGapsAndMarkedFields_WhenTheCodeIsGenerated_ThenTheyAreNotInTheState(string three)
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Inside
            {
                public byte Small;
                public long Large;
            }

            [NotState]
            public struct Marked
            {
                public int Count;
            }

            public struct Gaps
            {
                public byte Kind;
                public int Count;
                [NotState]
                public float Shown;
                public Marked Marked;
                private int Hidden { get; set; }
                public Entity Target;
                public Three Three;
                public Inside Inside;
                public bool IsLast;

                public static void Add(World world)
                {
                    world.Set(default(Gaps));
                }
            }
            """;

        var (diagnostics, source) = Generate(state, "namespace Game; " + three);

        Assert.Empty(diagnostics);
        Assert.Contains("public int StateSizeBytes => nint.Size == 4 ? 64 : 72;", source, StringComparison.Ordinal);
        Assert.Contains("StateRanges => nint.Size == 4 ? [0, 1, 4, 4, 16, 4, 24, 14, 40, 1, 48, 9] : [0, 1, 4, 4, 16, 4, 32, 14, 48, 1, 56, 9];", source, StringComparison.Ordinal);
        Assert.Contains("EntityOffsets => nint.Size == 4 ? [20] : [24];", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[System.Runtime.CompilerServices.InlineArray(2)] public struct Slots { private Item _first; }", false)]
    [InlineData("[System.Runtime.CompilerServices.InlineArray(2)] public struct Slots { private Item _first; }", true)]
    [InlineData("[bottlenoselabs.Dna.Framework.ArrayFixed<Item>(2)] public partial struct Slots;", false)]
    [InlineData("[bottlenoselabs.Dna.Framework.ArrayFixed<Item>(2)] public partial struct Slots;", true)]
    public void GivenAFixedArrayAsAComponent_WhenTheCodeIsGenerated_ThenEachItemIsInTheState(string array, bool isReferenced)
    {
        var slots = """
            namespace Items;

            public struct Item
            {
                public long Price;
                public byte Kind;
            }

            """ + array;
        const string uses = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            internal static class Uses
            {
                public static void Run(World world)
                {
                    world.Set(default(Items.Slots));
                }
            }
            """;
        var items = CreateCompilation("Items", [slots]);
        _ = CSharpGeneratorDriver.Create(new ArrayFixedGenerator())
            .RunGeneratorsAndUpdateCompilation(items, out var itemsOutput, out _, TestContext.Current.CancellationToken);
        var game = isReferenced
            ? CreateCompilation("Game", [uses]).AddReferences(GetImage(itemsOutput))
            : CreateCompilation("Game", [uses, slots]);

        var source = RunGenerator(game, out _, out var diagnostics);

        Assert.Empty(diagnostics);
        Assert.Contains("public int StateSizeBytes => 32;", source, StringComparison.Ordinal);
        Assert.Contains("StateRanges => [0, 9, 16, 9];", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFixedArrayAfterASmallerField_WhenTheCodeIsGenerated_ThenItIsAligned()
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            [bottlenoselabs.Dna.Framework.ArrayFixed<int>(2)]
            public partial struct Slots;

            public struct Bag
            {
                public byte Kind;
                public Slots Slots;

                public static void Add(World world)
                {
                    world.Set(default(Bag));
                }
            }
            """;

        var (diagnostics, source) = Generate(state);

        Assert.Empty(diagnostics);
        Assert.Contains("public int StateSizeBytes => 12;", source, StringComparison.Ordinal);
        Assert.Contains("StateRanges => [0, 1, 4, 8];", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[NotState] public Slots Slots;", "")]
    [InlineData("public Slots Slots;", "[NotState]")]
    public void GivenAMarkedFixedArray_WhenTheCodeIsGenerated_ThenItIsNotInTheState(string field, string mark)
    {
        var state = $$"""
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            {{mark}}
            [bottlenoselabs.Dna.Framework.ArrayFixed<nint>(2)]
            public partial struct Slots;

            public struct Bag
            {
                public int Count;
                {{field}}

                public static void Add(World world)
                {
                    world.Set(default(Bag));
                }
            }
            """;

        var (diagnostics, source) = Generate(state);

        Assert.Empty(diagnostics);
        Assert.Contains("StateRanges => [0, 4];", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMarkedHandleOfAPool_WhenTheCodeIsGenerated_ThenItIsNotInTheState()
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Bag
            {
                public int Count;
                [NotState] public bottlenoselabs.Dna.Framework.Handle<int> Item;

                public static void Add(World world)
                {
                    world.Set(default(Bag));
                }
            }
            """;

        var (diagnostics, source) = Generate(state);

        Assert.Empty(diagnostics);
        Assert.Contains("StateRanges => [0, 4];", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFixedArrayOfPointersAsAComponent_WhenTheCodeIsGenerated_ThenTheErrorNamesIt()
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            [bottlenoselabs.Dna.Framework.ArrayFixed<nint>(2)]
            public partial struct Slots
            {
                public static void Add(World world)
                {
                    world.Set(default(Slots));
                }
            }
            """;

        var (diagnostics, _) = Generate(state);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.NotComparableId, diagnostic.Id);
        Assert.Contains("its field 'Slots'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMarkedEntity_WhenTheCodeIsGenerated_ThenItIsNotSaved()
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Watching
            {
                public int Count;
                [NotState]
                public Entity Shown;

                public static void Add(World world)
                {
                    world.Set(default(Watching));
                }
            }
            """;

        var (diagnostics, source) = Generate(state);

        Assert.Empty(diagnostics);
        Assert.Contains("EntityOffsets => [];", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public nint Field;", "Field")]
    [InlineData("public decimal Field;", "Field")]
    [InlineData("public System.DateTime Field;", "Field")]
    [InlineData("public int? Field;", "Field")]
    [InlineData("public bottlenoselabs.Dna.Framework.ArrayBounded<int> Field;", "Field._array")]
    [InlineData("public bottlenoselabs.Dna.Framework.Handle<int> Field;", "Field")]
    [InlineData("public Slots Field; [bottlenoselabs.Dna.Framework.ArrayFixed<nint>(2)] public partial struct Slots;", "Field")]
    [InlineData("public Slots Field; [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] [bottlenoselabs.Dna.Framework.ArrayFixed<int>(2)] public partial struct Slots;", "Field")]
    [InlineData("public Packed Field; [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] public struct Packed { public byte Kind; public int Count; }", "Field")]
    [InlineData("public Loose Field; [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Auto)] public struct Loose { public int Count; }", "Field")]
    public void GivenAFieldThatCannotBeCompared_WhenTheCodeIsGenerated_ThenItIsAnErrorUnlessItIsMarked(string field, string path)
    {
        var state = "using bottlenoselabs.Dna.Framework; namespace Game; public struct One { " + field + " static void Add(World world) { world.Set(default(One)); } }";

        var (diagnostics, _) = Generate(state);
        var (diagnosticsWhenMarked, source) = Generate(state.Replace("public struct One", "[NotState] public struct One", StringComparison.Ordinal));

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.NotComparableId, diagnostic.Id);
        Assert.Contains("its field '" + path, diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(diagnosticsWhenMarked);
        Assert.Contains("public bool IsState => false;", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public struct Heavy { public int Weight; }")]
    [InlineData("[bottlenoselabs.Dna.Framework.ArrayFixed<int>(2)] public partial struct Heavy;")]
    public void GivenATagWithFields_WhenTheCodeIsGenerated_ThenItIsAnError(string heavy)
    {
        const string misuse = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            internal static class Misuse
            {
                public static void Run(Entity entity)
                {
                    _ = entity.Add<Heavy>();
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, Uses, misuse, "namespace Game; " + heavy);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(EntityTypeGenerator.TagWithFieldsId, diagnostic.Id);
        Assert.DoesNotContain("global::Game.Heavy", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTypesWithTheSameNameInTwoNamespaces_WhenTheCodeIsGenerated_ThenTheyHaveTheirOwnHashes()
    {
        const string herd = """
            using bottlenoselabs.Dna.Framework;

            namespace Herd;

            public readonly struct Apple;

            internal static class Uses
            {
                public static void Run(Entity entity)
                {
                    _ = entity.Add<Apple>();
                }
            }
            """;

        var (diagnostics, source) = Generate(Types, Uses, herd);

        Assert.Empty(diagnostics);
        var hashes = source.Split('\n').Where(static line => line.Contains("ulong NameHash", StringComparison.Ordinal)).ToArray();
        Assert.Equal(6, hashes.Length);
        Assert.Equal(hashes.Length, hashes.Distinct().Count());
    }

    [Fact]
    public void GivenAPluginWithAReference_WhenTheCodeIsGenerated_ThenItRegistersItsTypesAndThoseOfTheReference()
    {
        const string engineUses = """
            using bottlenoselabs.Dna.Framework;

            namespace Engine;

            internal readonly struct Hidden;

            internal static class Uses
            {
                public static void Run(Entity entity)
                {
                    _ = entity.Add<Hidden>();
                }
            }
            """;
        const string plugin = """
            namespace Game;

            public partial struct GamePlugin : bottlenoselabs.Dna.Framework.IPlugin;
            """;
        var engine = CreateCompilation("Some.Engine-2D", [engineUses]);
        _ = RunGenerator(engine, out var engineOutput);

        var game = CreateCompilation("Snippet", [Types, Uses, plugin]).AddReferences(engineOutput.ToMetadataReference());
        var source = RunGenerator(game, out var output);

        Assert.Contains("partial struct GamePlugin", source, StringComparison.Ordinal);
        Assert.Contains("global::bottlenoselabs.Dna.Generated.EntityTypeModule_Some_Engine_2D.Register(registry);", source, StringComparison.Ordinal);
        Assert.Contains("global::bottlenoselabs.Dna.Generated.EntityTypeModule_Snippet.Register(registry);", source, StringComparison.Ordinal);
        var generated = output.SyntaxTrees.Last();
        Assert.DoesNotContain(output.GetDiagnostics(TestContext.Current.CancellationToken), x => x.Location.SourceTree == generated && x.Severity >= DiagnosticSeverity.Warning);
    }

    [Fact]
    public void GivenAPluginWithoutTypes_WhenTheCodeIsGenerated_ThenItRegistersThoseOfTheFramework()
    {
        const string plugin = """
            namespace Game;

            public partial struct GamePlugin : bottlenoselabs.Dna.Framework.IPlugin;
            """;

        var (_, source) = Generate(plugin);

        Assert.Contains("global::bottlenoselabs.Dna.Generated.EntityTypeModule_bottlenoselabs_Dna_Framework_Entities.Register(registry);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("EntityTypeModule_Snippet", source, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoEntities_WhenTheCodeIsGenerated_ThenItIsEmpty()
    {
        var (diagnostics, source) = Generate(Types);

        Assert.Empty(diagnostics);
        Assert.Equal(string.Empty, source);
    }

    [Fact]
    public void GivenATypeOfAnotherProject_WhenTheCodeIsGenerated_ThenItsStateHasTheSameLayoutAsInItsOwn()
    {
        var state = CreateState(string.Empty, string.Empty);
        const string use = """
            using bottlenoselabs.Dna.Framework;

            namespace Uses;

            internal static class Use
            {
                public static void Run(World world)
                {
                    world.Set(default(Game.Bag));
                }
            }
            """;
        var own = CreateCompilation("Own", [state]);
        var uses = CreateCompilation("Uses", [use]).AddReferences(GetImage(own));

        var ownSource = RunGenerator(own, out _);
        var usesSource = RunGenerator(uses, out _);

        Assert.Equal(GetStateLayout(ownSource), GetStateLayout(usesSource));
    }

    [Theory]
    [InlineData("int Count", "int Number", false)]
    [InlineData("int Count", "float Count", false)]
    [InlineData("Slow, Fast", "Fast, Slow", false)]
    [InlineData("Slow, Fast", "Slow, Fast = 5", false)]
    [InlineData("InlineArray(2)", "InlineArray(3)", false)]
    [InlineData("long Price", "long Cost", false)]
    [InlineData("int Shown", "float Drawn", true)]
    [InlineData("Plain, Bright", "Bright, Plain", true)]
    public void WhenAFieldChanges_ThenTheLayoutOfTheStateDoesOnlyIfItIsInTheState(
        string before,
        string after,
        bool isSame)
    {
        var (_, source) = Generate(CreateState(string.Empty, string.Empty));

        var (_, changed) = Generate(CreateState(before, after));

        Assert.Equal(isSame, GetStateLayout(source) == GetStateLayout(changed));
    }

    private static string CreateState(string before, string after)
    {
        const string state = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public enum Pace { Slow, Fast }

            public enum Look { Plain, Bright }

            public struct Item
            {
                public long Price;
            }

            [System.Runtime.CompilerServices.InlineArray(2)]
            public struct Items
            {
                private Item _first;
            }

            public readonly struct Hidden
            {
                private readonly int _value;
                public int Other { get; init; }
            }

            public struct Bag
            {
                public int Count;
                public Pace Pace;
                public Items Items;
                public Hidden Hidden;
                public Entity Target;
                [NotState]
                public int Shown;
                [NotState]
                public Look Look;

                public static void Add(World world)
                {
                    world.Set(default(Bag));
                }
            }
            """;
        return before.Length == 0 ? state : state.Replace(before, after, StringComparison.Ordinal);
    }

    private static string GetStateLayout(string source)
    {
        const string start = "ulong StateLayoutHash => ";
        var index = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(index >= 0);
        return source[index..].Split(';')[0];
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string Source) Generate(params string[] files)
    {
        var source = RunGenerator(CreateCompilation("Snippet", files), out var output, out var generatorDiagnostics);
        var diagnostics = generatorDiagnostics
            .Concat(output.GetDiagnostics(TestContext.Current.CancellationToken))
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .ToImmutableArray();
        return (diagnostics, source);
    }

    private static CSharpCompilation CreateCompilation(string assemblyName, string[] files)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var trees = files.Select((file, i) => CSharpSyntaxTree.ParseText(file, parseOptions, $"/project/File{i}.cs", cancellationToken: TestContext.Current.CancellationToken));
        return CSharpCompilation.Create(
            assemblyName,
            trees,
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static PortableExecutableReference GetImage(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.Success);
        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static string RunGenerator(Compilation compilation, out Compilation output)
    {
        return RunGenerator(compilation, out output, out _);
    }

    private static string RunGenerator(
        Compilation compilation,
        out Compilation output,
        out ImmutableArray<Diagnostic> diagnostics)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var driver = CSharpGeneratorDriver.Create([new EntityTypeGenerator().AsSourceGenerator()], [], parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out output, out diagnostics, TestContext.Current.CancellationToken);
        return driver.GetRunResult().GeneratedTrees
            .Select(x => x.GetText(TestContext.Current.CancellationToken).ToString())
            .SingleOrDefault() ?? string.Empty;
    }

    private static string[] GetLayouts(string code)
    {
        return GetLayoutLines(Generate(code).Source);
    }

    private static string[] GetLayoutLines(string source)
    {
        var lines = source.Split('\n').Where(static line => line.Contains("ulong Layout", StringComparison.Ordinal)).ToArray();
        _ = Assert.Single(lines);
        return lines;
    }
}
