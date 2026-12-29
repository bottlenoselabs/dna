// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int EntitiesPerPage = 16;
    private const int MaximumWorldCount = 16;
    private const int SearchCapacity = 64;

    private static void ShowEntities()
    {
        var worlds = State.Worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        if (count == 0)
        {
            EditorUi.Text("No worlds"u8);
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
                ref State.FirstEntities.AsSpan<int>()[i]);
            Ui.PopId();
        }

        var hidden = WorldList.Count - count;
        if (hidden > 0)
        {
            EditorUi.Text("and {0} more worlds"u8, hidden);
        }

        ShowSelection(worlds[..count]);
    }

    private static void ShowGoTo(ReadOnlySpan<World> worlds)
    {
        State.Label.Clear();
        WriteSelectedName(worlds);
        if (!EditorUi.BeginAutocomplete("Go to"u8, State.Label.AsUtf8()))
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

        EditorUi.EndAutocomplete();
    }

    private static bool GoToOption(
        World world,
        ReadOnlySpan<byte> name,
        int number,
        ReadOnlySpan<byte> kind)
    {
        State.Label.Clear();
        AppendName(State.Label, name, number);
        _ = State.Label.Append("##"u8);
        _ = State.Label.Append(kind);
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0} · "u8, world.Name);
        _ = State.Text.Append(kind);
        return EditorUi.AutocompleteOption(State.Label.AsUtf8(), State.Text.AsUtf8());
    }

    private static void WriteSelectedName(ReadOnlySpan<World> worlds)
    {
        if (State.SelectedWorld >= worlds.Length || !worlds[State.SelectedWorld].IsAlive)
        {
            return;
        }

        var world = worlds[State.SelectedWorld];
        var system = State.SelectedSystem - 1;
        var component = State.SelectedSingleton - 1;
        if (!State.SelectedEntity.IsNone)
        {
            EntityFields.Write(State.Label, State.SelectedEntity);
        }
        else if (system >= 0 && system < world.SystemCount)
        {
            AppendName(State.Label, world.GetSystemName(system), system);
        }
        else if (component >= 0 && world.HasSingleton(component))
        {
            AppendName(State.Label, world.GetComponentName(component), component);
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

        State.Label.Clear();
        _ = State.Label.AppendFormat("{0}"u8, world.Name);
        if (!EditorUi.BeginTreeRow(State.Label.AsUtf8()))
        {
            return;
        }

        if (BeginCountedTreeRow("Systems"u8, world.SystemCount))
        {
            ShowSystems(world, worldIndex);
            EditorUi.EndTreeRow();
        }

        if (BeginCountedTreeRow("Singletons"u8, CountSingletons(world)))
        {
            ShowSingletons(world, worldIndex);
            EditorUi.EndTreeRow();
        }

        if (BeginCountedTreeRow("Tables"u8, CountTables(world)))
        {
            ShowTables(world);
            EditorUi.EndTreeRow();
        }

        if (BeginCountedTreeRow("Entities"u8, world.Count))
        {
            ShowWorldEntities(
                world,
                worldIndex,
                ref firstEntity);
            EditorUi.EndTreeRow();
        }

        EditorUi.EndTreeRow();
    }

    private static bool BeginCountedTreeRow(ReadOnlySpan<byte> label, int count)
    {
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0}"u8, count);
        var options = new EditorUiTreeRowOptions
        {
            Trailing = State.Text.AsUtf8()
        };
        return EditorUi.BeginTreeRow(label, options);
    }

    private static void ShowSystems(World world, int worldIndex)
    {
        if (world.SystemCount == 0)
        {
            EditorUi.Text("No systems"u8);
            return;
        }

        for (var i = 0; i < world.SystemCount; i++)
        {
            State.Label.Clear();
            AppendName(State.Label, world.GetSystemName(i), i);
            var isSelected = State.SelectedWorld == worldIndex && State.SelectedSystem == i + 1;
            var options = new EditorUiTreeRowOptions
            {
                IsSelected = isSelected,
                Trailing = SystemPhaseFunctions.GetName(world.GetSystemPhase(i))
            };
            if (EditorUi.TreeRow(State.Label.AsUtf8(), options))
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
            State.Label.Clear();
            AppendName(State.Label, world.GetComponentName(component), component);
            var isSelected = State.SelectedWorld == worldIndex && State.SelectedSingleton == component + 1;
            var options = new EditorUiTreeRowOptions
            {
                IsSelected = isSelected
            };
            if (EditorUi.TreeRow(State.Label.AsUtf8(), options))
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
            EditorUi.Text("No singletons"u8);
        }
    }

    private static void Select(
        int worldIndex,
        int system,
        int singleton,
        Entity entity)
    {
        State.SelectedWorld = worldIndex;
        State.SelectedSystem = system;
        State.SelectedSingleton = singleton;
        State.SelectedEntity = entity;
    }

    private static void ForgetDestroyedEntities()
    {
        var worlds = State.Worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        if (!IsInAWorld(State.SelectedEntity, worlds[..count]))
        {
            State.SelectedEntity = default;
        }

        if (!IsInAWorld(State.EntityToDestroy, worlds[..count]))
        {
            State.EntityToDestroy = default;
        }
    }

    private static bool IsInAWorld(Entity entity, ReadOnlySpan<World> worlds)
    {
        foreach (var world in worlds)
        {
            if (world.TryGetRow(entity, out _, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static void ShowSelection(ReadOnlySpan<World> worlds)
    {
        var isNoneSelected = State.SelectedSystem == 0 && State.SelectedSingleton == 0 && State.SelectedEntity.IsNone;
        if (isNoneSelected || State.SelectedWorld >= worlds.Length)
        {
            return;
        }

        var world = worlds[State.SelectedWorld];
        if (!world.IsAlive)
        {
            return;
        }

        if (!State.SelectedEntity.IsNone)
        {
            ShowSelectedEntity(world);
            return;
        }

        var system = State.SelectedSystem - 1;
        var component = State.SelectedSingleton - 1;
        var isSystem = system >= 0 && system < world.SystemCount;
        if (!isSystem && !world.HasSingleton(component))
        {
            return;
        }

        State.Label.Clear();
        AppendName(State.Label, isSystem ? world.GetSystemName(system) : world.GetComponentName(component), isSystem ? system : component);
        if (!EditorUi.BeginPanel(State.Label.AsUtf8(), SelectionOptions))
        {
            return;
        }

        EditorUi.BeginForm();
        if (isSystem)
        {
            world.InspectSystem(system, EntityFields.Create<EditorFields>(State.Text));
        }
        else
        {
            world.InspectSingleton(component, EntityFields.Create<EditorFields>(State.Text));
        }

        EditorUi.EndForm();
        EditorUi.EndPanel();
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
        EditorUi.BeginTable();
        EditorUi.TableColumn("COMPONENTS"u8);
        EditorUi.TableColumnNumber("ENTITIES"u8, NumberColumnWidth);
        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            if (!IsShown(table))
            {
                continue;
            }

            EditorUi.TableRow();
            State.Label.Clear();
            AppendComponentNames(world, table);
            EditorUi.TableCell(State.Label.AsUtf8());
            EditorUi.TableCell("{0}"u8, table.Count);
        }

        EditorUi.EndTable();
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
            EditorUi.Text("No entities"u8);
            return;
        }

        var searchOptions = new EditorUiTextFieldOptions
        {
            Placeholder = "Search"u8,
            Icon = UiIcon.Search
        };
        _ = EditorUi.TextField(
            "##Search"u8,
            ref State.EntitySearch,
            searchOptions);
        var search = State.EntitySearch.AsUtf8();
        var count = search.IsEmpty ? world.Count : CountMatchingEntities(world, search);
        if (count == 0)
        {
            EditorUi.Text("No entities match"u8);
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
        State.Label.Clear();
        EntityFields.Write(State.Label, entity);
        return ContainsIgnoringCase(State.Label.AsUtf8(), search);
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
        var previousOptions = new EditorUiButtonOptions { IsDisabled = firstEntity == 0 };
        if (EditorUi.Button(
            "Previous Page"u8,
            UiIcon.ChevronLeft,
            previousOptions))
        {
            firstEntity = Math.Max(firstEntity - EntitiesPerPage, 0);
        }

        EditorUi.SameLine();
        var nextOptions = new EditorUiButtonOptions { IsDisabled = firstEntity + EntitiesPerPage >= count };
        if (EditorUi.Button(
            "Next Page"u8,
            UiIcon.ChevronRight,
            nextOptions))
        {
            firstEntity += EntitiesPerPage;
        }

        EditorUi.SameLine();
        EditorUi.Text(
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
        State.Label.Clear();
        EntityFields.Write(State.Label, entity);
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0}"u8, CountComponents(table));
        var isSelected = State.SelectedWorld == worldIndex && State.SelectedEntity == entity;
        var options = new EditorUiTreeRowOptions
        {
            IsSelected = isSelected,
            Trailing = State.Text.AsUtf8()
        };
        if (EditorUi.TreeRow(State.Label.AsUtf8(), options))
        {
            Select(
                worldIndex,
                0,
                0,
                isSelected ? default : entity);
        }

        if (EditorUi.BeginContextMenu())
        {
            Select(
                worldIndex,
                0,
                0,
                entity);
            if (EditorUi.MenuItem("Destroy Entity…"u8))
            {
                OpenDestroyDialog(entity);
            }

            EditorUi.EndContextMenu();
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
        if (!world.TryGetRow(State.SelectedEntity, out var table, out var row))
        {
            State.SelectedEntity = default;
            return;
        }

        State.Label.Clear();
        EntityFields.Write(State.Label, State.SelectedEntity);
        if (!EditorUi.BeginPanel(State.Label.AsUtf8(), SelectionOptions))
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

        EditorUi.EndPanel();
    }

    private static void ShowComponent(
        World world,
        EntityTable table,
        int component,
        int row)
    {
        State.Label.Clear();
        AppendName(State.Label, world.GetComponentName(component), component);
        if (EntityComponents.IsTag(component))
        {
            if (EditorUi.BeginPanel(State.Label.AsUtf8()))
            {
                EditorUi.EndPanel();
            }

            return;
        }

        if (!EditorUi.BeginPanel(State.Label.AsUtf8(), ComponentOptions))
        {
            return;
        }

        if (EntityComponents.IsRelationship(component))
        {
            State.Label.Clear();
            EntityFields.Write(State.Label, table.GetTarget(component, row));
            EditorUi.Text(State.Label.AsUtf8());
        }
        else
        {
            Ui.PushId(component);
            EditorUi.BeginForm();
            table.InspectComponent(
                component,
                row,
                EntityFields.Create<EditorFields>(State.Text));
            EditorUi.EndForm();
            Ui.PopId();
        }

        EditorUi.EndPanel();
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
                _ = State.Label.Append(", "u8);
            }

            AppendName(State.Label, world.GetComponentName(component), component);
            isFirst = false;
        }

        if (isFirst)
        {
            _ = State.Label.Append("no components"u8);
        }
    }

    private static void AppendName(
        StringBounded text,
        ReadOnlySpan<byte> name,
        int number)
    {
        _ = name.IsEmpty ? text.AppendFormat("#{0}"u8, number) : text.Append(name);
    }
}
