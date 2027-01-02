// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Plugin;

internal static class StudioEntities
{
    private const int MaximumWorldCount = 16;
    private const int LineCapacity = 512;

    private static ReadOnlySpan<byte> WorldsRequest => "worlds"u8;

    private static ReadOnlySpan<byte> EntitiesPrefix => "entities\t"u8;

    private static ReadOnlySpan<byte> EntityPrefix => "entity\t"u8;

    private static ReadOnlySpan<byte> SingletonPrefix => "singleton\t"u8;

    private static ReadOnlySpan<byte> DestroyPrefix => "destroy\t"u8;

    private static ReadOnlySpan<byte> SelectRequest => "select"u8;

    private static ReadOnlySpan<byte> SelectPrefix => "select\t"u8;

    public static bool TryHandle(StringSpan request)
    {
        var utf8 = request.AsUtf8();
        if (utf8.SequenceEqual(WorldsRequest))
        {
            SendWorlds();
            return true;
        }

        if (utf8.StartsWith(EntitiesPrefix))
        {
            HandleEntities(utf8[EntitiesPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(EntityPrefix))
        {
            HandleEntity(utf8[EntityPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(SingletonPrefix))
        {
            HandleSingleton(utf8[SingletonPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(DestroyPrefix))
        {
            HandleDestroy(utf8[DestroyPrefix.Length..]);
            return true;
        }

        if (utf8.SequenceEqual(SelectRequest))
        {
            StudioSelection.Select(default, default);
            return true;
        }

        if (utf8.StartsWith(SelectPrefix))
        {
            HandleSelect(utf8[SelectPrefix.Length..]);
            return true;
        }

        return false;
    }

    private static void SendWorlds()
    {
        var block = Memory.Allocator.Allocate<World>(MaximumWorldCount);
        var worlds = block.AsSpan<World>();
        var count = WorldList.Read(worlds);
        WriteLine("\nent worlds begin\n"u8);
        for (var i = 0; i < count; i++)
        {
            var world = worlds[i];
            if (!world.IsAlive)
            {
                continue;
            }

            SendWorld(world, i);
        }

        WriteLine("ent worlds end\n"u8);
        Memory.Allocator.Free(block);
    }

    private static void SendWorld(World world, int worldIndex)
    {
        var singletonCount = CountSingletons(world);
        var tableCount = CountTables(world);
        var entityCount = CountEntities(world);
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "ent world\t{0}\t{1}\t{2}"u8,
            worldIndex,
            world.SystemCount,
            singletonCount);
        _ = line.AppendFormat(
            "\t{0}\t{1}\t{2}\n"u8,
            tableCount,
            entityCount,
            world.Name);
        WriteLine(line.AsUtf8());
        line.Destroy();

        for (var system = 0; system < world.SystemCount; system++)
        {
            SendNamedLine(
                "ent sys"u8,
                worldIndex,
                system,
                world.GetSystemName(system));
        }

        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (world.HasSingleton(component))
            {
                SendNamedLine(
                    "ent sing"u8,
                    worldIndex,
                    component,
                    world.GetComponentName(component));
            }
        }

        for (var tableIndex = 0; tableIndex < world.TableCount; tableIndex++)
        {
            var table = world.GetTable(tableIndex);
            if (table.Count > 0)
            {
                SendTable(
                    world,
                    table,
                    worldIndex,
                    tableIndex);
            }
        }
    }

    private static void SendTable(
        World world,
        EntityTable table,
        int worldIndex,
        int tableIndex)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "ent table\t{0}\t{1}\t{2}\t"u8,
            worldIndex,
            tableIndex,
            table.Count);
        var isFirst = true;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!table.HasComponent(component))
            {
                continue;
            }

            if (!isFirst)
            {
                _ = line.Append(", "u8);
            }

            AppendComponentName(
                line,
                world.GetComponentName(component),
                component);
            isFirst = false;
        }

        if (isFirst)
        {
            _ = line.Append("no components"u8);
        }

        _ = line.Append("\n"u8);
        WriteLine(line.AsUtf8());
        line.Destroy();
    }

    private static void HandleEntities(ReadOnlySpan<byte> fields)
    {
        if (!TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var first)
            || !TryReadInt(TakeField(ref fields), out var maxCount)
            || maxCount <= 0
            || !TryGetWorld(worldIndex, out var world))
        {
            return;
        }

        var search = new StudioEntitySearch(fields);
        var total = 0;
        for (var tableIndex = 0; tableIndex < world.TableCount; tableIndex++)
        {
            total += search.Find(world, world.GetTable(tableIndex)).Length;
        }

        var lastFirst = Math.Max(0, total - 1) / maxCount * maxCount;
        var clampedFirst = Math.Clamp(first, 0, lastFirst);
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "\nent page begin\t{0}\t{1}\t{2}\t"u8,
            worldIndex,
            clampedFirst,
            total);
        _ = line.Append(fields);
        _ = line.Append("\n"u8);
        WriteLine(line.AsUtf8());
        line.Destroy();

        var skipped = 0;
        var sent = 0;
        for (var tableIndex = 0; tableIndex < world.TableCount && sent < maxCount; tableIndex++)
        {
            var table = world.GetTable(tableIndex);
            var entities = search.Find(world, table);
            if (skipped + entities.Length <= clampedFirst)
            {
                skipped += entities.Length;
                continue;
            }

            var componentCount = CountComponents(table);
            var canDestroy = CanDestroy(table);
            var start = Math.Max(0, clampedFirst - skipped);
            for (var i = start; i < entities.Length && sent < maxCount; i++)
            {
                var entity = entities[i];
                SendEntityRow(
                    entity,
                    componentCount,
                    canDestroy);
                sent++;
            }

            skipped += entities.Length;
        }

        WriteLine("ent page end\n"u8);
    }

    private static void SendEntityRow(
        Entity entity,
        int componentCount,
        bool canDestroy)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "ent row\t{0}\t{1}\t{2}"u8,
            entity.Slot,
            entity.Generation,
            entity.IsAlive ? 1 : 0);
        _ = line.AppendFormat("\t{0}\t{1}\n"u8, componentCount, canDestroy ? 1 : 0);
        WriteLine(line.AsUtf8());
        line.Destroy();
    }

    private static void HandleEntity(ReadOnlySpan<byte> fields)
    {
        if (!TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var slot)
            || !TryReadUInt(TakeField(ref fields), out var generation)
            || !TryGetWorld(worldIndex, out var world))
        {
            return;
        }

        var entity = FindEntity(world, slot, generation);
        if (entity.IsNone || !world.TryGetRow(entity, out var table, out var row))
        {
            SendEmptyInspect(worldIndex, slot, generation);
            return;
        }

        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "\nent inspect begin\t{0}\tentity\t{1}\t{2}"u8,
            worldIndex,
            slot,
            generation);
        _ = line.AppendFormat("\t{0}\n"u8, CanDestroy(table) ? 1 : 0);
        WriteLine(line.AsUtf8());
        line.Destroy();

        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        var editor = EntityFields.Create<StudioFieldWriter>(text);
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!table.HasComponent(component))
            {
                continue;
            }

            var isTag = EntityComponents.IsTag(component);
            var isRel = EntityComponents.IsRelationship(component);
            var targetSlot = isRel ? table.GetTarget(component, row).Slot : -1;
            SendComponentHeader(
                component,
                isTag,
                isRel,
                targetSlot,
                world.GetComponentName(component));
            if (!isTag && !isRel)
            {
                table.InspectComponent(
                    component,
                    row,
                    editor);
            }
        }

        text.Destroy();
        WriteLine("ent inspect end\n"u8);
    }

    private static void HandleSingleton(ReadOnlySpan<byte> fields)
    {
        if (!TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var component)
            || !TryGetWorld(worldIndex, out var world)
            || !world.HasSingleton(component))
        {
            return;
        }

        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "\nent inspect begin\t{0}\tsingleton\t{1}\t0\n"u8,
            worldIndex,
            component);
        WriteLine(line.AsUtf8());
        line.Destroy();

        SendComponentHeader(
            component,
            false,
            false,
            -1,
            world.GetComponentName(component));
        var text = Memory.LocalStack.CreateStringBounded(LineCapacity);
        world.InspectSingleton(component, EntityFields.Create<StudioFieldWriter>(text));
        text.Destroy();
        WriteLine("ent inspect end\n"u8);
    }

    private static void HandleDestroy(ReadOnlySpan<byte> fields)
    {
        if (!TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var slot)
            || !TryReadUInt(TakeField(ref fields), out var generation)
            || !TryGetWorld(worldIndex, out var world))
        {
            return;
        }

        var entity = FindEntity(world, slot, generation);
        if (world.TryGetRow(entity, out var table, out _) && CanDestroy(table))
        {
            entity.Destroy();
        }
    }

    private static void HandleSelect(ReadOnlySpan<byte> fields)
    {
        if (!TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var slot)
            || !TryReadUInt(TakeField(ref fields), out var generation))
        {
            return;
        }

        var entity = TryGetWorld(worldIndex, out var world) ? FindEntity(world, slot, generation) : default;
        StudioSelection.Select(world, entity);
    }

    private static bool CanDestroy(in EntityTable table)
    {
        return !Multiplayer.IsClient && !App.IsRecordingOrReplaying && !table.IsKept;
    }

    private static void SendEmptyInspect(
        int worldIndex,
        int slot,
        uint generation)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "\nent inspect begin\t{0}\tmissing\t{1}\t{2}\n"u8,
            worldIndex,
            slot,
            generation);
        WriteLine(line.AsUtf8());
        line.Destroy();
        WriteLine("ent inspect end\n"u8);
    }

    private static void SendComponentHeader(
        int component,
        bool isTag,
        bool isRelationship,
        int targetSlot,
        StringSpan name)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.AppendFormat(
            "ent comp\t{0}\t{1}\t{2}"u8,
            component,
            isTag ? 1 : 0,
            isRelationship ? 1 : 0);
        _ = line.AppendFormat("\t{0}\t"u8, targetSlot);
        AppendComponentName(
            line,
            name,
            component);
        _ = line.Append("\n"u8);
        WriteLine(line.AsUtf8());
        line.Destroy();
    }

    private static void SendNamedLine(
        ReadOnlySpan<byte> prefix,
        int worldIndex,
        int index,
        StringSpan name)
    {
        var line = Memory.LocalStack.CreateStringBounded(LineCapacity);
        _ = line.Append(prefix);
        _ = line.AppendFormat("\t{0}\t{1}\t"u8, worldIndex, index);
        AppendComponentName(
            line,
            name,
            index);
        _ = line.Append("\n"u8);
        WriteLine(line.AsUtf8());
        line.Destroy();
    }

    private static void AppendComponentName(
        StringBounded line,
        StringSpan name,
        int number)
    {
        if (name.IsEmpty)
        {
            _ = line.AppendFormat("#{0}"u8, number);
        }
        else
        {
            _ = line.Append(name);
        }
    }

    private static bool TryGetWorld(int worldIndex, out World world)
    {
        world = default;
        if (worldIndex is < 0 or >= MaximumWorldCount)
        {
            return false;
        }

        var block = Memory.Allocator.Allocate<World>(MaximumWorldCount);
        var worlds = block.AsSpan<World>();
        var count = WorldList.Read(worlds);
        var isFound = worldIndex < count && worlds[worldIndex].IsAlive;
        if (isFound)
        {
            world = worlds[worldIndex];
        }

        Memory.Allocator.Free(block);
        return isFound;
    }

    private static Entity FindEntity(
        World world,
        int slot,
        uint generation)
    {
        for (var tableIndex = 0; tableIndex < world.TableCount; tableIndex++)
        {
            var entities = world.GetTable(tableIndex).GetEntities();
            for (var i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (entity.Slot == slot && entity.Generation == generation)
                {
                    return entity;
                }
            }
        }

        return default;
    }

    private static int CountSingletons(World world)
    {
        var count = 0;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            count += world.HasSingleton(component) ? 1 : 0;
        }

        return count;
    }

    private static int CountTables(World world)
    {
        var count = 0;
        for (var i = 0; i < world.TableCount; i++)
        {
            count += world.GetTable(i).Count > 0 ? 1 : 0;
        }

        return count;
    }

    private static int CountEntities(World world)
    {
        var count = 0;
        for (var i = 0; i < world.TableCount; i++)
        {
            count += world.GetTable(i).Count;
        }

        return count;
    }

    private static int CountComponents(EntityTable table)
    {
        var count = 0;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            count += table.HasComponent(component) ? 1 : 0;
        }

        return count;
    }

    private static ReadOnlySpan<byte> TakeField(scoped ref ReadOnlySpan<byte> fields)
    {
        var index = fields.IndexOf((byte)'\t');
        var field = index < 0 ? fields : fields[..index];
        fields = index < 0 ? default : fields[(index + 1)..];
        return field;
    }

    private static bool TryReadInt(ReadOnlySpan<byte> text, out int value)
    {
        return Utf8.ReadInteger(text, out value) == text.Length && !text.IsEmpty;
    }

    private static bool TryReadUInt(ReadOnlySpan<byte> text, out uint value)
    {
        var isRead = Utf8.ReadInteger(text, out long number) == text.Length && !text.IsEmpty && number >= 0;
        value = (uint)number;
        return isRead;
    }

    private static void WriteLine(ReadOnlySpan<byte> line)
    {
        _ = StudioConnection.Write(line);
    }
}
