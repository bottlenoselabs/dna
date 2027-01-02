// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class EntitiesPanel
{
    private static StudioUiPanelOptions SelectionOptions => new()
    {
        IsPadded = true
    };

    private static StudioUiPanelOptions ComponentOptions => new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    public static void Show(ref GameEntities entities, in GameRun run)
    {
        if (!run.IsRunning)
        {
            StudioUi.Text("Start a game with Play to see its entities."u8);
            return;
        }

        if (!entities.HasWorlds)
        {
            WaitingText.Show(run, "Waiting for worlds..."u8);
            return;
        }

        var worlds = entities.Shown.Worlds.AsSpan();
        if (worlds.IsEmpty)
        {
            StudioUi.Text("No worlds."u8);
            return;
        }

        GameEntitiesFunctions.BeginShow(ref entities);
        for (var i = 0; i < worlds.Length; i++)
        {
            Ui.PushId(i);
            ShowWorld(
                ref entities,
                run,
                worlds[i]);
            Ui.PopId();
        }

        ShowSelection(ref entities, run);
    }

    private static void ShowWorld(
        ref GameEntities entities,
        in GameRun run,
        in GameWorldSummary world)
    {
        var name = entities.Shown.GetText(world.NameOffset, world.NameLength);
        if (!StudioUi.BeginTreeRow(name))
        {
            return;
        }

        if (BeginCountedTreeRow(entities.Label, "Systems"u8, world.SystemCount))
        {
            ShowSystems(entities, world.WorldIndex);
            StudioUi.EndTreeRow();
        }

        if (BeginCountedTreeRow(entities.Label, "Singletons"u8, world.SingletonCount))
        {
            ShowSingletons(ref entities, world.WorldIndex);
            StudioUi.EndTreeRow();
        }

        if (BeginCountedTreeRow(entities.Label, "Tables"u8, world.TableCount))
        {
            ShowTables(entities, world.WorldIndex);
            StudioUi.EndTreeRow();
        }

        if (BeginCountedTreeRow(entities.Label, "Entities"u8, world.EntityCount))
        {
            ShowEntities(
                ref entities,
                run,
                world);
            StudioUi.EndTreeRow();
        }

        StudioUi.EndTreeRow();
    }

    private static void ShowSystems(in GameEntities entities, int worldIndex)
    {
        var systems = entities.Shown.Systems.AsSpan();
        for (var i = 0; i < systems.Length; i++)
        {
            ref readonly var system = ref systems[i];
            if (system.WorldIndex != worldIndex)
            {
                continue;
            }

            var name = entities.Shown.GetText(system.NameOffset, system.NameLength);
            Ui.PushId(system.Index);
            _ = StudioUi.TreeRow(name);
            Ui.PopId();
        }
    }

    private static void ShowSingletons(ref GameEntities entities, int worldIndex)
    {
        var singletons = entities.Shown.Singletons.AsSpan();
        for (var i = 0; i < singletons.Length; i++)
        {
            ref readonly var singleton = ref singletons[i];
            if (singleton.WorldIndex != worldIndex)
            {
                continue;
            }

            var name = entities.Shown.GetText(singleton.NameOffset, singleton.NameLength);
            var isSelected = entities.SelectionKind == GameEntitiesSelectionKind.Singleton
                && entities.SelectedWorldIndex == worldIndex
                && entities.SelectedSingleton == singleton.Index;
            var options = new StudioUiTreeRowOptions { IsSelected = isSelected };
            Ui.PushId(singleton.Index);
            if (StudioUi.TreeRow(name, options))
            {
                if (isSelected)
                {
                    GameEntitiesFunctions.ClearSelection(ref entities);
                }
                else
                {
                    GameEntitiesFunctions.SelectSingleton(
                        ref entities,
                        worldIndex,
                        singleton.Index);
                }
            }

            Ui.PopId();
        }
    }

    private static void ShowTables(in GameEntities entities, int worldIndex)
    {
        var tables = entities.Shown.Tables.AsSpan();
        for (var i = 0; i < tables.Length; i++)
        {
            ref readonly var table = ref tables[i];
            if (table.WorldIndex != worldIndex)
            {
                continue;
            }

            entities.Label.Clear();
            _ = entities.Label.AppendFormat("{0}"u8, table.Count);
            var name = entities.Shown.GetText(table.NameOffset, table.NameLength);
            var options = new StudioUiTreeRowOptions { Trailing = entities.Label };
            Ui.PushId(table.Index);
            _ = StudioUi.TreeRow(name, options);
            Ui.PopId();
        }
    }

    private static void ShowEntities(
        ref GameEntities entities,
        in GameRun run,
        in GameWorldSummary world)
    {
        if (!GameEntitiesFunctions.TryShowPage(ref entities, world.WorldIndex))
        {
            if (StudioUi.Button("Show Entities"u8))
            {
                GameEntitiesFunctions.SelectPage(ref entities, world.WorldIndex);
            }

            return;
        }

        var searchOptions = new StudioUiTextFieldOptions
        {
            Placeholder = "Number or component"u8,
            Icon = UiIcon.Search
        };
        var isSearchChanged = StudioUi.TextField(
            "##Search"u8,
            ref entities.Search,
            searchOptions);
        if (isSearchChanged)
        {
            GameEntitiesFunctions.Search(ref entities);
        }

        if (entities.HasPage && entities.TotalEntities == 0)
        {
            StudioUi.Text("No entities."u8);
        }

        if (entities.TotalEntities > GameEntities.EntitiesPerPage)
        {
            ShowPageButtons(ref entities, entities.TotalEntities);
        }

        var rows = entities.PageEntities.AsSpan();
        for (var i = 0; i < rows.Length; i++)
        {
            ShowEntityRow(
                ref entities,
                run,
                world,
                rows[i]);
        }
    }

    private static void ShowPageButtons(ref GameEntities entities, int count)
    {
        var previousOptions = new StudioUiButtonOptions { IsDisabled = entities.FirstEntity == 0 };
        if (StudioUi.Button(
            "Previous Page"u8,
            UiIcon.ChevronLeft,
            previousOptions))
        {
            entities.FirstEntity = Math.Max(0, entities.FirstEntity - GameEntities.EntitiesPerPage);
            entities.NextPollTime = default;
        }

        StudioUi.SameLine();
        var nextOptions = new StudioUiButtonOptions { IsDisabled = entities.FirstEntity + GameEntities.EntitiesPerPage >= count };
        if (StudioUi.Button(
            "Next Page"u8,
            UiIcon.ChevronRight,
            nextOptions))
        {
            entities.FirstEntity += GameEntities.EntitiesPerPage;
            entities.NextPollTime = default;
        }

        StudioUi.SameLine();
        StudioUi.Text(
            "{0} to {1} of {2}"u8,
            entities.FirstEntity + 1,
            Math.Min(entities.FirstEntity + GameEntities.EntitiesPerPage, count),
            count);
    }

    private static void ShowEntityRow(
        ref GameEntities entities,
        in GameRun run,
        in GameWorldSummary world,
        in GameEntityRow row)
    {
        var label = Memory.LocalStack.CreateStringBounded(32);
        _ = label.AppendFormat("#{0}"u8, row.Slot);
        if (!row.IsAlive)
        {
            _ = label.Append(", destroyed"u8);
        }

        entities.Label.Clear();
        _ = entities.Label.AppendFormat("{0}"u8, row.ComponentCount);
        var isSelected = GameEntitiesFunctions.IsSelected(
            entities,
            world.WorldIndex,
            row.Slot,
            row.Generation);
        var options = new StudioUiTreeRowOptions
        {
            IsSelected = isSelected,
            Trailing = entities.Label
        };
        Ui.PushId(row.Slot);
        if (StudioUi.TreeRow(label, options))
        {
            if (isSelected)
            {
                GameEntitiesFunctions.ClearSelection(ref entities);
            }
            else
            {
                GameEntitiesFunctions.SelectEntity(
                    ref entities,
                    world.WorldIndex,
                    row.Slot,
                    row.Generation);
            }
        }

        if (StudioUi.BeginContextMenu())
        {
            var showOptions = new StudioUiMenuItemOptions { IsDisabled = !run.IsPaused || !row.IsAlive };
            if (StudioUi.MenuItem("Show in Game"u8, showOptions))
            {
                GameEntitiesFunctions.RequestShow(
                    ref entities,
                    world.WorldIndex,
                    row.Slot,
                    row.Generation);
            }

            var destroyOptions = new StudioUiMenuItemOptions { IsDisabled = !row.CanDestroy };
            if (StudioUi.MenuItem("Destroy Entity"u8, destroyOptions))
            {
                GameEntitiesFunctions.RequestDestroy(
                    ref entities,
                    run.Program,
                    world.WorldIndex,
                    row.Slot,
                    row.Generation);
            }

            StudioUi.EndContextMenu();
        }

        Ui.PopId();
        label.Destroy();
    }

    private static void ShowSelection(ref GameEntities entities, in GameRun run)
    {
        if (entities.SelectionKind == GameEntitiesSelectionKind.None)
        {
            return;
        }

        if (entities.IsMissingSelection)
        {
            GameEntitiesFunctions.ClearSelection(ref entities);
            return;
        }

        entities.Label.Clear();
        if (entities.SelectionKind == GameEntitiesSelectionKind.Entity)
        {
            _ = entities.Label.AppendFormat("#{0}"u8, entities.SelectedSlot);
        }
        else
        {
            _ = entities.Label.Append("Singleton"u8);
        }

        if (!StudioUi.BeginPanel(entities.Label, SelectionOptions))
        {
            return;
        }

        if (entities.SelectionKind == GameEntitiesSelectionKind.Entity)
        {
            var showOptions = new StudioUiButtonOptions { IsDisabled = !run.IsPaused };
            if (StudioUi.Button(
                "Show in Game"u8,
                UiIcon.Camera,
                showOptions))
            {
                GameEntitiesFunctions.RequestShow(
                    ref entities,
                    entities.SelectedWorldIndex,
                    entities.SelectedSlot,
                    entities.SelectedGeneration);
            }

            StudioUi.SameLine();
            var destroyOptions = new StudioUiButtonOptions { IsDisabled = !entities.CanDestroySelection };
            if (StudioUi.Button(
                "Destroy Entity"u8,
                UiIcon.Delete,
                destroyOptions))
            {
                GameEntitiesFunctions.RequestDestroy(
                    ref entities,
                    run.Program,
                    entities.SelectedWorldIndex,
                    entities.SelectedSlot,
                    entities.SelectedGeneration);
                StudioUi.EndPanel();
                return;
            }
        }

        var components = entities.InspectedComponents.AsSpan();
        var fields = entities.InspectedFields.AsSpan();
        for (var i = 0; i < components.Length; i++)
        {
            ShowComponent(
                entities,
                components[i],
                fields);
        }

        StudioUi.EndPanel();
    }

    private static void ShowComponent(
        in GameEntities entities,
        in GameInspectedComponent component,
        ReadOnlySpan<GameInspectedField> fields)
    {
        var name = GameEntitiesFunctions.GetInspectText(entities, component.NameOffset, component.NameLength);
        if (component.IsTag)
        {
            if (StudioUi.BeginPanel(name))
            {
                StudioUi.EndPanel();
            }

            return;
        }

        Ui.PushId(component.ComponentIndex);
        if (StudioUi.BeginPanel(name, ComponentOptions))
        {
            if (component.IsRelationship)
            {
                StudioUi.Text("#{0}"u8, component.TargetSlot);
            }
            else
            {
                StudioUi.BeginForm();
                var end = component.FirstField + component.FieldCount;
                for (var i = component.FirstField; i < end; i++)
                {
                    ref readonly var field = ref fields[i];
                    StudioUi.Field(
                        GameEntitiesFunctions.GetInspectText(entities, field.NameOffset, field.NameLength),
                        GameEntitiesFunctions.GetInspectText(entities, field.ValueOffset, field.ValueLength));
                }

                StudioUi.EndForm();
            }

            StudioUi.EndPanel();
        }

        Ui.PopId();
    }

    private static bool BeginCountedTreeRow(
        StringBounded trailing,
        StringSpan label,
        int count)
    {
        trailing.Clear();
        _ = trailing.AppendFormat("{0}"u8, count);
        var options = new StudioUiTreeRowOptions { Trailing = trailing };
        return StudioUi.BeginTreeRow(label, options);
    }
}
