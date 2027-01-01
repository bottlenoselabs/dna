// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class WorldBytesTests : IDisposable
{
    private const int EntityCount = 20;
    private const int MostBytes = 256 * 1024;

    private readonly World _written;
    private readonly World _read;
    private readonly ArrayBounded<byte> _bytes;

    public WorldBytesTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(3).IsError);
        _written = World.Create("Written"u8);
        _read = World.Create("Read"u8);
        _bytes = ArrayBounded.Create<byte>(Memory.Allocator, MostBytes);
    }

    public void Dispose()
    {
        _bytes.Destroy();
        _read.Destroy();
        _written.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAWorldIsRead_ThenEachProgressHasTheSameHashAsInTheOneThatWasWritten()
    {
        Fill(_written);
        for (var i = 0; i < 5; i++)
        {
            _ = PlayAndHash(_written, i);
        }

        AddSystems(_read);
        _written.Write(_bytes);

        var read = _read.Read(_bytes.AsSpan());

        Assert.False(read.IsError);
        Assert.Equal(_written.GetStateHash(), _read.GetStateHash());
        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(PlayAndHash(_written, i), PlayAndHash(_read, i));
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAWorldIsReadAndWrittenAgain_ThenTheBytesAreTheSame()
    {
        Fill(_written);
        _ = PlayAndHash(_written, 1);
        AddSystems(_read);
        _written.Write(_bytes);
        var again = ArrayBounded.Create<byte>(Memory.Allocator, MostBytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);
        _read.Write(again);

        Assert.Equal(_bytes.AsSpan().ToArray(), again.AsSpan().ToArray());
        again.Destroy();
    }

    [Fact]
    public void GivenAnArrayWithRoomForOneWorld_WhenItIsWritten_ThenItComesAfterWhatWasThereAndFillsTheArray()
    {
        Fill(_written);
        FillWithRelationships();
        AddMarked(_written, 1);
        _ = PlayAndHash(_written, 1);
        var bytes = ArrayBounded.Create<byte>(Memory.Allocator, 3 + _written.CountBytes());
        _ = bytes.AddRange([1, 2, 3]);

        _written.Write(bytes);

        Assert.Equal(bytes.Capacity, bytes.Count);
        Assert.Equal<byte>([1, 2, 3], bytes.AsSpan()[..3].ToArray());
        AddSystems(_read);
        Assert.False(_read.Read(bytes.AsSpan()[3..]).IsError);
        Assert.Equal(_written.GetStateHash(), _read.GetStateHash());
        Assert.Empty(LogMessages.Messages);
        bytes.Destroy();
    }

    [Fact]
    public void GivenAnArrayWithTooLittleRoom_WhenAWorldIsWritten_ThenACheckFailsAndNothingIsAdded()
    {
        FillWithRelationships();
        var bytes = ArrayBounded.Create<byte>(Memory.Allocator, _written.CountBytes());
        _ = bytes.Add(1);

        _written.Write(bytes);

        Assert.Contains("with room for", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal<byte>([1], bytes.AsSpan().ToArray());
        bytes.Destroy();
    }

    [Fact]
    public void GivenAWorldThatHasTheBytesOfAnother_WhenItReadsThem_ThenItIsTheOtherWorld()
    {
        _written.Set(new TestSpeed { Value = 3 });
        _written.Write(_bytes);
        _read.Set(default(TestWorldBytes));
        var bytes = _read.Get<TestWorldBytes>()[.._bytes.Count];
        _bytes.AsSpan().CopyTo(bytes);

        var read = _read.Read(bytes);

        Assert.False(read.IsError);
        Assert.Equal(3, _read.Get<TestSpeed>().Value);
        Assert.Equal(_written.GetStateHash(), _read.GetStateHash());
    }

    [Fact]
    public void WhenAWorldThatWasNeverMadeReads_ThenACheckSaysThatTheWorldIsNotAlive()
    {
        _written.Write(_bytes);

        var read = default(World).Read(_bytes.AsSpan());

        Assert.True(read.IsError);
        Assert.Contains("A world was used before it was made", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAWorldWithOtherEntities_WhenItReads_ThenItHasOnlyThoseThatWereWritten()
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _written.Write(_bytes);
        var query = _read.Query<TestPosition>();
        for (var i = 0; i < EntityCount; i++)
        {
            _ = _read.CreateEntity().Set(new TestPosition { X = i + 5 }).Set(new TestSpeed { Value = i });
        }

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        Assert.Equal(1, _read.Count);
        Assert.Equal([1], ReadPositions(query));
        Assert.Equal(0, _read.Query<TestSpeed>().Count);
    }

    [Fact]
    public void GivenDestroyedEntities_WhenAWorldIsRead_ThenBothWorldsMakeTheSameNextEntities()
    {
        var entities = new Entity[4];
        for (var i = 0; i < entities.Length; i++)
        {
            entities[i] = _written.CreateEntity();
        }

        entities[2].Destroy();
        entities[0].Destroy();
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        Assert.Equal(2, _read.Count);
        for (var i = 0; i < entities.Length; i++)
        {
            var expected = _written.CreateEntity();
            var actual = _read.CreateEntity();
            Assert.Equal((expected.Slot, expected.Generation), (actual.Slot, actual.Generation));
        }
    }

    [Fact]
    public void WhenEntitiesWithRelationshipsAreRead_ThenDestroyingATargetDestroysItsChildren()
    {
        var parent = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _ = _written.CreateEntity().Add<ChildOf>(parent).Set(new TestSpeed { Value = 1 });
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var child = FindOnly<TestSpeed>(_read);
        var readParent = FindOnly<TestPosition>(_read);
        Assert.Equal(readParent, child.GetTarget<ChildOf>());
        readParent.Destroy();
        Assert.False(child.IsAlive);
        Assert.Equal(2, _written.Count);
    }

    [Fact]
    public void WhenAComponentWithAnEntityIsRead_ThenItIsAnEntityOfTheWorldThatReads()
    {
        var target = _written.CreateEntity().Set(new TestPosition { X = 7 });
        _ = _written.CreateEntity().Set(new TestTarget { Entity = target });
        _written.Set(new TestState { Target = target });
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var expected = FindOnly<TestPosition>(_read);
        Assert.Equal(expected, FindOnly<TestTarget>(_read).Get<TestTarget>().Entity);
        Assert.Equal(expected, _read.Get<TestState>().Target);
        Assert.NotEqual(target, expected);
    }

    [Fact]
    public void WhenAWorldIsRead_ThenWhatIsMarkedStaysAsItIsInTheWorldThatReads()
    {
        AddMarked(_written, 1);
        AddMarked(_read, 2);
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var entity = FindOnly<TestState>(_read);
        Assert.Equal(1, entity.Get<TestState>().Count);
        Assert.Equal(2, entity.Get<TestState>().Shown);
        Assert.Equal(2, entity.Get<TestShown>().Count);
        Assert.Equal(1, _read.Get<TestState>().Count);
        Assert.Equal(2, _read.Get<TestState>().Shown);
        Assert.Equal(2, _read.Get<TestShown>().Count);
    }

    [Fact]
    public void GivenAnEntityThatTheReaderDoesNotHave_WhenItIsRead_ThenWhatIsMarkedIsZero()
    {
        AddMarked(_read, 2);
        FindOnly<TestState>(_read).Destroy();
        AddMarked(_written, 1);
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var entity = FindOnly<TestState>(_read);
        Assert.Equal(1, entity.Get<TestState>().Count);
        Assert.Equal(0, entity.Get<TestState>().Shown);
        Assert.Equal(0, entity.Get<TestShown>().Count);
    }

    [Fact]
    public void WhenAWorldIsRead_ThenItHasOnlyTheSingletonsThatWereWritten()
    {
        _written.Set(new TestPosition { X = 1 });
        _read.Set(new TestSpeed { Value = 1 });
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        Assert.Equal(1, _read.Get<TestPosition>().X);
        Assert.False(_read.Has<TestSpeed>());
    }

    [Fact]
    public void GivenComponentsInAnotherOrder_WhenAWorldIsRead_ThenEachIsMatchedByItsName()
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 }).Set(new TestSpeed { Value = 2 });
        _written.Write(_bytes);
        var first = Read<WorldBytesType>(sizeof(WorldBytesHeader));
        var second = Read<WorldBytesType>(sizeof(WorldBytesHeader) + sizeof(WorldBytesType));
        Write(sizeof(WorldBytesHeader), second);
        Write(sizeof(WorldBytesHeader) + sizeof(WorldBytesType), first);
        var tables = sizeof(WorldBytesHeader) + (2 * sizeof(WorldBytesType)) + (2 * sizeof(uint));
        var numberOfFirstTable = tables + (2 * sizeof(WorldBytesTable));
        var numbersOfSecondTable = numberOfFirstTable + sizeof(int) + sizeof(WorldBytesTable);
        SwapNumber(numberOfFirstTable);
        SwapNumber(numbersOfSecondTable);
        SwapNumber(numbersOfSecondTable + sizeof(int));
        Rehash();

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var entity = FindOnly<TestPosition>(_read);
        Assert.Equal(1, entity.Get<TestPosition>().X);
        Assert.Equal(2, entity.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenSingletonsInAnotherOrder_WhenAWorldIsRead_ThenEachIsMatchedByItsName()
    {
        const int entityBytes = sizeof(int) + sizeof(uint);
        _written.Set(new TestSpeed { Value = 2 });
        _written.Set(new TestTarget { Entity = _written.CreateEntity() });
        _written.Write(_bytes);
        var numbers = sizeof(WorldBytesHeader) + (2 * sizeof(WorldBytesType));
        var isSpeedFirst = Read<int>(_bytes.Count - sizeof(int) - entityBytes) == 2;
        SwapNumber(numbers);
        SwapNumber(numbers + sizeof(int));
        var data = _bytes.AsSpan()[^(sizeof(int) + entityBytes)..].ToArray();
        var firstLength = isSpeedFirst ? sizeof(int) : entityBytes;
        byte[] swapped = [.. data[firstLength..], .. data[..firstLength]];
        swapped.AsSpan().CopyTo(_bytes.AsSpan()[^swapped.Length..]);
        Rehash();

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        Assert.Equal(2, _read.Get<TestSpeed>().Value);
        Assert.Equal(1, _read.Get<TestTarget>().Entity.Slot);
    }

    [Fact]
    public void GivenMemoryThatWasUsedBefore_WhenALargeTableIsRead_ThenWhatIsMarkedIsZero()
    {
        const int count = 6_000;
        for (var i = 0; i < count; i++)
        {
            var component = new TestTwelveBytes
            {
                Count = i,
                Shown = 1
            };
            _ = _written.CreateEntity().Set(component);
        }

        _written.Write(_bytes);
        LeaveUsedMemory();

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var markedCount = 0;
        foreach (var table in _read.Query<TestTwelveBytes>())
        {
            foreach (ref readonly var component in table.GetSpan<TestTwelveBytes>())
            {
                markedCount += component.Shown == 0 ? 0 : 1;
            }
        }

        Assert.Equal(count, _read.Count);
        Assert.Equal(0, markedCount);
    }

    [Fact]
    public void GivenATypeThatIsOnlyAskedFor_WhenAWorldWithItIsRead_ThenItIsAnErrorAndNothingChanges()
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _written.Write(_bytes);
        Assert.Equal(0, _written.Query<TestOnlyAskedFor>().Count);
        var type = new WorldBytesType(EntityComponents.GetNameHash(EntityComponentIndex<TestOnlyAskedFor>.Value), 0);
        Write(sizeof(WorldBytesHeader), type);
        Rehash();

        AssertRefused(ErrorCode.WrongVersion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(sizeof(ulong))]
    public void GivenAComponentOfAnotherVersion_WhenAWorldIsRead_ThenItIsAnErrorAndNothingChanges(int offset)
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _written.Write(_bytes);
        _bytes[sizeof(WorldBytesHeader) + offset]++;
        Rehash();

        AssertRefused(ErrorCode.WrongVersion);
    }

    [Fact]
    public void GivenAWorldWithOtherSystems_WhenItReads_ThenItIsAnErrorAndNothingChanges()
    {
        _written.AddSystem(new CountingSystem(1));
        _written.Write(_bytes);

        AssertRefused(ErrorCode.WrongVersion);
    }

    [Fact]
    public void GivenAnEmptyEntityInAComponentAndASingleton_WhenAWorldIsRead_ThenTheyAreStillEmpty()
    {
        AddMarked(_written, 1);
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        Assert.True(FindOnly<TestState>(_read).Get<TestState>().Target.IsNone);
        Assert.True(_read.Get<TestState>().Target.IsNone);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnotherEntityInTheSameSlot_WhenAWorldIsRead_ThenWhatIsMarkedIsZero()
    {
        _read.CreateEntity().Destroy();
        AddMarked(_read, 2);
        AddMarked(_written, 1);
        Assert.Equal(FindOnly<TestState>(_written).Slot, FindOnly<TestState>(_read).Slot);
        _written.Write(_bytes);

        Assert.False(_read.Read(_bytes.AsSpan()).IsError);

        var entity = FindOnly<TestState>(_read);
        Assert.Equal(0, entity.Get<TestState>().Shown);
        Assert.Equal(0, entity.Get<TestShown>().Count);
    }

    [Theory]
    [InlineData((int)BytesUse.Read)]
    [InlineData((int)BytesUse.Count)]
    [InlineData((int)BytesUse.Write)]
    public void WhenASystemUsesTheBytesOfItsWorld_ThenACheckFails(int use)
    {
        _written.Write(_bytes);
        var length = _bytes.Count;
        var system = new BytesSystem
        {
            Bytes = _bytes,
            Use = (BytesUse)use
        };
        _read.AddSystem(system);

        _read.Progress();

        Assert.Contains("while its systems", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.Equal(length, _bytes.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(sizeof(ulong))]
    public void GivenASystemOfAnotherVersion_WhenAWorldIsRead_ThenItIsAnErrorAndNothingChanges(int offset)
    {
        _written.AddSystem(new CountingSystem(1));
        _read.AddSystem(new CountingSystem(1));
        _written.Write(_bytes);
        _bytes[sizeof(WorldBytesHeader) + offset]++;
        Rehash();

        AssertRefused(ErrorCode.WrongVersion);
    }

    [Fact]
    public void WhenAnEntityIsItsOwnTarget_ThenItIsAnErrorAndNothingChanges()
    {
        var child = _written.CreateEntity().Add<ChildOf>(_written.CreateEntity());
        _written.Write(_bytes);
        Write(_bytes.Count - sizeof(int) - sizeof(uint), child.Slot);
        Write(_bytes.Count - sizeof(uint), child.Generation);
        Rehash();

        AssertRefused(ErrorCode.NotParsed);
    }

    [Fact]
    public void WhenBytesThatAreNotAWorldAreRead_ThenItIsAnErrorAndNothingChanges()
    {
        for (var i = 0; i < 2 * sizeof(WorldBytesHeader); i++)
        {
            _ = _bytes.Add((byte)i);
        }

        AssertRefused(ErrorCode.WrongVersion);
    }

    [Fact]
    public void WhenAByteIsDamaged_ThenItIsAnErrorAndNothingChanges()
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _written.Write(_bytes);
        _bytes[_bytes.Count - 1]++;

        AssertRefused(ErrorCode.NotParsed);
    }

    [Fact]
    public void WhenAWorldIsCutShortAnywhere_ThenItIsAnErrorAndNothingChanges()
    {
        FillWithRelationships();
        _written.Write(_bytes);
        var whole = _bytes.AsSpan().ToArray();

        for (var length = 0; length < whole.Length; length++)
        {
            SetBytes(whole.AsSpan(0, length));
            Rehash();
            AssertRefused(null);
        }
    }

    [Fact]
    public void WhenAWorldHasBytesLeftOver_ThenItIsAnErrorAndNothingChanges()
    {
        FillWithRelationships();
        _written.Write(_bytes);
        _ = _bytes.Add(0);
        Rehash();

        AssertRefused(ErrorCode.NotParsed);
    }

    [Fact]
    public void WhenAnyNumberIsWrong_ThenTheWorldIsReadWholeOrNotAtAll()
    {
        FillWithRelationships();
        _written.Write(_bytes);
        var whole = _bytes.AsSpan().ToArray();
        int[] wrongNumbers = [-1, 0, 1, 2, 3, 1_000, int.MinValue, int.MaxValue];
        var refusedCount = 0;

        for (var offset = 0; offset + sizeof(int) <= whole.Length; offset += sizeof(int))
        {
            foreach (var number in wrongNumbers)
            {
                SetBytes(whole);
                Write(offset, number);
                Rehash();
                var hash = _read.GetStateHash();
                if (_read.Read(_bytes.AsSpan()).IsError)
                {
                    refusedCount++;
                    Assert.Equal(hash, _read.GetStateHash());
                }

                var countBefore = _read.Count;
                var added = _read.CreateEntity().Set(new TestPosition { X = 1 });
                Assert.Equal(countBefore + 1, _read.Count);
                added.Destroy();
                Assert.Equal(countBefore, _read.Count);
            }
        }

        Assert.True(refusedCount > 0);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAWorldIsReadInALoopOverItsEntities_ThenACheckFails()
    {
        _ = _written.CreateEntity().Set(new TestPosition { X = 1 });
        _written.Write(_bytes);
        var entity = _read.CreateEntity().Set(new TestPosition { X = 1 });
        for (var i = 0; i < 4; i++)
        {
            _ = entity.Add<TestMarker>();
            _ = entity.Remove<TestMarker>();
        }

        foreach (var table in _read.Query<TestPosition>())
        {
            Assert.False(_read.Read(_bytes.AsSpan()).IsError);
        }

        Assert.Contains("while the loop went through it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAComponentHasAnEntityOfAnotherWorld_ThenWritingFailsACheck()
    {
        var state = new TestState
        {
            Count = 1,
            Target = _read.CreateEntity()
        };
        _ = _written.CreateEntity().Set(state);

        _written.Write(_bytes);

        Assert.Contains("an entity of another world", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static void LeaveUsedMemory()
    {
        var items = new int[20_000];
        items.AsSpan().Fill(-1);
        var arrays = new ArrayDynamic<int>[8];
        for (var i = 0; i < arrays.Length; i++)
        {
            arrays[i] = ArrayDynamic.Create<int>(Memory.Allocator);
            _ = arrays[i].AddRange(items);
        }

        foreach (var array in arrays)
        {
            array.Destroy();
        }
    }

    private void AssertRefused(ErrorCode? code)
    {
        if (_read.Count == 0)
        {
            var destroyed = _read.CreateEntity();
            _ = _read.CreateEntity().Set(new TestPosition { X = 9 }).Set(new TestShown { Count = 9 });
            destroyed.Destroy();
        }

        var hash = _read.GetStateHash();
        var tableCount = _read.TableCount;

        var read = _read.Read(_bytes.AsSpan());

        Assert.True(read.IsError);
        if (code is not null)
        {
            Assert.Equal(code, read.Error.Code);
        }

        Assert.Equal(hash, _read.GetStateHash());
        Assert.Equal(tableCount, _read.TableCount);
        Assert.Equal([9], ReadPositions(_read.Query<TestPosition>()));
        Assert.Equal(9, FindOnly<TestShown>(_read).Get<TestShown>().Count);
        var added = _read.CreateEntity();
        Assert.Equal(1, added.Slot);
        added.Destroy();
        Assert.Empty(LogMessages.Messages);
    }

    private void SwapNumber(int offset)
    {
        var number = Read<int>(offset);
        Assert.InRange(number, 0, 1);
        Write(offset, 1 - number);
    }

    private T Read<T>(int offset)
        where T : unmanaged
    {
        unsafe
        {
            return MemoryMarshal.Read<T>(_bytes.AsSpan()[offset..]);
        }
    }

    private void Write<T>(int offset, T value)
        where T : unmanaged
    {
        unsafe
        {
            MemoryMarshal.Write(_bytes.AsSpan()[offset..], value);
        }
    }

    private void SetBytes(ReadOnlySpan<byte> bytes)
    {
        _bytes.Clear();
        _ = _bytes.AddRange(bytes);
    }

    private void Rehash()
    {
        var bytes = _bytes.AsSpan();
        if (bytes.Length < sizeof(WorldBytesHeader))
        {
            return;
        }

        var header = Read<WorldBytesHeader>(0);
        header.Hash = BytesHash.Add(BytesHash.Empty, bytes[sizeof(WorldBytesHeader)..]);
        Write(0, header);
    }

    private void FillWithRelationships()
    {
        var parent = _written.CreateEntity().Set(new TestPosition { X = 1 });
        var destroyed = _written.CreateEntity();
        _ = _written.CreateEntity().Add<ChildOf>(parent).Set(new TestSpeed { Value = 1 });
        _ = _written.CreateEntity().Add<TestMarker>().Set(new TestTarget { Entity = parent });
        destroyed.Destroy();
        _written.Set(new TestSpeed { Value = 3 });
    }

    private static void AddMarked(World world, int value)
    {
        var state = new TestState
        {
            Count = value,
            Shown = value
        };
        var shown = new TestShown { Count = value };
        _ = world.CreateEntity().Set(state).Set(shown);
        world.Set(state);
        world.Set(shown);
    }

    private static void Fill(World world)
    {
        for (var i = 0; i < EntityCount; i++)
        {
            var entity = world.CreateEntity().Set(new TestPosition { X = i }).Set(new TestSpeed { Value = i % 7 });
            if (i % 3 == 0)
            {
                _ = entity.Add<TestSleeping>();
            }
        }

        world.Set(default(TestRecord));
        AddSystems(world);
    }

    private static void AddSystems(World world)
    {
        world.AddSystem(default(ThirdProgressSystem));
        world.AddSystem(new CountingSystem(1));
        world.AddSystem(default(MovingSystem), world.Query<TestPosition, TestSpeed>());
    }

    private static ulong PlayAndHash(World world, int progress)
    {
        world.Progress();
        var added = world.CreateEntity().Set(new TestPosition { X = progress });
        if (progress % 2 == 0)
        {
            _ = added.Set(new TestSpeed { Value = progress }).Add<TestMarker>();
        }

        FindEntity(world, progress).Destroy();
        _ = FindEntity(world, progress / 2).Add<TestMarker>();
        return world.GetStateHash();
    }

    private static Entity FindEntity(World world, int number)
    {
        var left = number;
        foreach (var table in world.Query<TestPosition>())
        {
            var entities = table.GetEntities();
            if (left < entities.Length)
            {
                return entities[left];
            }

            left -= entities.Length;
        }

        return default;
    }

    private static Entity FindOnly<T>(World world)
        where T : unmanaged
    {
        var found = default(Entity);
        foreach (var table in world.Query<T>())
        {
            foreach (var entity in table.GetEntities())
            {
                Assert.True(found.IsNone);
                found = entity;
            }
        }

        return found;
    }

    private static int[] ReadPositions(EntityQuery query)
    {
        var positions = new List<int>();
        foreach (var table in query)
        {
            foreach (ref readonly var position in table.GetSpan<TestPosition>())
            {
                positions.Add(position.X);
            }
        }

        return [.. positions];
    }
}
