// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class SystemAccessTests
{
    private const string Alone = "RunAlone()";

    private const string Types = """
        using System;
        using System.Collections.Generic;
        using bottlenoselabs.Dna.Framework;

        namespace Game;

        public struct Size
        {
            public float Value;
            public Vector2 Across;

            public readonly float Half => Value / 2;

            public void Grow()
            {
                Value += 1;
            }

            public static Size operator +(Size left, Size right)
            {
                return new Size { Value = left.Value + right.Value };
            }
        }

        public struct Speed
        {
            public float Value;
        }

        public struct Wind
        {
            public float Value;
        }

        public struct Herd
        {
            public Entity Leader;
        }

        [NotState]
        public struct Names
        {
            public ArrayBounded<int> Items;
        }

        [System.Runtime.CompilerServices.InlineArray(4)]
        public struct Four
        {
            private int _first;
        }

        [NotState]
        public struct Line
        {
            public ArrayBoundedInline<int, Four> Items;

            public readonly void Put()
            {
                Items[0] = 1;
            }
        }

        public struct Walk
        {
            public int Index;

            public int Current => Index;

            public Walk GetEnumerator()
            {
                Index++;
                return this;
            }

            public bool MoveNext()
            {
                return false;
            }
        }

        public struct Counter
        {
            public int Count;
            private int _value;

            [System.Diagnostics.CodeAnalysis.UnscopedRef]
            public ref int Value
            {
                get
                {
                    Count++;
                    return ref _value;
                }
            }
        }

        public readonly struct Hidden;

        [ArrayFixed<int>(4)]
        public partial struct Slots;

        public struct Bag
        {
            public Slots Slots;
        }

        public static class Shared
        {
            public static readonly int Most = 4;
            public static int Count;
            public static World World;

            public static int Next { get; set; }
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x))
    ];

    [Theory]
    [InlineData("var speed = world.Get<Speed>().Value;", "Read<Speed>()")]
    [InlineData("var speed = world.Get<Speed>();", "Read<Speed>()")]
    [InlineData("ref readonly var speed = ref world.Get<Speed>();", "Read<Speed>()")]
    [InlineData("ref var speed = ref world.Get<Speed>();", "Write<Speed>()")]
    [InlineData("world.Get<Speed>().Value = 1;", "Write<Speed>()")]
    [InlineData("world.Get<Speed>().Value += 1;", "Write<Speed>()")]
    [InlineData("world.Get<Speed>().Value++;", "Write<Speed>()")]
    [InlineData("world.Get<Size>().Across.X = 1;", "Write<Size>()")]
    [InlineData("world.Get<Size>().Grow();", "Write<Size>()")]
    [InlineData("var half = world.Get<Size>().Half;", "Read<Size>()")]
    [InlineData("world.Get<Speed>().Value = world.Get<Wind>().Value;", "Read<Wind>() Write<Speed>()")]
    [InlineData("var was = world.Get<Speed>(); world.Get<Speed>() = default;", "Write<Speed>()")]
    [InlineData("var has = world.Has<Speed>();", "Read<Speed>()")]
    [InlineData("var up = Up;", "")]
    [InlineData("foreach (var table in _query) { var speeds = table.GetSpan<Speed>(); }", "Write<Speed>()")]
    [InlineData("foreach (var table in _query) { ReadOnlySpan<Speed> speeds = table.GetSpan<Speed>(); }", "Read<Speed>()")]
    [InlineData("foreach (var table in _query) { foreach (ref readonly var speed in table.GetSpan<Speed>()) { } }", "Read<Speed>()")]
    [InlineData("foreach (var table in _query) { foreach (var speed in table.GetSpan<Speed>()) { } }", "Read<Speed>()")]
    [InlineData("foreach (var table in _query) { foreach (ref var speed in table.GetSpan<Speed>()) { speed.Value = 1; } }", "Write<Speed>()")]
    [InlineData("foreach (var table in _query) { table.GetSpan<Speed>()[0].Value = 1; }", "Write<Speed>()")]
    [InlineData("foreach (var table in _query) { var speed = table.GetSpan<Speed>()[0].Value; }", "Read<Speed>()")]
    [InlineData("var speed = world.Get<Herd>().Leader.Get<Speed>().Value;", "Read<Herd>() Read<Speed>()")]
    [InlineData("world.Get<Herd>().Leader.Get<Speed>().Value = 1;", "Read<Herd>() Write<Speed>()")]
    [InlineData("var most = Shared.Most;", "")]
    [InlineData("foreach (var table in _query) { foreach (scoped ref var speed in table.GetSpan<Speed>()) { speed.Value = 1; } }", "Write<Speed>()")]
    [InlineData("foreach (var step in world.Get<Walk>()) { }", "Write<Walk>()")]
    [InlineData("var value = world.Get<Counter>().Value;", "Write<Counter>()")]
    public void WhenASystemUsesComponents_ThenWhatItReadsAndWritesIsFound(string run, string expected)
    {
        var access = Read(run);

        Assert.Equal(expected, access);
    }

    [Theory]
    [InlineData("Blow(world);", "static void Blow(World world) { world.Get<Speed>().Value = 1; }", "Write<Speed>()")]
    [InlineData("Blow(world.Get<Speed>());", "static void Blow(in Speed speed) { }", "Read<Speed>()")]
    [InlineData("Blow(ref world.Get<Speed>());", "static void Blow(ref Speed speed) { }", "Write<Speed>()")]
    [InlineData("Find(world).Value = 1;", "static ref Speed Find(World world) { return ref world.Get<Speed>(); }", "Write<Speed>()")]
    [InlineData("Find<Speed>(world);", "static void Find<T>(World world) where T : unmanaged { ref var found = ref world.Get<T>(); }", "Write<Speed>()")]
    [InlineData("new Finder<Speed>().Find(world);", "struct Finder<T> where T : unmanaged { public void Find(World world) { Deeper<T>(world); } static void Deeper<TAny>(World world) where TAny : unmanaged { var found = world.Get<TAny>(); } }", "Read<Speed>()")]
    [InlineData("Again(world, 3);", "static void Again(World world, int left) { if (left > 0) { Again(world, left - 1); } var speed = world.Get<Speed>(); }", "Read<Speed>()")]
    [InlineData("var finder = new Finder(world);", "struct Finder { public Finder(World world) { world.Get<Speed>().Value = 1; } }", "Write<Speed>()")]
    [InlineData("var found = new Finder(world).Found;", "readonly struct Finder { private readonly World _world; public Finder(World world) { _world = world; } public float Found => _world.Get<Speed>().Value; }", "Read<Speed>()")]
    [InlineData("var sum = new Sum(world); sum += 1;", "readonly struct Sum { private readonly World _world; public Sum(World world) { _world = world; } public static Sum operator +(Sum sum, int count) { sum._world.Get<Speed>().Value = count; return sum; } }", "Write<Speed>()")]
    [InlineData("Find(world).Value = 1;", "static ref Speed Find(World world) => ref (world.Get<Speed>());", "Write<Speed>()")]
    [InlineData("new Outer<Speed>.Inner<Wind>().Find(world);", "struct Outer<T> where T : unmanaged { public struct Inner<TOther> { public void Find(World world) { world.Get<T>() = default; } } }", "Write<Speed>()")]
    [InlineData("new Outer<Speed>().Find(world);", "struct Outer<T> where T : unmanaged { public void Find(World world) { Inner.Find(world); } static class Inner { public static void Find(World world) { world.Get<T>() = default; } } }", "Write<Speed>()")]
    [InlineData("Local(); void Local() { world.Get<Speed>().Value = 1; }", "", "Write<Speed>()")]
    public void GivenFunctionsOfItsProject_WhenASystemCallsThem_ThenTheyAreFollowed(
        string run,
        string members,
        string expected)
    {
        var access = Read(run, members);

        Assert.Equal(expected, access);
    }

    [Theory]
    [InlineData("var count = world.Get<Names>().Items.Count;", "")]
    [InlineData("_numbers.Clear();", "private ArrayBounded<int> _numbers;")]
    [InlineData("var count = Kept.Numbers.Count;", "static class Kept { public static readonly ArrayBounded<int> Numbers; }")]
    [InlineData("Kept.Numbers.Clear();", "static class Kept { public static ArrayBounded<int> Numbers { get; } }")]
    public void WhenASystemUsesMemoryOutsideTheEntities_ThenItSaysSo(string run, string members)
    {
        var access = Read(run, members);

        Assert.Contains("UseMemory()", access, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("world.Get<Line>().Items.AsSpan()[0] = 1;", "")]
    [InlineData("world.Get<Line>().Put();", "")]
    [InlineData("foreach (ref var item in world.Get<Line>().Items) { item = 1; }", "")]
    [InlineData("ref readonly var line = ref world.Get<Line>(); line.Items[0] = 1;", "")]
    [InlineData("Put(world.Get<Line>());", "static void Put(in Line line) { line.Items[0] = 1; }")]
    [InlineData("foreach (var table in _query) { ReadOnlySpan<Line> lines = table.GetSpan<Line>(); lines[0].Items[0] = 1; }", "")]
    public void GivenItemsInsideAComponent_WhenASystemUsesThem_ThenTheComponentIsWritten(string run, string members)
    {
        var access = Read(run, members);

        Assert.Equal("Write<Line>()", access);
    }

    [Theory]
    [InlineData("var slot = world.Get<Bag>().Slots[0];", "Read<Bag>()")]
    [InlineData("var slot = Math.Max(world.Get<Bag>().Slots[0], 1);", "Write<Bag>()")]
    public void GivenAFixedArray_WhenASystemUsesIt_ThenItIsReadOrCountsAsWritten(string run, string expected)
    {
        var access = Read(run);

        Assert.Equal(expected, access);
    }

    [Theory]
    [InlineData("world.Get<Names>().Items.Add(1);", "")]
    [InlineData("var mood = _moods.AsSpan()[0];", "private ArrayBounded<Mood> _moods; enum Mood { Calm, Wild }")]
    [InlineData("var day = _days.AsSpan()[0];", "private ArrayBounded<DayOfWeek> _days;")]
    [InlineData("_entities.Add(world.Get<Herd>().Leader);", "private ArrayBounded<Entity> _entities;")]
    [InlineData("var most = new Pool<Speed>().Use();", "struct Pool<T> { public int Use() { return Sizes.Most + Of<int>.Most; } static class Sizes { public static readonly int Most = 4; } static class Of<TOther> { public static readonly int Most = 4; } }")]
    [InlineData("var size = Get<Size>();", "static ref readonly T Get<T>() { return ref Kept<T>.Value; } static class Kept<T> { public static readonly T Value; }")]
    [InlineData("var found = Kept<Size>.Found;", "static class Kept<T> where T : unmanaged { public static int Found { get; } = Find(); static int Find() { Span<T> two = stackalloc T[2]; two.Clear(); return two.Length; } }")]
    [InlineData("Span<byte> text = stackalloc byte[4]; var length = Utf8.Write(\"Wind\"u8, text, out var isWhole);", "")]
    [InlineData("_sizes.AsSpan().Sort(new BySize());", "private ArrayBounded<Size> _sizes; struct BySize : IComparer<Size> { public int Compare(Size left, Size right) { return left.Value.CompareTo(right.Value); } }")]
    public void GivenACollection_WhenASystemChangesIt_ThenTheSystemDoesNotRunAlone(string run, string members)
    {
        var access = Read(run, members);

        Assert.DoesNotContain(Alone, access, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAComparerThatReadsEntities_WhenASystemSortsWithIt_ThenWhatItReadsIsFound()
    {
        const string members = "private ArrayBounded<Entity> _entities; struct BySpeed : IComparer<Entity> { public int Compare(Entity left, Entity right) { return left.Get<Speed>().Value.CompareTo(right.Get<Speed>().Value); } }";

        var access = Read("_entities.AsSpan().Sort(new BySpeed());", members);

        Assert.Equal("Read<Speed>() UseMemory()", access);
    }

    [Theory]
    [InlineData("world.CreateEntity();")]
    [InlineData("world.Get<Herd>().Leader.Destroy();")]
    [InlineData("world.Get<Herd>().Leader.Set(default(Speed));")]
    [InlineData("world.Get<Herd>().Leader.Add<Hidden>();")]
    [InlineData("world.Get<Herd>().Leader.Remove<Hidden>();")]
    [InlineData("world.Set(default(Speed));")]
    [InlineData("world.Remove<Speed>();")]
    [InlineData("var query = world.Query<Speed>();")]
    [InlineData("var query = _query.With<Hidden>();")]
    public void WhenASystemChangesEntitiesOrMakesAQuery_ThenItRunsAlone(string run)
    {
        var access = Read(run);

        Assert.Equal(Alone, access);
    }

    [Theory]
    [InlineData("Shared.Count = 1;", "")]
    [InlineData("var count = Shared.Count;", "")]
    [InlineData("var next = Shared.Next;", "")]
    [InlineData("var speed = Shared.World.Get<Speed>();", "")]
    [InlineData("Action run = () => { }; run();", "")]
    [InlineData("object boxed = world.Get<Speed>(); var text = boxed.ToString();", "")]
    [InlineData("IFinder finder = new Finder(); finder.Find(world);", "interface IFinder { void Find(World world); } struct Finder : IFinder { public void Find(World world) { } }")]
    [InlineData("Find(new Finder(), world);", "static void Find<T>(T finder, World world) where T : IFinder { finder.Find(world); } interface IFinder { void Find(World world); } struct Finder : IFinder { public void Find(World world) { } }")]
    [InlineData("new Finder().Find(world);", "class Finder { public virtual void Find(World world) { } }")]
    [InlineData("Local<Speed>(); void Local<T>() where T : unmanaged { var found = world.Get<T>(); }", "")]
    [InlineData("var items = new int[1];", "")]
    [InlineData("foreach (var item in Items()) { }", "static IEnumerable<int> Items() { yield return Shared.Count; }")]
    [InlineData("unsafe { var speed = world.Get<Speed>(); var address = &speed; }", "")]
    [InlineData("var text = $\"{world.Count}\";", "")]
    [InlineData("lock (Kept.Gate) { }", "static class Kept { public static readonly object Gate = new(); }")]
    [InlineData("Profiler.End();", "")]
    [InlineData("var isSame = new Pair() == new Pair();", "record struct Pair { public Finder Finder; } struct Finder : IEquatable<Finder> { public bool Equals(Finder other) { return Shared.Count++ > 0; } }")]
    [InlineData("var place = _pairs.AsSpan().IndexOf(default(Pair));", "private ArrayBounded<Pair> _pairs; record struct Pair { public int Left; }")]
    [InlineData("var text = \"x\"; text += new Finder();", "struct Finder { public override string ToString() { Shared.Count++; return string.Empty; } }")]
    [InlineData("(float, int)? pair = (new Finder(), 1);", "struct Finder { public static implicit operator float(Finder finder) { return Shared.Count++; } }")]
    [InlineData("foreach ((float, int) pair in _pairs.AsSpan()) { }", "private ArrayBounded<(Finder, int)> _pairs; struct Finder { public static implicit operator float(Finder finder) { return Shared.Count++; } }")]
    [InlineData("var value = Kept.Value;", "static class Kept { public static readonly int Value = Shared.Count++; }")]
    [InlineData("var value = Kept.Value;", "static class Kept { public static int Value { get; } = Shared.Count++; }")]
    [InlineData("var value = Kept.Value;", "static class Kept { public static readonly int Value; static Kept() { Shared.Count++; } }")]
    [InlineData("Kept.Items[0] = 1;", "static class Kept { public static readonly ArrayBoundedInline<int, Four> Items; }")]
    [InlineData("Kept.Use();", "static class Kept { static Kept() { Shared.Count++; } public static void Use() { } }")]
    [InlineData("Log.MinimumLevel = LogLevel.Error;", "")]
    [InlineData("System.Runtime.CompilerServices.Unsafe.AsRef(in world.Get<Speed>()).Value = 1;", "")]
    [InlineData("Deep<Speed>(world, 3);", "struct Pair<T> where T : unmanaged { public T Left; } static void Deep<T>(World world, int left) where T : unmanaged { if (left > 0) { Deep<Pair<T>>(world, left - 1); } }")]
    [InlineData("var finder = new Finder(1);", "struct Finder { private int _count = Shared.Count++; public Finder(int count) { } }")]
    [InlineData("var finder = new Finder(1);", "struct Finder { private float _count = new Most(); public Finder(int count) { } } struct Most { public static implicit operator float(Most most) { return Shared.Count++; } }")]
    [InlineData("var finder = new Finder(1);", "partial struct Finder { public partial int Count { get; set; } public Finder(int count) { } } partial struct Finder { public partial int Count { get => field; set => field = value; } = Shared.Count++; }")]
    [InlineData("var finder = new Finder<int>(1);", "partial struct Finder<T> { public partial int Count { get; set; } public Finder(int count) { } } partial struct Finder<T> { public partial int Count { get => field; set => field = value; } = Shared.Count++; }")]
    [InlineData("var found = Kept<Finder>.Found;", "static class Kept<T> where T : unmanaged, IComparable<T> { public static int Found { get; } = Find(); static int Find() { Span<T> two = stackalloc T[2]; two.Sort(); return 1; } } struct Finder : IComparable<Finder> { public int CompareTo(Finder other) { return Shared.Count++; } }")]
    [InlineData("Use<Finder>();", "static void Use<T>() where T : unmanaged, IComparable<T> { var found = Kept<T>.Found; } static class Kept<T> where T : unmanaged, IComparable<T> { public static readonly int Found = Find(); static int Find() { Span<T> two = stackalloc T[2]; two.Sort(); return 1; } } struct Finder : IComparable<Finder> { public int CompareTo(Finder other) { return Shared.Count++; } }")]
    [InlineData("Get<Line>().Put();", "static ref readonly T Get<T>() { return ref Kept<T>.Value; } static class Kept<T> { public static readonly T Value; }")]
    [InlineData("var deep = Kept<int>.Deep;", "struct Pair<T> { public T Left; } static class Kept<T> { public static readonly int Deep = Kept<Pair<T>>.Deep + Kept<(T, T)>.Deep; }")]
    [InlineData("var deep = Kept<int>.Deep;", "struct Pair<T, TOther> where T : unmanaged where TOther : unmanaged { public T A; public TOther B; } static class Kept<T> where T : unmanaged { public static readonly int Deep = default(Span<T>).Length + Kept<Pair<T, T>>.Deep; }")]
    [InlineData("var finder = new Finder(1);", "class Finder { public Finder(int count) { } ~Finder() { Shared.Count++; } }")]
    [InlineData("var finder = new Finder();", "class Finder : Base; class Base { public Base() { Shared.Count++; } }")]
    [InlineData("var (left, right) = new Finder();", "struct Finder { public void Deconstruct(out int left, out int right) { left = Shared.Count++; right = 0; } }")]
    [InlineData("var (one, (left, right)) = (1, new Finder());", "struct Finder { public void Deconstruct(out int left, out int right) { left = Shared.Count++; right = 0; } }")]
    [InlineData("foreach (var (left, right) in _finders.AsSpan()) { }", "private ArrayBounded<Finder> _finders; struct Finder { public void Deconstruct(out int left, out int right) { left = Shared.Count++; right = 0; } }")]
    [InlineData("foreach (float finder in _finders.AsSpan()) { }", "private ArrayBounded<Finder> _finders; struct Finder { public static implicit operator float(Finder finder) { return Shared.Count++; } }")]
    [InlineData("foreach (var step in new Steps()) { }", "ref struct Steps { public int Current => 0; public Steps GetEnumerator() { return this; } public bool MoveNext() { return false; } public void Dispose() { Shared.Count++; } }")]
    [InlineData("(float, int) pair = (new Finder(), 1);", "struct Finder { public static implicit operator float(Finder finder) { return Shared.Count++; } }")]
    [InlineData("var both = new Finder() && new Finder();", "struct Finder { public static bool operator true(Finder finder) { return true; } public static bool operator false(Finder finder) { return Shared.Count++ > 0; } public static Finder operator &(Finder left, Finder right) { return left; } }")]
    [InlineData("var text = \"x\" + new Finder();", "struct Finder { public override string ToString() { Shared.Count++; return string.Empty; } }")]
    public void WhenItIsNotSureWhatASystemTouches_ThenTheSystemRunsAlone(string run, string members)
    {
        var access = Read(run, members);

        Assert.Equal(Alone, access);
    }

    [Fact]
    public void GivenTooManyKindsOfAType_WhenASystemUsesThem_ThenTheSystemRunsAlone()
    {
        var kept = Enumerable.Range(0, 16).Select(static i => $"static class Kept{i}<T> where T : unmanaged {{ public static readonly int Value = Kept{i + 1}<One<T>>.Value + Kept{i + 1}<Two<T>>.Value; }}");
        var members = string.Join(" ", kept) + " static class Kept16<T> { public static readonly int Value = 1; } struct One<T> where T : unmanaged { public T Item; } struct Two<T> where T : unmanaged { public T Item; }";

        var access = Read("var value = Kept0<int>.Value;", members);

        Assert.Equal(Alone, access);
    }

    [Theory]
    [InlineData("new Engine.Gust().Measure(3);")]
    [InlineData("var strength = new Engine.Gust().Strength;")]
    [InlineData("var gust = new Engine.Gust(); gust.Leader = world.Get<Herd>().Leader;")]
    [InlineData("var gust = new Engine.Gust() + world.Get<Herd>().Leader;")]
    [InlineData("var gust = (Engine.Gust)world.Get<Herd>().Leader;")]
    [InlineData("var strength = new Engine.Gust()[world.Get<Herd>().Leader];")]
    [InlineData("_entities.AsSpan().Sort(new Engine.ByGust());")]
    public void GivenCodeOfAnotherProject_WhenASystemCallsIt_ThenTheSystemRunsAlone(string run)
    {
        var access = ReadWithEngine(run);

        Assert.Equal(Alone, access);
    }

    [Theory]
    [InlineData("var gust = new Engine.Gust { Count = 1 };", "")]
    [InlineData("new Engine.Calm().Measure(3);", "")]
    [InlineData("var numbers = new Engine.Calm().Numbers;", "UseMemory()")]
    [InlineData("_entities.AsSpan().Sort(new Engine.ByCalm());", "UseMemory()")]
    [InlineData("var first = world.Get<Engine.Calm>().First();", "Write<global::Engine.Calm>()")]
    [InlineData("var wind = world.Get<Engine.Calm>().GetWind();", "Read<global::Engine.Calm>()")]
    public void GivenCodeThatUsesOnlyItsArguments_WhenASystemCallsIt_ThenItIsTrusted(string run, string expected)
    {
        var access = ReadWithEngine(run);

        Assert.Equal(expected, access);
    }

    [Fact]
    public void GivenDnasSpanFunctions_WhenASystemCallsThem_ThenTheSystemDoesNotRunAlone()
    {
        const string functions = "namespace Dna; public static class SpanFunctions { public static int Find<T>(System.ReadOnlySpan<T> span, T value) { return span.Length; } }";
        var reference = GetImage(CreateCompilation("bottlenoselabs.Dna.Framework.Spans", functions));
        var emptyWithDotNet = References.Where(static x => x.Display!.EndsWith("bottlenoselabs.Dna.Framework.Spans.dll", StringComparison.Ordinal));
        var system = CreateSystem("var place = Dna.SpanFunctions.Find(_numbers.AsSpan(), 1);", "private ArrayBounded<int> _numbers;");

        var access = Read(CreateCompilation("Snippet", Types, system).RemoveReferences(emptyWithDotNet).AddReferences(reference));

        Assert.Equal("UseMemory()", access);
    }

    [Fact]
    public void GivenASystemUsedAsSomethingElseFirst_WhenItIsAdded_ThenItsAccessIsKept()
    {
        const string first = "using bottlenoselabs.Dna.Framework; static class First { static bool Has(Entity entity) { return entity.Has<Game.Testing>(); } }";

        var access = Read(CreateCompilation("Snippet", first, Types, CreateSystem("world.Get<Speed>().Value = 1;", string.Empty)));

        Assert.Equal("Write<Speed>()", access);
    }

    [Fact]
    public void GivenAnotherRun_WhenTheSystemIsAdded_ThenTheOneOfTheInterfaceIsFollowed()
    {
        var access = Read("", "void ISystem.Run(World world) { world.Get<Speed>().Value = 1; }");

        Assert.Equal("Write<Speed>()", access);
    }

    [Fact]
    public void GivenASystemOfAnotherProject_WhenItIsAdded_ThenItRunsAlone()
    {
        var engine = CreateCompilation("Some.Engine", CreateSystem("var speed = world.Get<Speed>();", string.Empty), Types);
        const string game = "using bottlenoselabs.Dna.Framework; static class Program { static void Add(World world, EntityQuery query) { world.AddSystem(new Game.Testing(query)); } }";

        var access = Read(CreateCompilation("Snippet", game).AddReferences(engine.ToMetadataReference()));

        Assert.Equal(Alone, access);
    }

    [Fact]
    public void GivenAParallelSystem_WhenItUsesABatch_ThenWhatItReadsAndWritesIsFound()
    {
        const string system = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Testing : IParallelSystem
            {
                public void Run(in EntityBatch batch)
                {
                    var wind = batch.GetSingleton<Wind>().Value;
                    var sizes = batch.Read<Size>();
                    var speeds = batch.Write<Speed>();
                    foreach (var row in batch)
                    {
                        speeds.Get(row).Value = sizes[row].Value * wind;
                    }
                }

                public static void Add(World world, EntityQuery query)
                {
                    world.AddSystem(default(Testing), query);
                }
            }
            """;

        var access = Read(CreateCompilation("Snippet", Types, system));

        Assert.Equal("Read<Size>() Read<Wind>() Write<Speed>()", access);
    }

    private static string Read(string run, string members = "")
    {
        return Read(CreateCompilation("Snippet", Types, CreateSystem(run, members)));
    }

    private static string Read(
        string run,
        string members,
        MetadataReference reference)
    {
        return Read(CreateCompilation("Snippet", Types, CreateSystem(run, members)).AddReferences(reference));
    }

    private static string ReadWithEngine(string run)
    {
        const string engine = """
            using System.Collections.Generic;
            using bottlenoselabs.Dna.Framework;

            namespace Engine;

            public struct Gust
            {
                public int Count;

                public Entity Leader { get; set; }

                public readonly float Strength => 1;

                public readonly float this[Entity entity] => 1;

                public static Gust operator +(Gust gust, Entity entity)
                {
                    return gust;
                }

                public static explicit operator Gust(Entity entity)
                {
                    return default;
                }

                public readonly void Measure(int count)
                {
                }
            }

            [UsesOnlyArguments]
            public struct Calm
            {
                private static readonly float[] Kept = new float[1];

                public readonly ArrayBounded<int> Numbers => default;

                public readonly float GetWind()
                {
                    return 1;
                }

                public readonly ref float First()
                {
                    return ref Kept[0];
                }

                public readonly void Measure(int count)
                {
                }
            }

            public readonly struct ByGust : IComparer<Entity>
            {
                public int Compare(Entity left, Entity right)
                {
                    return 0;
                }
            }

            [UsesOnlyArguments]
            public readonly struct ByCalm : IComparer<Entity>
            {
                public int Compare(Entity left, Entity right)
                {
                    return 0;
                }
            }
            """;
        var reference = GetImage(CreateCompilation("System.Engine", engine));
        var members = run.Contains("_entities", StringComparison.Ordinal) ? "private ArrayBounded<Entity> _entities;" : string.Empty;

        return Read(run, members, reference);
    }

    private static string Read(CSharpCompilation compilation)
    {
        var driver = CSharpGeneratorDriver.Create([new ArrayFixedGenerator().AsSourceGenerator(), new EntityTypeGenerator().AsSourceGenerator()], [], new CSharpParseOptions(LanguageVersion.Preview))
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, TestContext.Current.CancellationToken);
        Assert.Empty(diagnostics);
        Assert.DoesNotContain(output.GetDiagnostics(TestContext.Current.CancellationToken), static x => x.Severity == DiagnosticSeverity.Error);
        var source = driver.GetRunResult().GeneratedTrees.Single(static x => x.FilePath.EndsWith("EntityTypes.g.cs", StringComparison.Ordinal)).ToString();
        var lines = source.Split('\n')
            .Select(static x => x.Trim())
            .Where(static x => x.StartsWith("access.", StringComparison.Ordinal))
            .Select(static x => x["access.".Length..].TrimEnd(';').Replace("global::Game.", string.Empty, StringComparison.Ordinal));
        return string.Join(" ", lines);
    }

    private static string CreateSystem(string run, string members)
    {
        return $$"""
            using System;
            using System.Collections.Generic;
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            [NotState]
            public struct Testing : ISystem
            {
                private static readonly Vector2 Up = new(0, 1);
                private readonly EntityQuery _query;

                public Testing(EntityQuery query)
                {
                    _query = query;
                }

                public void Run(World world)
                {
                    {{run}}
                }

                public void Destroy()
                {
                }

                public static void Add(World world, EntityQuery query)
                {
                    world.AddSystem(new Testing(query));
                }

                {{members}}
            }
            """;
    }

    private static PortableExecutableReference GetImage(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.Success);
        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static CSharpCompilation CreateCompilation(string assemblyName, params string[] files)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = files.Select((file, i) => CSharpSyntaxTree.ParseText(file, parseOptions, $"/project/File{i}.cs", cancellationToken: TestContext.Current.CancellationToken));
        return CSharpCompilation.Create(
            assemblyName,
            trees,
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true));
    }
}
