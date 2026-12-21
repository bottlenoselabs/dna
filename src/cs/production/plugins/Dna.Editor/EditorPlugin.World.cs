// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int EntitiesPerPage = 16;
    private const int MaximumWorldCount = 16;
    private const int SearchCapacity = 64;

    private static MemoryBlock _firstEntities;
    private static MemoryBlock _worlds;
    private static int _selectedWorld;
    private static int _selectedSystem;
    private static int _selectedSingleton;
    private static Entity _selectedEntity;
    private static StringFixed _entitySearch;

    private static void ShowEntities()
    {
        if (!_text.IsAlive || !Ui.BeginPanel("ENTITIES"u8, SubsectionOptions))
        {
            return;
        }

        var worlds = _worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        if (count == 0)
        {
            Ui.Text("No worlds"u8);
        }
        else
        {
            ShowGoTo(worlds[..count]);
        }

        for (var i = 0; i < count; i++)
        {
            Ui.PushId(i);
            ShowWorld(
                worlds[i],
                i,
                ref _firstEntities.AsSpan<int>()[i]);
            Ui.PopId();
        }

        var hidden = WorldList.Count - count;
        if (hidden > 0)
        {
            Ui.Text("and {0} more worlds"u8, hidden);
        }

        ShowSelection(worlds[..count]);
        Ui.EndPanel();
    }

    private static void ShowGoTo(ReadOnlySpan<World> worlds)
    {
        _label.Clear();
        WriteSelectedName(worlds);
        if (!Ui.BeginAutocomplete("Go to"u8, _label.AsUtf8()))
        {
            return;
        }

        for (var worldIndex = 0; worldIndex < worlds.Length; worldIndex++)
        {
            var world = worlds[worldIndex];
            if (!world.IsAlive)
            {
                continue;
            }

            Ui.PushId(worldIndex);
            for (var system = 0; system < world.SystemCount; system++)
            {
                if (GoToOption(world, world.GetSystemName(system), system, "system"u8))
                {
                    Select(
                        worldIndex,
                        system + 1,
                        0,
                        default);
                }
            }

            for (var component = 0; component < EntityComponents.Count; component++)
            {
                if (world.HasSingleton(component) && GoToOption(world, world.GetComponentName(component), component, "singleton"u8))
                {
                    Select(
                        worldIndex,
                        0,
                        component + 1,
                        default);
                }
            }

            Ui.PopId();
        }

        Ui.EndAutocomplete();
    }

    private static bool GoToOption(
        World world,
        ReadOnlySpan<byte> name,
        int number,
        ReadOnlySpan<byte> kind)
    {
        _label.Clear();
        AppendName(_label, name, number);
        _ = _label.Append("##"u8);
        _ = _label.Append(kind);
        _text.Clear();
        _ = _text.AppendFormat("{0} · "u8, world.Name);
        _ = _text.Append(kind);
        return Ui.AutocompleteOption(_label.AsUtf8(), _text.AsUtf8());
    }

    private static void WriteSelectedName(ReadOnlySpan<World> worlds)
    {
        if (_selectedWorld >= worlds.Length || !worlds[_selectedWorld].IsAlive)
        {
            return;
        }

        var world = worlds[_selectedWorld];
        var system = _selectedSystem - 1;
        var component = _selectedSingleton - 1;
        if (!_selectedEntity.IsNone)
        {
            EntityFields.Write(_label, _selectedEntity);
        }
        else if (system >= 0 && system < world.SystemCount)
        {
            AppendName(_label, world.GetSystemName(system), system);
        }
        else if (component >= 0 && world.HasSingleton(component))
        {
            AppendName(_label, world.GetComponentName(component), component);
        }
    }

    private static void ShowWorld(
        World world,
        int worldIndex,
        ref int firstEntity)
    {
        if (!world.IsAlive)
        {
            return;
        }

        _label.Clear();
        _ = _label.AppendFormat("{0}"u8, world.Name);
        if (!Ui.BeginTreeRow(_label.AsUtf8()))
        {
            return;
        }

        if (BeginCountedTreeRow("Systems"u8, world.SystemCount))
        {
            ShowSystems(world, worldIndex);
            Ui.EndTreeRow();
        }

        if (BeginCountedTreeRow("Singletons"u8, CountSingletons(world)))
        {
            ShowSingletons(world, worldIndex);
            Ui.EndTreeRow();
        }

        if (BeginCountedTreeRow("Tables"u8, CountTables(world)))
        {
            ShowTables(world);
            Ui.EndTreeRow();
        }

        if (BeginCountedTreeRow("Entities"u8, world.Count))
        {
            ShowWorldEntities(
                world,
                worldIndex,
                ref firstEntity);
            Ui.EndTreeRow();
        }

        Ui.EndTreeRow();
    }

    private static bool BeginCountedTreeRow(ReadOnlySpan<byte> label, int count)
    {
        _text.Clear();
        _ = _text.AppendFormat("{0}"u8, count);
        var options = new UiTreeRowOptions
        {
            Trailing = _text.AsUtf8()
        };
        return Ui.BeginTreeRow(label, options);
    }

    private static void ShowSystems(World world, int worldIndex)
    {
        if (world.SystemCount == 0)
        {
            Ui.Text("No systems"u8);
            return;
        }

        for (var i = 0; i < world.SystemCount; i++)
        {
            _label.Clear();
            AppendName(_label, world.GetSystemName(i), i);
            var isSelected = _selectedWorld == worldIndex && _selectedSystem == i + 1;
            var options = new UiTreeRowOptions
            {
                IsSelected = isSelected,
                Trailing = SystemPhaseFunctions.GetName(world.GetSystemPhase(i))
            };
            if (Ui.TreeRow(_label.AsUtf8(), options))
            {
                Select(
                    worldIndex,
                    isSelected ? 0 : i + 1,
                    0,
                    default);
            }
        }
    }

    private static void ShowSingletons(World world, int worldIndex)
    {
        var isEmpty = true;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!world.HasSingleton(component))
            {
                continue;
            }

            isEmpty = false;
            _label.Clear();
            AppendName(_label, world.GetComponentName(component), component);
            var isSelected = _selectedWorld == worldIndex && _selectedSingleton == component + 1;
            var options = new UiTreeRowOptions
            {
                IsSelected = isSelected
            };
            if (Ui.TreeRow(_label.AsUtf8(), options))
            {
                Select(
                    worldIndex,
                    0,
                    isSelected ? 0 : component + 1,
                    default);
            }
        }

        if (isEmpty)
        {
            Ui.Text("No singletons"u8);
        }
    }

    private static void Select(
        int worldIndex,
        int system,
        int singleton,
        Entity entity)
    {
        _selectedWorld = worldIndex;
        _selectedSystem = system;
        _selectedSingleton = singleton;
        _selectedEntity = entity;
    }

    private static void ShowSelection(ReadOnlySpan<World> worlds)
    {
        var isNoneSelected = _selectedSystem == 0 && _selectedSingleton == 0 && _selectedEntity.IsNone;
        if (isNoneSelected || _selectedWorld >= worlds.Length)
        {
            return;
        }

        var world = worlds[_selectedWorld];
        if (!world.IsAlive)
        {
            return;
        }

        if (!_selectedEntity.IsNone)
        {
            ShowSelectedEntity(world);
            return;
        }

        _label.Clear();
        _text.Clear();
        if (_selectedSystem > 0)
        {
            var system = _selectedSystem - 1;
            if (system >= world.SystemCount)
            {
                return;
            }

            AppendName(_label, world.GetSystemName(system), system);
            world.DescribeSystem(system, new EntityFields(_text));
        }
        else
        {
            var component = _selectedSingleton - 1;
            if (!world.HasSingleton(component))
            {
                return;
            }

            AppendName(_label, world.GetComponentName(component), component);
            world.DescribeSingleton(component, new EntityFields(_text));
        }

        if (Ui.BeginPanel(_label.AsUtf8(), SelectionOptions))
        {
            ShowFields();
            Ui.EndPanel();
        }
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
            count += IsShown(world.GetTable(i)) ? 1 : 0;
        }

        return count;
    }

    private static bool IsShown(EntityTable table)
    {
        return table.Count > 0 || HasComponents(table);
    }

    private static void ShowTables(World world)
    {
        Ui.BeginTable();
        Ui.TableColumn("COMPONENTS"u8);
        Ui.TableColumnNumber("ENTITIES"u8, NumberColumnWidth);
        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            if (!IsShown(table))
            {
                continue;
            }

            Ui.TableRow();
            _label.Clear();
            AppendComponentNames(world, table);
            Ui.TableCell(_label.AsUtf8());
            Ui.TableCell("{0}"u8, table.Count);
        }

        Ui.EndTable();
    }

    private static bool HasComponents(EntityTable table)
    {
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (table.HasComponent(component))
            {
                return true;
            }
        }

        return false;
    }

    private static void ShowWorldEntities(
        World world,
        int worldIndex,
        ref int firstEntity)
    {
        if (world.Count == 0)
        {
            Ui.Text("No entities"u8);
            return;
        }

        var searchOptions = new UiTextFieldOptions
        {
            Placeholder = "Search"u8,
            Icon = UiIcon.Search
        };
        _ = Ui.TextField(
            "##Search"u8,
            ref _entitySearch,
            searchOptions);
        var search = _entitySearch.AsUtf8();
        var count = search.IsEmpty ? world.Count : CountMatchingEntities(world, search);
        if (count == 0)
        {
            Ui.Text("No entities match"u8);
            return;
        }

        firstEntity = Math.Clamp(firstEntity, 0, Math.Max(count - 1, 0) / EntitiesPerPage * EntitiesPerPage);
        ShowPageButtons(ref firstEntity, count);
        var lastEntity = firstEntity + EntitiesPerPage;
        var index = 0;
        for (var i = 0; i < world.TableCount && index < lastEntity; i++)
        {
            var table = world.GetTable(i);
            var entities = table.GetEntities();
            var isTableMatch = search.IsEmpty || IsTableMatch(world, table, search);
            if (isTableMatch && index + entities.Length <= firstEntity)
            {
                index += entities.Length;
                continue;
            }

            for (var row = 0; row < entities.Length && index < lastEntity; row++)
            {
                if (!isTableMatch && !IsEntityMatch(entities[row], search))
                {
                    continue;
                }

                if (index >= firstEntity)
                {
                    ShowEntityRow(
                        table,
                        entities[row],
                        worldIndex);
                }

                index++;
            }
        }
    }

    private static int CountMatchingEntities(World world, ReadOnlySpan<byte> search)
    {
        var count = 0;
        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            var entities = table.GetEntities();
            if (IsTableMatch(world, table, search))
            {
                count += entities.Length;
                continue;
            }

            foreach (var entity in entities)
            {
                count += IsEntityMatch(entity, search) ? 1 : 0;
            }
        }

        return count;
    }

    private static bool IsTableMatch(
        World world,
        EntityTable table,
        ReadOnlySpan<byte> search)
    {
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (table.HasComponent(component) && ContainsIgnoringCase(world.GetComponentName(component), search))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsEntityMatch(Entity entity, ReadOnlySpan<byte> search)
    {
        _label.Clear();
        EntityFields.Write(_label, entity);
        return ContainsIgnoringCase(_label.AsUtf8(), search);
    }

    private static bool ContainsIgnoringCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> part)
    {
        for (var start = 0; start + part.Length <= text.Length; start++)
        {
            var isMatch = true;
            for (var i = 0; i < part.Length && isMatch; i++)
            {
                isMatch = ToLowerAscii(text[start + i]) == ToLowerAscii(part[i]);
            }

            if (isMatch)
            {
                return true;
            }
        }

        return false;
    }

    private static byte ToLowerAscii(byte value)
    {
        return value is >= (byte)'A' and <= (byte)'Z' ? (byte)(value + ('a' - 'A')) : value;
    }

    private static void ShowPageButtons(ref int firstEntity, int count)
    {
        var previousOptions = new UiButtonOptions { IsDisabled = firstEntity == 0 };
        if (Ui.Button(
            "Previous Page"u8,
            UiIcon.ChevronLeft,
            previousOptions))
        {
            firstEntity = Math.Max(firstEntity - EntitiesPerPage, 0);
        }

        Ui.SameLine();
        var nextOptions = new UiButtonOptions { IsDisabled = firstEntity + EntitiesPerPage >= count };
        if (Ui.Button(
            "Next Page"u8,
            UiIcon.ChevronRight,
            nextOptions))
        {
            firstEntity += EntitiesPerPage;
        }

        Ui.SameLine();
        Ui.Text(
            "{0} to {1} of {2}"u8,
            firstEntity + 1,
            Math.Min(firstEntity + EntitiesPerPage, count),
            count);
    }

    private static void ShowEntityRow(
        EntityTable table,
        Entity entity,
        int worldIndex)
    {
        _label.Clear();
        EntityFields.Write(_label, entity);
        _text.Clear();
        _ = _text.AppendFormat("{0}"u8, CountComponents(table));
        var isSelected = _selectedWorld == worldIndex && _selectedEntity == entity;
        var options = new UiTreeRowOptions
        {
            IsSelected = isSelected,
            Trailing = _text.AsUtf8()
        };
        if (Ui.TreeRow(_label.AsUtf8(), options))
        {
            Select(
                worldIndex,
                0,
                0,
                isSelected ? default : entity);
        }

        if (Ui.BeginContextMenu())
        {
            Select(
                worldIndex,
                0,
                0,
                entity);
            if (Ui.MenuItem("Destroy Entity…"u8))
            {
                OpenDestroyDialog(entity);
            }

            Ui.EndContextMenu();
        }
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

    private static void ShowSelectedEntity(World world)
    {
        if (!world.TryGetRow(_selectedEntity, out var table, out var row))
        {
            _selectedEntity = default;
            return;
        }

        _label.Clear();
        EntityFields.Write(_label, _selectedEntity);
        if (!Ui.BeginPanel(_label.AsUtf8(), SelectionOptions))
        {
            return;
        }

        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (table.HasComponent(component))
            {
                ShowComponent(
                    world,
                    table,
                    component,
                    row);
            }
        }

        Ui.EndPanel();
    }

    private static void ShowComponent(
        World world,
        EntityTable table,
        int component,
        int row)
    {
        _label.Clear();
        AppendName(_label, world.GetComponentName(component), component);
        if (EntityComponents.IsTag(component))
        {
            if (Ui.BeginPanel(_label.AsUtf8()))
            {
                Ui.EndPanel();
            }

            return;
        }

        if (!Ui.BeginPanel(_label.AsUtf8(), ComponentOptions))
        {
            return;
        }

        if (EntityComponents.IsRelationship(component))
        {
            _label.Clear();
            EntityFields.Write(_label, table.GetTarget(component, row));
            Ui.Text(_label.AsUtf8());
        }
        else
        {
            _text.Clear();
            table.DescribeComponent(
                component,
                row,
                new EntityFields(_text));
            ShowFields();
        }

        Ui.EndPanel();
    }

    private static void AppendComponentNames(
        World world,
        EntityTable table)
    {
        var isFirst = true;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!table.HasComponent(component))
            {
                continue;
            }

            if (!isFirst)
            {
                _ = _label.Append(", "u8);
            }

            AppendName(_label, world.GetComponentName(component), component);
            isFirst = false;
        }

        if (isFirst)
        {
            _ = _label.Append("no components"u8);
        }
    }

    private static void ShowFields()
    {
        var fields = _text.AsUtf8();
        while (!fields.IsEmpty)
        {
            var end = fields.IndexOf((byte)'\n');
            var line = end < 0 ? fields : fields[..end];
            Ui.Text(line);
            fields = end < 0 ? default : fields[(end + 1)..];
        }
    }

    private static void AppendName(
        StringFixed text,
        ReadOnlySpan<byte> name,
        int number)
    {
        _ = name.IsEmpty ? text.AppendFormat("#{0}"u8, number) : text.Append(name);
    }
}
