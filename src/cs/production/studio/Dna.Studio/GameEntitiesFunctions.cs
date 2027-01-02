// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameEntitiesFunctions
{
    private const int RequestCapacity = 256;

    private static ReadOnlySpan<byte> WorldsBegin => "ent worlds begin"u8;

    private static ReadOnlySpan<byte> WorldsEnd => "ent worlds end"u8;

    private static ReadOnlySpan<byte> WorldPrefix => "ent world\t"u8;

    private static ReadOnlySpan<byte> SystemPrefix => "ent sys\t"u8;

    private static ReadOnlySpan<byte> SingletonPrefix => "ent sing\t"u8;

    private static ReadOnlySpan<byte> TablePrefix => "ent table\t"u8;

    private static ReadOnlySpan<byte> PageBeginPrefix => "ent page begin\t"u8;

    private static ReadOnlySpan<byte> PageEnd => "ent page end"u8;

    private static ReadOnlySpan<byte> RowPrefix => "ent row\t"u8;

    private static ReadOnlySpan<byte> InspectBeginPrefix => "ent inspect begin\t"u8;

    private static ReadOnlySpan<byte> InspectEnd => "ent inspect end"u8;

    private static ReadOnlySpan<byte> ComponentPrefix => "ent comp\t"u8;

    private static ReadOnlySpan<byte> FieldPrefix => "ent field\t"u8;

    private static ReadOnlySpan<byte> SelectedNone => "ent selected"u8;

    private static ReadOnlySpan<byte> SelectedPrefix => "ent selected\t"u8;

    public static void Reset(ref GameEntities entities)
    {
        entities.Shown.Clear();
        entities.PageEntities.Clear();
        entities.InspectedComponents.Clear();
        entities.InspectedFields.Clear();
        entities.InspectText.Clear();
        entities.PageWorldIndex = 0;
        entities.FirstEntity = 0;
        entities.TotalEntities = 0;
        entities.SelectedWorldIndex = -1;
        entities.SelectedSlot = -1;
        entities.SelectedGeneration = 0;
        entities.SelectedSingleton = -1;
        entities.SelectionKind = GameEntitiesSelectionKind.None;
        entities.IsMissingSelection = false;
        entities.CanDestroySelection = false;
        entities.HasPage = false;
        entities.IsReadingPage = false;
        entities.IsReadingSelection = false;
        entities.IsPageShown = false;
        entities.WasPageShown = false;
        entities.HasWorlds = false;
        entities.IsWaiting = false;
        entities.IsSelectionUntold = false;
        entities.IsShowUntold = false;
        entities.IsSelectedInGame = false;
        entities.NextPollTime = default;
    }

    public static void Update(
        ref GameEntities entities,
        in ChildProgram program,
        bool isRunning,
        bool isPanelVisible,
        DateTime now)
    {
        if (isRunning && entities.IsSelectionUntold)
        {
            TellSelection(ref entities, program);
        }

        if (!isRunning || !isPanelVisible || entities.IsWaiting || now < entities.NextPollTime)
        {
            return;
        }

        RequestRefresh(ref entities, program);
        entities.NextPollTime = now.AddTicks(GameEntities.PollTicks);
    }

    public static void RequestRefresh(ref GameEntities entities, in ChildProgram program)
    {
        var request = Memory.LocalStack.CreateStringBounded(RequestCapacity);
        _ = request.Append("worlds\n"u8);
        _ = request.AppendFormat(
            "entities\t{0}\t{1}\t{2}\t"u8,
            entities.PageWorldIndex,
            entities.FirstEntity,
            GameEntities.EntitiesPerPage);
        _ = request.Append(entities.Search.AsUtf8());
        _ = request.Append("\n"u8);
        if (entities.SelectionKind == GameEntitiesSelectionKind.Entity && entities.SelectedWorldIndex >= 0)
        {
            _ = request.AppendFormat(
                "entity\t{0}\t{1}\t{2}\n"u8,
                entities.SelectedWorldIndex,
                entities.SelectedSlot,
                entities.SelectedGeneration);
        }
        else if (entities.SelectionKind == GameEntitiesSelectionKind.Singleton && entities.SelectedWorldIndex >= 0)
        {
            _ = request.AppendFormat(
                "singleton\t{0}\t{1}\n"u8,
                entities.SelectedWorldIndex,
                entities.SelectedSingleton);
        }

        if (!program.WriteInput(request.AsUtf8()).IsError)
        {
            entities.IsWaiting = true;
        }

        request.Destroy();
    }

    public static bool TryTakeSelectedInGame(ref GameEntities entities)
    {
        var isSelected = entities.IsSelectedInGame;
        entities.IsSelectedInGame = false;
        return isSelected;
    }

    public static void RequestDestroy(
        ref GameEntities entities,
        in ChildProgram program,
        int worldIndex,
        int slot,
        uint generation)
    {
        var request = Memory.LocalStack.CreateStringBounded(RequestCapacity);
        _ = request.AppendFormat(
            "destroy\t{0}\t{1}\t{2}\n"u8,
            worldIndex,
            slot,
            generation);
        _ = program.WriteInput(request.AsUtf8());
        request.Destroy();
        var isSelected = IsSelected(
            entities,
            worldIndex,
            slot,
            generation);
        if (isSelected)
        {
            ClearSelection(ref entities);
        }

        entities.NextPollTime = default;
    }

    public static void RequestShow(
        ref GameEntities entities,
        int worldIndex,
        int slot,
        uint generation)
    {
        var isSelected = IsSelected(
            entities,
            worldIndex,
            slot,
            generation);
        if (!isSelected)
        {
            SelectEntity(
                ref entities,
                worldIndex,
                slot,
                generation);
        }

        entities.IsSelectionUntold = true;
        entities.IsShowUntold = true;
    }

    public static bool IsSelected(
        in GameEntities entities,
        int worldIndex,
        int slot,
        uint generation)
    {
        return entities.SelectionKind == GameEntitiesSelectionKind.Entity
            && entities.SelectedWorldIndex == worldIndex
            && entities.SelectedSlot == slot
            && entities.SelectedGeneration == generation;
    }

    public static void BeginShow(ref GameEntities entities)
    {
        entities.WasPageShown = entities.IsPageShown;
        entities.IsPageShown = false;
    }

    public static bool TryShowPage(ref GameEntities entities, int worldIndex)
    {
        if (entities.PageWorldIndex != worldIndex)
        {
            if (entities.WasPageShown || entities.IsPageShown)
            {
                return false;
            }

            SelectPage(ref entities, worldIndex);
        }

        entities.IsPageShown = true;
        return true;
    }

    public static void SelectPage(ref GameEntities entities, int worldIndex)
    {
        entities.PageWorldIndex = worldIndex;
        entities.FirstEntity = 0;
        entities.TotalEntities = 0;
        entities.PageEntities.Clear();
        entities.HasPage = false;
        entities.IsReadingPage = false;
        entities.NextPollTime = default;
    }

    public static void Search(ref GameEntities entities)
    {
        entities.FirstEntity = 0;
        entities.NextPollTime = default;
    }

    public static void SelectEntity(
        ref GameEntities entities,
        int worldIndex,
        int slot,
        uint generation)
    {
        ClearSelection(ref entities);
        entities.SelectedWorldIndex = worldIndex;
        entities.SelectedSlot = slot;
        entities.SelectedGeneration = generation;
        entities.SelectionKind = GameEntitiesSelectionKind.Entity;
        entities.NextPollTime = default;
    }

    public static void SelectSingleton(
        ref GameEntities entities,
        int worldIndex,
        int componentIndex)
    {
        ClearSelection(ref entities);
        entities.SelectedWorldIndex = worldIndex;
        entities.SelectedSingleton = componentIndex;
        entities.SelectionKind = GameEntitiesSelectionKind.Singleton;
        entities.NextPollTime = default;
    }

    public static void ClearSelection(ref GameEntities entities)
    {
        entities.SelectedWorldIndex = -1;
        entities.SelectedSlot = -1;
        entities.SelectedGeneration = 0;
        entities.SelectedSingleton = -1;
        entities.SelectionKind = GameEntitiesSelectionKind.None;
        entities.IsMissingSelection = false;
        entities.CanDestroySelection = false;
        entities.IsReadingSelection = false;
        entities.InspectedComponents.Clear();
        entities.InspectedFields.Clear();
        entities.InspectText.Clear();
        entities.IsSelectionUntold = true;
        entities.IsShowUntold = false;
    }

    public static bool TryReadLine(ref GameEntities entities, StringSpan line)
    {
        var utf8 = line.AsUtf8();
        if (utf8.SequenceEqual(WorldsBegin))
        {
            entities.Reading.Clear();
            return true;
        }

        if (utf8.SequenceEqual(WorldsEnd))
        {
            (entities.Shown, entities.Reading) = (entities.Reading, entities.Shown);
            entities.HasWorlds = true;
            entities.IsWaiting = false;
            return true;
        }

        if (utf8.StartsWith(WorldPrefix))
        {
            ReadWorld(ref entities, utf8[WorldPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(SystemPrefix))
        {
            ReadNamedItem(
                ref entities.Reading.Systems,
                entities.Reading.Text,
                utf8[SystemPrefix.Length..],
                false);
            return true;
        }

        if (utf8.StartsWith(SingletonPrefix))
        {
            ReadNamedItem(
                ref entities.Reading.Singletons,
                entities.Reading.Text,
                utf8[SingletonPrefix.Length..],
                false);
            return true;
        }

        if (utf8.StartsWith(TablePrefix))
        {
            ReadNamedItem(
                ref entities.Reading.Tables,
                entities.Reading.Text,
                utf8[TablePrefix.Length..],
                true);
            return true;
        }

        if (utf8.StartsWith(PageBeginPrefix))
        {
            ReadPageBegin(ref entities, utf8[PageBeginPrefix.Length..]);
            return true;
        }

        if (utf8.SequenceEqual(PageEnd))
        {
            entities.IsWaiting = false;
            return true;
        }

        if (utf8.StartsWith(RowPrefix))
        {
            ReadEntityRow(ref entities, utf8[RowPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(InspectBeginPrefix))
        {
            ReadInspectBegin(ref entities, utf8[InspectBeginPrefix.Length..]);
            return true;
        }

        if (utf8.SequenceEqual(InspectEnd))
        {
            entities.IsWaiting = false;
            return true;
        }

        if (utf8.StartsWith(ComponentPrefix))
        {
            ReadComponent(ref entities, utf8[ComponentPrefix.Length..]);
            return true;
        }

        if (utf8.StartsWith(FieldPrefix))
        {
            ReadField(ref entities, utf8[FieldPrefix.Length..]);
            return true;
        }

        if (utf8.SequenceEqual(SelectedNone))
        {
            ReadSelectedNone(ref entities);
            return true;
        }

        if (utf8.StartsWith(SelectedPrefix))
        {
            ReadSelected(ref entities, utf8[SelectedPrefix.Length..]);
            return true;
        }

        return false;
    }

    public static StringSpan GetInspectText(
        in GameEntities entities,
        int offset,
        int length)
    {
        return entities.InspectText.AsUtf8().Slice(offset, length);
    }

    private static void ReadWorld(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        ref var worlds = ref entities.Reading.Worlds;
        if (worlds.Count >= worlds.Capacity)
        {
            return;
        }

        _ = worlds.Add(default);
        ref var world = ref worlds[worlds.Count - 1];
        _ = TryReadInt(TakeField(ref fields), out world.WorldIndex);
        _ = TryReadInt(TakeField(ref fields), out world.SystemCount);
        _ = TryReadInt(TakeField(ref fields), out world.SingletonCount);
        _ = TryReadInt(TakeField(ref fields), out world.TableCount);
        _ = TryReadInt(TakeField(ref fields), out world.EntityCount);
        AppendText(
            entities.Reading.Text,
            fields,
            out world.NameOffset,
            out world.NameLength);
    }

    private static void ReadNamedItem(
        ref ArrayBounded<GameNamedItem> list,
        StringBounded buffer,
        ReadOnlySpan<byte> fields,
        bool hasCount)
    {
        if (list.Count >= list.Capacity)
        {
            return;
        }

        _ = list.Add(default);
        ref var item = ref list[list.Count - 1];
        _ = TryReadInt(TakeField(ref fields), out item.WorldIndex);
        _ = TryReadInt(TakeField(ref fields), out item.Index);
        if (hasCount)
        {
            _ = TryReadInt(TakeField(ref fields), out item.Count);
        }

        AppendText(
            buffer,
            fields,
            out item.NameOffset,
            out item.NameLength);
    }

    private static void ReadPageBegin(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        _ = TryReadInt(TakeField(ref fields), out var worldIndex);
        _ = TryReadInt(TakeField(ref fields), out var first);
        _ = TryReadInt(TakeField(ref fields), out var total);
        var lastFirst = Math.Max(0, total - 1) / GameEntities.EntitiesPerPage * GameEntities.EntitiesPerPage;
        var askedFirst = Math.Min(entities.FirstEntity, lastFirst);
        entities.IsReadingPage = worldIndex == entities.PageWorldIndex
            && first == askedFirst
            && fields.SequenceEqual(entities.Search.AsUtf8());
        if (!entities.IsReadingPage)
        {
            return;
        }

        entities.PageEntities.Clear();
        entities.HasPage = true;
        entities.FirstEntity = first;
        entities.TotalEntities = total;
    }

    private static void ReadEntityRow(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        if (!entities.IsReadingPage || entities.PageEntities.Count >= GameEntities.EntitiesPerPage)
        {
            return;
        }

        _ = entities.PageEntities.Add(default);
        ref var row = ref entities.PageEntities[entities.PageEntities.Count - 1];
        _ = TryReadInt(TakeField(ref fields), out row.Slot);
        if (TryReadLong(TakeField(ref fields), out var generation))
        {
            row.Generation = (uint)generation;
        }

        if (TryReadInt(TakeField(ref fields), out var isAlive))
        {
            row.IsAlive = isAlive != 0;
        }

        _ = TryReadInt(TakeField(ref fields), out row.ComponentCount);
        row.CanDestroy = TakeField(ref fields).SequenceEqual("1"u8);
    }

    private static void ReadInspectBegin(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        _ = TryReadInt(TakeField(ref fields), out var worldIndex);
        var kind = TakeField(ref fields);
        _ = TryReadInt(TakeField(ref fields), out var number);
        _ = TryReadLong(TakeField(ref fields), out var generation);
        var isSingleton = kind.SequenceEqual("singleton"u8);
        var isSelected = entities.SelectionKind switch
        {
            GameEntitiesSelectionKind.Entity => !isSingleton && number == entities.SelectedSlot && generation == entities.SelectedGeneration,
            GameEntitiesSelectionKind.Singleton => isSingleton && number == entities.SelectedSingleton,
            _ => false
        };
        entities.IsReadingSelection = isSelected && worldIndex == entities.SelectedWorldIndex;
        if (!entities.IsReadingSelection)
        {
            return;
        }

        entities.InspectedComponents.Clear();
        entities.InspectedFields.Clear();
        entities.InspectText.Clear();
        entities.IsMissingSelection = kind.SequenceEqual("missing"u8);
        entities.CanDestroySelection = TakeField(ref fields).SequenceEqual("1"u8);
    }

    private static void ReadComponent(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        if (!entities.IsReadingSelection || entities.InspectedComponents.Count >= GameEntities.MaximumComponentCount)
        {
            return;
        }

        _ = entities.InspectedComponents.Add(default);
        ref var component = ref entities.InspectedComponents[entities.InspectedComponents.Count - 1];
        _ = TryReadInt(TakeField(ref fields), out component.ComponentIndex);
        if (TryReadInt(TakeField(ref fields), out var isTag))
        {
            component.IsTag = isTag != 0;
        }

        if (TryReadInt(TakeField(ref fields), out var isRelationship))
        {
            component.IsRelationship = isRelationship != 0;
        }

        _ = TryReadInt(TakeField(ref fields), out component.TargetSlot);
        component.FirstField = entities.InspectedFields.Count;
        AppendText(
            entities.InspectText,
            fields,
            out component.NameOffset,
            out component.NameLength);
    }

    private static void ReadField(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        if (!entities.IsReadingSelection || entities.InspectedComponents.IsEmpty || entities.InspectedFields.Count >= GameEntities.MaximumFieldCount)
        {
            return;
        }

        var name = TakeField(ref fields);
        var value = fields;
        _ = entities.InspectedFields.Add(default);
        ref var field = ref entities.InspectedFields[entities.InspectedFields.Count - 1];
        AppendText(
            entities.InspectText,
            name,
            out field.NameOffset,
            out field.NameLength);
        AppendText(
            entities.InspectText,
            value,
            out field.ValueOffset,
            out field.ValueLength);
        ref var owner = ref entities.InspectedComponents[entities.InspectedComponents.Count - 1];
        owner.FieldCount++;
    }

    private static void ReadSelectedNone(ref GameEntities entities)
    {
        if (entities.IsSelectionUntold || entities.SelectionKind != GameEntitiesSelectionKind.Entity)
        {
            return;
        }

        ClearSelection(ref entities);
        entities.IsSelectionUntold = false;
    }

    private static void ReadSelected(ref GameEntities entities, ReadOnlySpan<byte> fields)
    {
        if (entities.IsSelectionUntold
            || !TryReadInt(TakeField(ref fields), out var worldIndex)
            || !TryReadInt(TakeField(ref fields), out var slot)
            || !TryReadLong(TakeField(ref fields), out var generation))
        {
            return;
        }

        var isSelected = IsSelected(
            entities,
            worldIndex,
            slot,
            (uint)generation);
        if (!isSelected)
        {
            SelectEntity(
                ref entities,
                worldIndex,
                slot,
                (uint)generation);
        }

        entities.IsSelectionUntold = false;
        entities.IsSelectedInGame = true;
    }

    private static void TellSelection(ref GameEntities entities, in ChildProgram program)
    {
        var request = Memory.LocalStack.CreateStringBounded(RequestCapacity);
        if (entities.SelectionKind == GameEntitiesSelectionKind.Entity)
        {
            _ = request.AppendFormat(
                "select\t{0}\t{1}\t{2}\n"u8,
                entities.SelectedWorldIndex,
                entities.SelectedSlot,
                entities.SelectedGeneration);
        }
        else
        {
            _ = request.Append("select\n"u8);
        }

        if (entities.IsShowUntold)
        {
            _ = request.Append("show\n"u8);
        }

        entities.IsSelectionUntold = program.WriteInput(request.AsUtf8()).IsError;
        entities.IsShowUntold &= entities.IsSelectionUntold;
        request.Destroy();
    }

    private static void AppendText(
        StringBounded buffer,
        ReadOnlySpan<byte> text,
        out int offset,
        out int length)
    {
        offset = buffer.Length;
        var room = buffer.Capacity - buffer.Length;
        length = Math.Min(text.Length, room);
        if (length > 0)
        {
            _ = buffer.Append(text[..length]);
        }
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

    private static bool TryReadLong(ReadOnlySpan<byte> text, out long value)
    {
        return Utf8.ReadInteger(text, out value) == text.Length && !text.IsEmpty;
    }
}
