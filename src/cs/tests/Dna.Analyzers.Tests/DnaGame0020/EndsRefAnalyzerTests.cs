// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using bottlenoselabs.Dna.Analyzers.DnaGame0020;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0020;

public sealed class EndsRefAnalyzerTests
{
    private const string Types = """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using bottlenoselabs.Dna.Framework;

        struct Weapon { public int Ammo; }
        struct Enemy { public int Health; public Weapon Weapon; public ArrayDynamic<int> Loot; public Entity Prey; }
        struct Dead { }
        struct Follows { }
        struct Level { public ArrayDynamic<Enemy> Enemies; public ArrayDynamic<Enemy> EnemiesSeen; public int Step; }
        [System.Runtime.CompilerServices.InlineArray(4)] struct Pockets { private Weapon _first; }
        struct Backpack { public ArrayBoundedInline<Weapon, Pockets> Weapons; public StringInline Name; }
        struct Idle : ISystem { public void Run(World world) { } public void Destroy() { } }
        ref struct Near { public Span<Enemy> Enemies; public ref Enemy Boss; public int Count; }

        """;

    private const string Helpers = """
        static ref Enemy Find(in ArrayDynamic<Enemy> enemies, int health) { foreach (ref var enemy in enemies) { if (enemy.Health == health) { return ref enemy; } } return ref enemies[0]; }
        static int RemoveFirst(ArrayDynamic<Enemy> enemies) { enemies.RemoveAt(0); return enemies.Count; }
        static void Hit(ref Enemy enemy, int damage) { enemy.Health -= damage; }
        static void HitValue(Enemy enemy, int damage) { enemy.Health -= damage; }
        static void HitAll(Span<Enemy> enemies, int damage) { enemies[0].Health -= damage; }
        static void Kill(ArrayDynamic<Enemy> enemies, ref Enemy enemy) { enemies.RemoveAt(0); enemy.Health = 0; }
        static void Clear(ref Level level) { level.Enemies.Clear(); }
        static Entity Spawn(World world, int health) { return world.CreateEntity().Set(new Enemy { Health = health }); }
        static int SpawnOne(World world) { _ = world.CreateEntity(); return 1; }

        """;

    [Theory]
    [InlineData("ArrayDynamic<int>", "ref var item = ref items[0]; END; item = 1;", "Insert(0, 1)|RemoveAt(0)|RemoveAtSwapBack(0)|Clear()|Destroy()")]
    [InlineData("ArrayBounded<int>", "ref var item = ref items[0]; END; item = 1;", "Insert(0, 1)|RemoveAt(0)|Clear()|Destroy()")]
    [InlineData("ArrayFrozen<int>", "ref var item = ref items[0]; END; item = 1;", "Destroy()")]
    [InlineData("ref ArrayBoundedInline<Weapon, Pockets>", "ref var item = ref items[0]; END; item.Ammo = 1;", "RemoveAt(0)|Clear()")]
    [InlineData("ref QueueBoundedInline<Weapon, Pockets>", "ref var item = ref items[0]; END; item.Ammo = 1;", "Dequeue()|Clear()")]
    [InlineData("HashMapBounded<HashKey<int>, int>", "ref var item = ref items.GetValueRefOrNullRef(new(1)); END; item = 1;", "Remove(new(1))|Clear()|Destroy()")]
    [InlineData("HashMapBounded<HashKey<int>, int>", "foreach (var item in items) { END; }", "Remove(new(1))|Clear()|Destroy()")]
    [InlineData("ObjectPoolBounded<int>", "ref var item = ref items.Get(default); END; item = 1;", "Clear()|Destroy()")]
    [InlineData("StringBounded", "var text = items.AsUtf8(); END; _ = text[0];", "Insert(0, default)|Remove(0, 1)|Clear()|Destroy()")]
    [InlineData("StringBuilder", "var text = items.AsUtf8(); END; _ = text[0];", "Destroy()")]
    [InlineData("StringBounded", "StringSpan text = items; END; _ = text.AsUtf8()[0];", "Insert(0, default)|Remove(0, 1)|Clear()|Destroy()")]
    [InlineData("StringBuilder", "StringSpan text = items; END; _ = text.AsUtf8()[0];", "Destroy()")]
    [InlineData("MemoryStack", "ref var item = ref items.CreateArrayBounded<int>(4)[0]; END; item = 1;", "Destroy()")]
    [InlineData("MemoryStack", "ref var item = ref items.CreateHashMapBounded<HashKey<int>, int>(4).GetValueRefOrNullRef(new(1)); END; item = 1;", "Destroy()")]
    [InlineData("GpuHeap", "var bytes = items.GetSpan<int>(0, 8); END; bytes[0] = 1;", "Destroy()")]
    [InlineData("GpuShader", "var bytes = items.Bytes; END; _ = bytes[0];", "Destroy()")]
    [InlineData("Entity", "ref var enemy = ref items.Get<Enemy>(); END; enemy.Health = 1;", "Set(default(Weapon))|Add<Dead>()|Add<Follows>(items)|Remove<Dead>()|Destroy()")]
    [InlineData("World", "foreach (var table in items.Query<Enemy>()) { ref var enemy = ref table.GetSpan<Enemy>()[0]; END; enemy.Health = 1; }", "CreateEntity()|CreateEntity(default)|Run(default(Idle))|Progress()|Destroy()")]
    [InlineData("World", "ref var level = ref items.Get<Level>(); END; level.Step = 1;", "Destroy()")]
    [InlineData("AppFrame", "var events = items.InputEvents; END; _ = events[0].Key;", "End()")]
    public async Task GivenARefFromEachTypeOfDna_WhenAFunctionThatEndsItIsCalled_ThenTheWarningNamesTheFunction(
        string type,
        string code,
        string endings)
    {
        var calls = endings.Split('|');
        var functions = calls.Select((x, i) => $"static void F{i}({type} items) {{ {code.Replace("END", "items." + x, StringComparison.Ordinal)} }}\n");

        var diagnostics = await RunAsync(string.Concat(functions));

        Assert.All(diagnostics, x => Assert.Equal("DnaGame0020", x.Id));
        Assert.Equal(calls.Select(x => x.Split('(', '<')[0]), diagnostics.Select(x => x.GetMessage(null).Split('\'')[1]));
    }

    [Theory]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var items = a.AsSpan(); a.Clear(); items[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var some = a.AsSpan()[..2]; a.Clear(); some[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref readonly var first = ref a[0]; a.Clear(); _ = first.Health; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var weapon = ref a[0].Weapon; a.Clear(); weapon.Ammo = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; a.Clear(); first.Loot.Destroy(); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { foreach (ref var enemy in a) { a.RemoveAt(0); } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { foreach (ref var enemy in a.AsSpan()) { a.RemoveAt(0); } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; for (var i = 0; i < 3; i++) { first.Health--; a.RemoveAt(i); } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; do { a.RemoveAt(0); } while (first.Health > 0); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isOver) { ref var first = ref a[0]; if (isOver) { a.Clear(); } first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, int kind) { ref var first = ref a[0]; switch (kind) { case 0: a.Clear(); break; default: break; } first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { a[0].Health = RemoveFirst(a); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { a[0].Health += RemoveFirst(a); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { (a[0].Health, _) = (RemoveFirst(a), 0); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { a.AsSpan()[RemoveFirst(a)].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { _ = a.AsSpan()[RemoveFirst(a)..]; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { Hit(ref a[0], RemoveFirst(a)); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var found = ref Find(in a, 1); a.Clear(); found.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { Kill(a, ref a[1]); }")]
    [InlineData("struct Foe { public int Health; public void Leave(ArrayDynamic<Foe> all) { all.RemoveAt(0); Health = 0; } } static void F(ArrayDynamic<Foe> a) { a[0].Leave(a); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var same = a; ref var first = ref a[0]; same.Clear(); first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var near = new Near { Enemies = a.AsSpan() }; a.Clear(); near.Enemies[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { scoped var near = new Near { Count = 1 }; near.Boss = ref a[0]; a.Clear(); near.Boss.Health = 1; }")]
    [InlineData("static ArrayDynamic<Enemy> s_enemies; static void F() { ref var first = ref s_enemies[0]; s_enemies.Clear(); first.Health = 1; }")]
    [InlineData("static void F() { var a = Memory.LocalStack.CreateArrayBounded<Enemy>(4); ref var first = ref a[0]; a.Destroy(); first.Health = 1; }")]
    [InlineData("static void F() { var a = Memory.LocalStack.CreateArrayBounded<Enemy>(4); ref var first = ref a[0]; Memory.LocalStack.Destroy(); first.Health = 1; }")]
    [InlineData("static void F(MemoryStack stack) { var a = stack.CreateArrayBounded<Enemy>(4); ref var first = ref a[0]; stack.Clear(); first.Health = 1; }")]
    [InlineData("static ArrayBounded<int> Make(MemoryStack stack) { Fill(stack, out var made); return made; } static void Fill(MemoryStack stack, out ArrayBounded<int> made) { made = stack.CreateArrayBounded<int>(4); } static void F(MemoryStack stack) { ref var first = ref Make(stack).AsSpan()[0]; stack.Destroy(); first = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { _ = a[0].Loot.Add(RemoveFirst(a)); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { HitAll(a.AsSpan(), RemoveFirst(a)); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b, bool isBoss) { ref var enemy = ref isBoss ? ref b[0] : ref a[0]; a.Clear(); enemy.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isBoss) { ref var health = ref isBoss ? ref a[0].Health : ref a[1].Weapon.Ammo; a.Clear(); health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b) { scoped var near = new Near { Count = 1 }; near.Boss = ref a[0]; near.Enemies = b.AsSpan(); a.Clear(); near.Boss.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var enemies = new Span<Enemy>(ref a[0]); a.Clear(); enemies[0].Health = 1; }")]
    [InlineData("static void F(ref Level level) { ref var enemy = ref level.Enemies[0]; var copy = level; copy.Enemies.Clear(); enemy.Health = 1; }")]
    [InlineData("static void F(ref Level level) { var copy = level; ref var enemy = ref copy.Enemies[0]; level.Enemies.Clear(); enemy.Health = 1; }")]
    [InlineData("static void ClearCopy(Level level) { level.Enemies.Clear(); } static void F(ref Level level) { ref var enemy = ref level.Enemies[0]; var copy = level; ClearCopy(copy); enemy.Health = 1; }")]
    [InlineData("static void Fight(ref Level level) { ref var enemy = ref level.Enemies[0]; Clear(ref level); enemy.Health = 1; } static void F(ref Level level) { Fight(ref level); }")]
    [InlineData("struct Wave(ArrayDynamic<Enemy> enemies) { void Clear() { enemies.Clear(); } void F() { ref var first = ref enemies[0]; Clear(); first.Health = 1; } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isHit) { Hit(ref a[0], isHit ? RemoveFirst(a) : 0); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isHit) { HitAll(a.AsSpan(), isHit ? RemoveFirst(a) : 0); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var loot = ref a.AsSpan()[0].Loot[0]; a[0].Loot.Clear(); loot = 1; }")]
    [InlineData("static void F(ref QueueBoundedInline<Weapon, Pockets> q) { q.AsSpans(out var first, out _); _ = q.Dequeue(); first[0].Ammo = 1; }")]
    [InlineData("static void Split(Span<Enemy> all, out Span<Enemy> half) { half = all[1..]; } static void F(ArrayDynamic<Enemy> a) { Split(a.AsSpan(), out var half); a.Clear(); half[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Backpack> a) { ref var name = ref a[0].Name; a.Clear(); _ = name.Length; }")]
    [InlineData("static void Show(StringSpan text, int number) { } static int Empty(StringBounded text) { text.Clear(); return 0; } static void F(StringBounded text) { Show(text, Empty(text)); }")]
    [InlineData("ref struct Options { public StringSpan Hint { get; init; } } static void Show(in Options options) { } static void F(StringBounded text) { var options = new Options { Hint = text }; text.Clear(); Show(options); }")]
    [InlineData("static void F(Entity e) { ref var bag = ref e.Get<Backpack>(); ref var weapon = ref bag.Weapons[0]; bag.Weapons.RemoveAt(0); weapon.Ammo = 1; }")]
    [InlineData("static void F(World world) { ref var level = ref world.Get<Level>(); ref var enemy = ref level.Enemies[0]; Clear(ref level); enemy.Health = 1; }")]
    [InlineData("static ref Level GetLevel(World world) { return ref world.Get<Level>(); } static void F(World world) { ref var enemy = ref GetLevel(world).Enemies[0]; world.Get<Level>().Enemies.Clear(); enemy.Health = 1; }")]
    [InlineData("struct Squad { public ArrayDynamic<int> All { get; set; } } static void F(ref Squad squad) { ref var first = ref squad.All[0]; squad.All.Clear(); first = 1; }")]
    [InlineData("struct Campaign { public Level Level; } static void F(ref Campaign campaign) { ref var enemy = ref campaign.Level.Enemies[0]; var copy = campaign; copy.Level.Enemies.Clear(); enemy.Health = 1; }")]
    [InlineData("extension(ref ArrayBoundedInline<Weapon, Pockets> weapons) { void Empty() { weapons.Clear(); } } static void F(ref ArrayBoundedInline<Weapon, Pockets> weapons) { ref var first = ref weapons[0]; weapons.Empty(); first.Ammo = 1; }")]
    public async Task GivenARefIntoAnArrayThatIsUsedAfterItsItemEnded_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string code)
    {
        var diagnostics = await RunAsync(Helpers + code);

        Assert.Equal("DnaGame0020", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task GivenARefThatIsUsedLateInTopLevelStatements_WhenTheCodeIsAnalyzed_ThenItHasAWarning()
    {
        const string code = """
            using bottlenoselabs.Dna.Framework;

            var items = ArrayDynamic.Create<int>(Memory.Allocator);
            ref var first = ref items[0];
            items.Clear();
            first = 1;
            """;

        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), code, OutputKind.ConsoleApplication);

        Assert.Equal("DnaGame0020", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("static void F(World world, Entity e) { ref var enemy = ref e.Get<Enemy>(); _ = Spawn(world, 1); enemy.Health = 1; }")]
    [InlineData("static void F(World world, Entity e) { e.Get<Enemy>().Prey = Spawn(world, 1); }")]
    [InlineData("static void F(World world, Entity e) { _ = e.Get<Level>().Enemies.Add(new Enemy { Prey = Spawn(world, 1) }); }")]
    [InlineData("static void F(Entity e) { var name = e.Get<Backpack>().Name.AsUtf8(); _ = e.Add<Dead>(); _ = name[0]; }")]
    [InlineData("static void F(Entity e) { ref var weapon = ref e.Get<Backpack>().Weapons[0]; _ = e.Add<Dead>(); weapon.Ammo = 1; }")]
    [InlineData("static void F(EntityQuery query) { foreach (var table in query) { foreach (var entity in table.GetEntities()) { _ = entity.Add<Dead>(); } } }")]
    [InlineData("static void F(Entity e) { ref var weapon = ref e.Get<Pockets>()[0]; _ = e.Add<Dead>(); weapon.Ammo = 1; }")]
    [InlineData("static void F(EntityBatch batch, Entity e) { foreach (var row in batch) { ref var enemy = ref batch.Write<Enemy>().Get(row); e.Destroy(); enemy.Health = 1; } }")]
    public async Task GivenARefIntoAnEntityThatIsUsedAfterEntitiesChanged_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string code)
    {
        var diagnostics = await RunAsync(Helpers + code);

        Assert.Equal("DnaGame0020", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; first.Health = 1; a.Clear(); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; a.RemoveAt(1); first = ref a[0]; first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var first = a[0]; a.Clear(); first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; _ = a.Add(default); first.Health = 1; }")]
    [InlineData("static void F(ArrayBounded<int> a, HashMapBounded<HashKey<int>, int> m, ref QueueBoundedInline<Weapon, Pockets> q, ObjectPoolBounded<int> p, StringBounded s) { ref var first = ref a[0]; ref var value = ref m.GetValueRefOrNullRef(new(1)); ref var next = ref q[0]; ref var item = ref p.Get(default); var text = s.AsUtf8(); _ = a.Add(1); _ = m.Add(new(1), 1); _ = m.Set(new(1), 1); _ = q.Enqueue(default); _ = p.Add(1); _ = s.Append(\"a\"u8); _ = first + value + next.Ammo + item + text[0]; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b) { ref var first = ref a[0]; b.Clear(); first.Health = 1; }")]
    [InlineData("static void Take(ArrayDynamic<int> loot, ArrayDynamic<int> other) { ref var first = ref loot[0]; other.Clear(); first = 1; } static void F(ArrayDynamic<Enemy> a) { Take(a[0].Loot, a[1].Loot); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isOver) { ref var first = ref a[0]; if (isOver) { a.Clear(); } else { first.Health = 1; } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isOver) { ref var first = ref a[0]; if (isOver) { a.Clear(); return; } first.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { for (var i = a.Count - 1; i >= 0; i--) { ref var enemy = ref a[i]; if (enemy.Health <= 0) { a.RemoveAtSwapBack(i); } } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { foreach (ref var enemy in a) { if (enemy.Health <= 0) { a.RemoveAt(0); break; } } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var items = a.AsSpan(); a.Clear(); _ = items.Length; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { HitValue(a[0], RemoveFirst(a)); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var loot = ref a[0].Loot[0]; a.Clear(); loot = 1; }")]
    [InlineData("static void F(ref Level level) { ref var seen = ref level.EnemiesSeen[0]; Clear(ref level); seen.Health = 1; level.Step = 1; }")]
    [InlineData("static void F(ref Backpack bag) { var copy = bag.Weapons; ref var weapon = ref copy[0]; bag.Weapons.RemoveAt(0); weapon.Ammo = 1; }")]
    [InlineData("static void F(World world, Entity e) { var prey = Spawn(world, 1); e.Get<Enemy>().Prey = prey; }")]
    [InlineData("static void F(World world, Entity e) { ref var level = ref world.Get<Level>(); ref var enemy = ref level.Enemies[0]; e.Destroy(); enemy.Health = 1; level.Step = 1; }")]
    [InlineData("static void F(Entity e) { ref var loot = ref e.Get<Enemy>().Loot[0]; _ = e.Add<Dead>(); loot = 1; }")]
    [InlineData("static void F(Entity e) { var name = e.Get<Backpack>().Name; _ = e.Add<Dead>(); _ = name.AsUtf8()[0]; }")]
    [InlineData("static void F(ObjectPoolBounded<Enemy> pool) { foreach (var entry in pool) { if (entry.Value.Health <= 0) { _ = pool.Remove(entry.Id); } } }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var first = ref a[0]; for (var i = 0; i < 3; i++) { first = ref a[i]; F(a); a.RemoveAt(0); } }")]
    [InlineData("static void F() { var a = Memory.LocalStack.CreateArrayBounded<Enemy>(4); var b = Memory.LocalStack.CreateArrayBounded<Enemy>(4); ref var first = ref a[0]; b.Destroy(); first.Health = 1; }")]
    [InlineData("static ArrayBounded<Enemy> Make() { return Memory.LocalStack.CreateArrayBounded<Enemy>(4); } static void F() { var a = Make(); var b = Make(); ref var first = ref a[0]; b.Destroy(); first.Health = 1; }")]
    [InlineData("static void F(int depth) { var a = Memory.LocalStack.CreateArrayBounded<Enemy>(4); ref var first = ref a[0]; if (depth > 0) { F(depth - 1); } first.Health = 1; a.Destroy(); }")]
    [InlineData("static void F(int depth) { var a = ArrayDynamic.Create<Enemy>(Memory.Allocator); ref var first = ref a[0]; if (depth > 0) { F(depth - 1); } first.Health = 1; a.Destroy(); }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b) { ref var enemy = ref a[0]; enemy.Health = 1; enemy = ref b[0]; a.Clear(); enemy.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b) { ref var enemy = ref a[0]; b.Clear(); enemy.Health = 1; enemy = ref b[0]; enemy.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { ref var enemy = ref a[0]; enemy.Health = 1; enemy = ref a[RemoveFirst(a)]; enemy.Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, ArrayDynamic<Enemy> b) { var some = a.AsSpan().Slice(b[0].Health); b.Clear(); some[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<HashKey<int>> a, HashMapBounded<HashKey<int>, int> counts) { ref var count = ref counts.GetValueRefOrNullRef(a[0]); a.Clear(); count++; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var near = new Near { Count = a[0].Health }; a.Clear(); _ = near.Count; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { Span<Enemy> copies = stackalloc Enemy[4]; copies[0] = a[0]; a.Clear(); copies[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { var enemies = a.AsSpan(); a.Clear(); _ = enemies.IsEmpty; }")]
    [InlineData("static void F(ref QueueBoundedInline<Weapon, Pockets> q) { q.AsSpans(out var first, out var second); _ = q.Dequeue(); q.AsSpans(out first, out second); first[0] = second[0]; }")]
    [InlineData("static void Take(ArrayDynamic<Enemy> a, out Span<Enemy> some, int count) { some = default; } static void F(ArrayDynamic<Enemy> a) { Take(a, out var some, RemoveFirst(a)); some[0].Health = 1; }")]
    [InlineData("static void F(ArrayDynamic<Enemy> a, bool isOver) { _ = a[0].Health + (isOver ? RemoveFirst(a) : 0); }")]
    [InlineData("static ReadOnlySpan<byte> GetName(in Enemy enemy) { return enemy.Health > 10 ? \"boss\"u8 : \"minion\"u8; } static void F(ArrayDynamic<Enemy> a) { var name = GetName(in a[0]); a.Clear(); _ = name[0]; }")]
    [InlineData("static void F(Entity e) { var bag = e.Get<Backpack>(); ref var weapon = ref bag.Weapons[0]; _ = e.Add<Dead>(); weapon.Ammo = 1; }")]
    [InlineData("static void F(World world, Entity e) { var loot = e.Get<Enemy>().Loot; _ = loot.Add(SpawnOne(world)); }")]
    [InlineData("static void F(World world, Entity e) { var enemy = e.Get<Enemy>(); _ = enemy.Loot.Add(SpawnOne(world)); }")]
    [InlineData("static void F(World world, Entity e) { var enemies = e.Get<Level>().Enemies; _ = enemies.Add(new Enemy { Prey = Spawn(world, 1) }); }")]
    [InlineData("struct Squad { public ArrayDynamic<int> All { get; set; } } static void F(World world, Entity e) { _ = e.Get<Squad>().All.Add(SpawnOne(world)); }")]
    [InlineData("static ArrayDynamic<int> GetLoot(Entity e) { return e.Get<Enemy>().Loot; } static void F(World world, Entity e) { _ = GetLoot(e).Add(SpawnOne(world)); }")]
    [InlineData("struct Party { public ArrayDynamic<Entity> Members; } static void F(World world, Entity e) { var members = e.Get<Party>().Members; _ = members.Add(world.CreateEntity().Set(new Enemy { Health = 1 })); }")]
    [InlineData("static void F(EntityTable table, Entity e) { ref readonly var level = ref table.GetSingleton<Level>(); e.Destroy(); _ = level.Step; }")]
    [InlineData("static void F(EntityBatch batch, Entity e) { ref readonly var level = ref batch.GetSingleton<Level>(); e.Destroy(); _ = level.Step; }")]
    [InlineData("struct Crate { public int Size { get; set; } } static void Fill(ArrayDynamic<Crate> crates, in int size) { crates.Clear(); _ = crates.Add(new Crate { Size = size }); } static void F(ArrayDynamic<Crate> a) { Fill(a, a[0].Size); }")]
    [InlineData("static ArrayDynamic<Enemy> Copy(ArrayDynamic<Enemy> a) { var copy = ArrayDynamic.Create<Enemy>(Memory.Allocator); _ = copy.Add(a[0]); return copy; } static void F(ArrayDynamic<Enemy> a) { var copy = Copy(a); ref var first = ref copy[0]; a.Clear(); first.Health = 1; }")]
    [InlineData("struct Wave(ArrayDynamic<Enemy> enemies, ArrayDynamic<Enemy> bosses) { void F() { ref var boss = ref bosses[0]; enemies.Clear(); boss.Health = 1; } }")]
    [InlineData("struct Bag { unsafe int* _state; ref int State { get { unsafe { return ref *_state; } } } [EndsRef] void Clear() { State = 0; } void F() { ref var state = ref State; Clear(); state = 1; } }")]
    public async Task GivenNoRefThatIsUsedAfterItsItemEnded_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await RunAsync(Helpers + code);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("class C { int _a; C() : this(1) { } C(int a) { _a = a; } ~C() { _a = 0; } }")]
    [InlineData("class C { int A { get; set; } int this[int i] => i; public static C operator +(C a, C b) => a; event Action E { add { } remove { } } }")]
    [InlineData("class C { static int F(ArrayDynamic<int> a) { Func<int, int> f = x => x + a[0]; return G(1); int G(int x) => f(x) + a.Count; } }")]
    [InlineData("class C { static System.Collections.Generic.IEnumerable<int> F() { try { yield return 1; } finally { GC.Collect(); } } static async System.Threading.Tasks.Task G() { await System.Threading.Tasks.Task.Yield(); } }")]
    [InlineData("abstract class C { protected abstract void F(ArrayDynamic<int> a); static extern void G(); void H(object o) { var x = o switch { int i when i > 0 => i, string { Length: > 1 } s => s.Length, _ => 0 }; again: if (x-- > 0) { goto again; } } }")]
    [InlineData("static class C { static ref int Next(ref int a) { return ref Next(ref a); } static ref int One(in ArrayDynamic<int> a) { return ref Two(in a); } static ref int Two(in ArrayDynamic<int> a) { return ref One(in a); } }")]
    [InlineData("struct Node { public ArrayDynamic<Node> Children; static ref Node GetLast(ref Node node) { return ref node.Children.Count == 0 ? ref node : ref GetLast(ref node.Children[0]); } static void Clear(ref Node node, Entity e) { foreach (ref var child in node.Children) { Clear(ref child, e); } e.Destroy(); node.Children.Destroy(); } static void Cut(ref Node root, Entity e) { ref var node = ref root; while (node.Children.Count > 1) { node = ref node.Children[0]; } node.Children.Clear(); Clear(ref root, e); } }")]
    public async Task GivenCodeOfEveryKind_WhenTheCodeIsAnalyzed_ThenTheAnalyzerDoesNotFail(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Types + code);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task GivenPathsThatDoubleInEachFunction_WhenTheCodeIsAnalyzed_ThenTheAnalyzerEnds()
    {
        const string start = "struct Node { public ArrayDynamic<Node> Left; public ArrayDynamic<Node> Right; }\n";
        const string end = """
            static void Clear40(ref Node node) { node.Left.Clear(); }
            static ref Node Find40(ref Node node) { return ref node; }
            static void F(ref Node root, ArrayDynamic<int> a) { ref var found = ref Find0(ref root); a.Clear(); found.Left = default; }
            """;
        var functions = Enumerable.Range(0, 40).Select(static x => $$"""
            static void Clear{{x}}(ref Node node) { Clear{{x + 1}}(ref node.Left[0]); Clear{{x + 1}}(ref node.Right[0]); }
            static ref Node Find{{x}}(ref Node node) { return ref node.Left.Count > 0 ? ref Find{{x + 1}}(ref node.Left[0]) : ref Find{{x + 1}}(ref node.Right[0]); }

            """);

        var diagnostics = await RunAsync(start + string.Concat(functions) + end);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("struct World { public ArrayDynamic<Enemy> Enemies; [UnscopedRef] public ref Enemy GetFirst() { return ref Enemies[0]; } } static void F(ref World world) { ref var first = ref world.GetFirst(); world.Enemies.Clear(); first.Health = 1; }")]
    [InlineData("interface ISystem { void Run(Entity e); } struct Hunt : ISystem { public void Run(Entity e) { ref var enemy = ref e.Get<Enemy>(); e.Destroy(); enemy.Health = 1; } }")]
    public async Task GivenAGamesOwnTypeWithADnaName_WhenTheCodeIsAnalyzed_ThenItIsLikeAnyOther(string code)
    {
        var diagnostics = await RunAsync(code);

        Assert.Equal("DnaGame0020", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task GivenSystemsThatChangeEntities_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning()
    {
        const string code = """
            struct Hunt : ISystem
            {
                public void Run(World world)
                {
                    foreach (var table in world.Query<Enemy>())
                    {
                        foreach (var entity in table.GetEntities())
                        {
                            ref var enemy = ref entity.Get<Enemy>();
                            entity.Destroy();
                            enemy.Health = 1;
                        }
                    }
                }

                public void Destroy() { }
            }

            struct Eat : IParallelSystem
            {
                public void Run(in EntityBatch batch)
                {
                    var enemies = batch.Write<Enemy>();
                    foreach (var row in batch)
                    {
                        ref var enemy = ref enemies.Get(row);
                        _ = batch.GetEntities()[row].Add<Dead>();
                        enemy.Health = 1;
                    }
                }

                public void Destroy() { }
            }
            """;

        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Types + code);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("static class Helpers { public static void Chase(Entity e, int depth) { ref var enemy = ref e.Get<Enemy>(); e.Destroy(); if (depth > 0) { Chase(enemy.Prey, depth - 1); } } }", 0)]
    [InlineData("static class Helpers { public static void Chase(Entity e, int depth) { ref var enemy = ref e.Get<Enemy>(); e.Destroy(); enemy.Health = depth; } static void F(Entity e) { Chase(e, 1); } }", 1)]
    [InlineData("static class Helpers { public static void Chase(Entity e, int depth) { ref var enemy = ref e.Get<Enemy>(); e.Destroy(); enemy.Health = depth; } static void F(World world) { default(Hunt).Run(world); } }", 1)]
    [InlineData("public static class Helpers { public static void Chase([EndsRef] Entity e, int depth) { ref var enemy = ref e.Get<Enemy>(); e.Destroy(); enemy.Health = depth; } }", 1)]
    public async Task GivenAHelperOfASystem_WhenTheCodeIsAnalyzed_ThenItHasAWarningIfItCanAlsoRunOutside(
        string helpers,
        int expected)
    {
        const string system = "struct Hunt : ISystem { public void Run(World world) { Helpers.Chase(world.Get<Enemy>().Prey, 1); } public void Destroy() { } }\n";

        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Types + system + helpers);

        Assert.Equal(expected, diagnostics.Count(static x => x.Id == "DnaGame0020"));
    }

    [Fact]
    public async Task GivenARefIntoAnArrayThatASystemClears_WhenTheCodeIsAnalyzed_ThenItHasAWarning()
    {
        const string code = """
            struct Hunt : ISystem
            {
                public void Run(World world)
                {
                    ref var level = ref world.Get<Level>();
                    ref var enemy = ref level.Enemies[0];
                    level.Enemies.Clear();
                    enemy.Health = 1;
                }

                public void Destroy() { }
            }
            """;

        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Types + code);

        Assert.Equal("DnaGame0020", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("public static void F(ArrayDynamic<int> items) { items.Clear(); }", "C.F(ArrayDynamic<int>)", "items", "items")]
    [InlineData("public static void F(this ArrayDynamic<int> items) { items.Clear(); }", "C.F(ArrayDynamic<int>)", "items", "items")]
    [InlineData("public static void F(Entity entity) { G(entity); } static void G(Entity entity) { entity.Destroy(); }", "C.F(Entity)", "all entities", "entity")]
    [InlineData("public static void F() { s_world.Progress(); } static World s_world;", "C.F()", "all entities", "F")]
    [InlineData("public struct Bag { public ArrayDynamic<int> Items; public void Clear() { Items.Clear(); } }", "C.Bag.Clear()", "this.Items", "Clear")]
    [InlineData("public struct Bag { ArrayDynamic<int> _items; [UnscopedRef] public ref int First => ref _items[0]; public void Clear() { _items.Clear(); } }", "C.Bag.Clear()", "this._items", "Clear")]
    [InlineData("public struct Bag { ArrayDynamic<int> _items; [UnscopedRef] public Span<int> GetItems() { return _items.AsSpan(); } public void Clear() { _items.Clear(); } }", "C.Bag.Clear()", "this._items", "Clear")]
    [InlineData("public struct Waves { public ArrayDynamic<int> Sizes; public ArrayDynamic<int> Delays; } public static void F(ref Waves waves) { waves.Sizes.Clear(); waves.Delays.Clear(); }", "C.F(ref C.Waves)", "waves.Sizes", "waves")]
    [InlineData("public struct Hunt : ISystem { public void Run(World world) { } public void Destroy() { } public static void F(ArrayDynamic<int> items) { items.Clear(); } }", "C.Hunt.F(ArrayDynamic<int>)", "items", "items")]
    [InlineData("public static void F([EndsRef] ArrayDynamic<int> sizes, ArrayDynamic<int> delays) { sizes.Clear(); delays.Clear(); }", "C.F(ArrayDynamic<int>, ArrayDynamic<int>)", "delays", "delays")]
    public async Task GivenAPublicFunctionThatEndsRefsAndHasNoMark_WhenTheCodeIsAnalyzed_ThenTheWarningSaysWhereToPutIt(
        string code,
        string function,
        string ended,
        string marked)
    {
        var diagnostics = await RunLibraryAsync(code);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("DnaGame0021", diagnostic.Id);
        Assert.Equal($"'{function}' ends refs into '{ended}', and other projects can call it: put [EndsRef] on '{marked}'", diagnostic.GetMessage(null));
    }

    [Theory]
    [InlineData("public static void F([EndsRef] ArrayDynamic<int> items) { items.Clear(); }")]
    [InlineData("[EndsRef] public static void F(this ArrayDynamic<int> items) { items.Clear(); }")]
    [InlineData("public static void F([EndsRef] Entity entity) { entity.Destroy(); }")]
    [InlineData("internal static void F(ArrayDynamic<int> items) { items.Clear(); }")]
    [InlineData("public static void F(ArrayDynamic<int> items) { _ = items.Add(1); }")]
    [InlineData("public static void F() { var items = Memory.LocalStack.CreateArrayBounded<int>(4); items.Destroy(); }")]
    [InlineData("public static bool TryMake(out ArrayDynamic<int> made) { made = ArrayDynamic.Create<int>(Memory.Allocator); made.Destroy(); return false; }")]
    [InlineData("public struct Hunt : ISystem { public void Run(World world) { _ = world.CreateEntity(); } public void Destroy() { } }")]
    [InlineData("public struct Bag { public ArrayDynamic<int> Items; [EndsRef] public void Clear() { Items.Clear(); } }")]
    [InlineData("public struct Bag { ArrayDynamic<int> _items; public readonly int GetFirst() { return _items[0]; } public void Clear() { _items.Clear(); } }")]
    [InlineData("public struct Spawner { public World World; [EndsRef] public void Spawn() { _ = World.CreateEntity(); } }")]
    [InlineData("public struct Bag { public ArrayDynamic<int> Items; public Bag(ArrayDynamic<int> items) { items.Clear(); Items = items; } }")]
    [InlineData("public struct Bag { public ArrayDynamic<int> Items; public int Count { get { return Items.Count; } set { Items.Clear(); } } }")]
    [InlineData("static World s_world; public struct Wave { [EndsRef] public void Start() { _ = s_world.CreateEntity(); } }")]
    public async Task GivenAFunctionThatNeedsNoMarkOrHasOne_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await RunLibraryAsync(code);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task GivenAPublicPluginThatChangesEntities_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning()
    {
        const string code = """
            static World s_world;

            public struct Tool : IPlugin
            {
                public static PluginStateType StateType => default;
                public static bool HasInput => false;
                public static Result Initialize() { return default; }
                public static void Shutdown() { }
                public static bool HandleEvent(in InputEvent inputEvent, bool isUsed) { return false; }
                public static void Update(ref StepClock clock) { }
                public static void Show(Plugin plugin, Plugin host, ref StepClock clock) { _ = s_world.CreateEntity(); }
                public static bool BeginWindow(StringSpan title) { return false; }
                public static void EndWindow() { }
                public static bool Command(StringSpan name, StringSpan parameters, out PluginArguments arguments) { arguments = default; return false; }
                public static void CommandReply(StringSpan utf8) { }
                public static void CommandError(StringSpan utf8) { }
                public static void RegisterEntityTypes(EntityRegistry registry) { }
            }
            """;

        var diagnostics = await RunLibraryAsync(code);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("public static void F([EndsRef] World world, in long health) { var entity = world.CreateEntity(); _ = entity.Set(health); }", "C.F(World, in long)", "health")]
    [InlineData("public static void F([EndsRef] World world, ref readonly long health) { _ = world.CreateEntity(); _ = health; }", "C.F(World, ref readonly long)", "health")]
    [InlineData("public static void F([EndsRef] World world, ReadOnlySpan<long> healths) { _ = world.CreateEntity(); _ = healths[0]; }", "C.F(World, ReadOnlySpan<long>)", "healths")]
    [InlineData("public static void F([EndsRef] World world, StringSpan name) { _ = world.CreateEntity(); _ = name.AsUtf8()[0]; }", "C.F(World, StringSpan)", "name")]
    public async Task GivenAFunctionThatReadsWhatItWasGivenAfterItEndedRefs_WhenTheCodeIsAnalyzed_ThenItHasAWarning(
        string code,
        string function,
        string read)
    {
        var diagnostics = await RunLibraryAsync(code);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("DnaGame0022", diagnostic.Id);
        Assert.Equal($"'{function}' reads '{read}' after it changed entities, and '{read}' can be part of one: copy it first", diagnostic.GetMessage(null));
    }

    [Theory]
    [InlineData("public static void F([EndsRef] World world, in long health) { var copy = health; _ = world.CreateEntity().Set(copy); }")]
    [InlineData("public static void F([EndsRef] World world, long health) { var entity = world.CreateEntity(); _ = entity.Set(health); }")]
    [InlineData("public static void F([EndsRef] World world, ref long count) { _ = world.CreateEntity(); count++; }")]
    [InlineData("public static void F([EndsRef] World world, out long count) { _ = world.CreateEntity(); count = 1; }")]
    [InlineData("public static void F([EndsRef] World world, Span<Entity> made) { made[0] = world.CreateEntity(); made[1] = world.CreateEntity(); }")]
    [InlineData("public struct Pair { public World World; public Entity First; public Entity Second; [EndsRef] public void F() { First = World.CreateEntity(); Second = World.CreateEntity(); } }")]
    [InlineData("static void F(World world, in long health) { _ = world.CreateEntity(); _ = health; }")]
    [InlineData("public static void F([EndsRef] ArrayDynamic<int> items, in long health) { items.Clear(); _ = health; }")]
    [InlineData("public struct Wave { public ArrayDynamic<long> Healths; } public static void F([EndsRef] World world, in Wave wave) { foreach (ref readonly var health in wave.Healths) { _ = world.CreateEntity().Set(health); } }")]
    public async Task GivenAFunctionThatMayUseWhatItWasGiven_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await RunLibraryAsync(code);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("static void F(ArrayDynamic<int> a) { ref var first = ref a[0]; Library.Empty(a); first = 1; }", 1)]
    [InlineData("static void F(ArrayDynamic<int> a) { ref var first = ref a[0]; a.EmptyToo(); first = 1; }", 1)]
    [InlineData("static void F(Bag bag) { ref var first = ref bag.Items[0]; bag.Clear(); first = 1; }", 1)]
    [InlineData("static void F(Entity e) { ref var enemy = ref e.Get<Enemy>(); Library.Refresh(); enemy.Health = 1; }", 1)]
    [InlineData("static void F(World world, Entity e) { ref var enemy = ref e.Get<Enemy>(); Library.Spawn(world); enemy.Health = 1; }", 1)]
    [InlineData("static void F(ArrayDynamic<int> a) { ref var first = ref Library.GetFirst(in a); a.Clear(); first = 1; }", 1)]
    [InlineData("static void F(ArrayDynamic<int> a, Bag bag) { ref var first = ref a[0]; Library.Refresh(); bag.Clear(); first = 1; }", 0)]
    [InlineData("static void F(Bag bag) { ref var items = ref bag.Items; bag.Clear(); _ = items.Count; }", 0)]
    [InlineData("static void F(ArrayDynamic<int> a) { ref var first = ref a[0]; Library.Count(a); first = 1; }", 0)]
    [InlineData("static void F(Entity e) { ref var enemy = ref e.Get<Enemy>(); default(Spawner).Spawn(); enemy.Health = 1; }", 1)]
    [InlineData("static void F(Entity e) { ref var enemy = ref e.Get<Enemy>(); default(Leader).Call(); enemy.Health = 1; }", 1)]
    [InlineData("static void F(World world, Entity e) { ref var enemy = ref e.Get<Enemy>(); world.SpawnToo(); enemy.Health = 1; }", 1)]
    [InlineData("static void F(World world, Entity e) { ref var enemy = ref e.Get<Enemy>(); world.SpawnInBlock(); enemy.Health = 1; }", 1)]
    [InlineData("static void F(World world) { ref var level = ref world.Get<Level>(); world.SpawnToo(); level.Step = 1; }", 0)]
    public async Task GivenFunctionsOfAnotherProject_WhenTheCodeIsAnalyzed_ThenTheirMarksSayWhichRefsTheyEnd(
        string code,
        int expected)
    {
        const string library = """
            public static class Library
            {
                public static void Empty<T>([EndsRef] ArrayDynamic<T> items) where T : unmanaged { items.Clear(); }
                [EndsRef] public static void EmptyToo(this ArrayDynamic<int> items) { items.Clear(); }
                public static void Spawn([EndsRef] World world) { _ = world.CreateEntity(); }
                [EndsRef] public static void SpawnToo(this World world) { _ = world.CreateEntity(); }
                [EndsRef] public static void Refresh() { }
                public static int Count(ArrayDynamic<int> items) { return items.Count; }
                public static ref int GetFirst(in ArrayDynamic<int> items) { return ref items[0]; }
                extension(World world) { [EndsRef] public void SpawnInBlock() { _ = world.CreateEntity(); } }
            }

            public struct Bag { public ArrayDynamic<int> Items; [EndsRef] public void Clear() { Items.Clear(); } }
            public struct Spawner { public World World; [EndsRef] public void Spawn() { _ = World.CreateEntity(); } }
            public struct Leader { public Entity Prey; [EndsRef] public void Call() { Prey.Destroy(); } }
            """;
        var reference = Compile(library);

        var diagnostics = await AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Wrap(code), reference: reference);

        Assert.Equal(expected, diagnostics.Length);
    }

    [Theory]
    [InlineData("static void F(ref Level level) { ref var enemy = ref level.Enemies[0]; level.Enemies.RemoveAt(0); enemy.Health = 1; }", "RemoveAt", "level.Enemies", "enemy")]
    [InlineData("static void F(ref Level level) { ref var enemy = ref level.Enemies[0]; Clear(ref level); enemy.Health = 1; }", "Clear", "level.Enemies", "enemy")]
    [InlineData("static void F(World world) { ref var enemy = ref world.Get<Level>().Enemies[0]; world.Get<Level>().Enemies.Clear(); enemy.Health = 1; }", "Clear", "world.Get<Level>().Enemies", "enemy")]
    [InlineData("static void F() { var a = Memory.LocalStack.CreateArrayBounded<Enemy>(4); foreach (ref var enemy in a) { a.Destroy(); } }", "Destroy", "a", "the foreach")]
    [InlineData("static void F(Entity e) { e.Get<Enemy>().Prey = e.Add<Dead>(); }", "Add", "all entities", "e.Get<Enemy>().Prey")]
    [InlineData("struct Bag { ArrayDynamic<int> _items; void Clear() { _items.Clear(); } void F() { ref var first = ref _items[0]; Clear(); first = 1; } }", "Clear", "this._items", "first")]
    [InlineData("[System.Runtime.CompilerServices.InlineArray(4)] struct Levels { private Level _first; } static void ClearFirst(ref Levels levels) { levels[0].Enemies.Clear(); } static void F(ref Levels levels) { ref var enemy = ref levels[0].Enemies[0]; ClearFirst(ref levels); enemy.Health = 1; }", "ClearFirst", "levels[].Enemies", "enemy")]
    [InlineData("static void ClearBoth(ref Level first, ref Level second) { first.EnemiesSeen.Clear(); second.Enemies.Clear(); } static void F(ArrayDynamic<Level> a) { ref var enemy = ref a[0].Enemies[0]; ClearBoth(ref a[0], ref a[1]); enemy.Health = 1; }", "ClearBoth", "a[1].Enemies", "enemy")]
    [InlineData("static void F(ArrayDynamic<Enemy> a) { HitAll(a\n.AsSpan(), RemoveFirst(a)); }", "RemoveFirst", "a", "a")]
    public async Task GivenARefUsedAfterItsItemEnded_WhenTheCodeIsAnalyzed_ThenTheMessageSaysWhatEndedIt(
        string code,
        string function,
        string ended,
        string used)
    {
        var diagnostics = await RunAsync(Helpers + code);

        Assert.StartsWith(
            $"'{function}' ends refs into '{ended}', but '{used}' is from before it and is used on line ",
            Assert.Single(diagnostics).GetMessage(null),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenARefUsedThreeLinesAfterItsItemEnded_WhenTheCodeIsAnalyzed_ThenTheMessageSaysTheLine()
    {
        const string code = """
            static void F(ArrayDynamic<Enemy> enemies)
            {
                ref var boss = ref enemies[0];
                enemies.RemoveAt(0);


                boss.Health = 1;
            }
            """;

        var diagnostics = await RunAsync(code);

        var diagnostic = Assert.Single(diagnostics);
        var line = diagnostic.Location.GetLineSpan().StartLinePosition.Line + 4;
        Assert.EndsWith($"is used on line {line}: finish with it first, take it again, or copy it", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string members)
    {
        return AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Wrap(members));
    }

    private static Task<ImmutableArray<Diagnostic>> RunLibraryAsync(string members)
    {
        return AnalyzerRunner.RunAsync(new EndsRefAnalyzer(), Types + "public static class C { " + members + " }\n");
    }

    private static string Wrap(string members)
    {
        return Types + "static class C { " + members + " }\n";
    }

    private static PortableExecutableReference Compile(string code)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var tree = CSharpSyntaxTree.ParseText("using bottlenoselabs.Dna.Framework;\n" + code, new CSharpParseOptions(LanguageVersion.Preview), cancellationToken: cancellationToken);
        var compilation = CSharpCompilation.Create(
            "Library",
            [tree],
            AnalyzerRunner.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: cancellationToken);
        Assert.True(result.Success, string.Join('\n', result.Diagnostics.Select(x => x.ToString())));
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
