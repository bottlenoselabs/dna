// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public static class Inspector
{
    private const int TextCapacity = 2048;
    private const int LabelCapacity = 256;
    private const int EntitiesPerPage = 4;

    private static StringFixed _text;
    private static StringFixed _label;
    private static bool _isShown;
    private static int _firstEntity;

    public static bool IsShown => _isShown;

    public static Result Initialize()
    {
        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the inspector."u8);
        }

        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
        _label = StringFixed.Create(Memory.Allocator, LabelCapacity);
        if (!_text.IsAlive || !_label.IsAlive)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the inspector."u8);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        _text.Destroy();
        _text = default;
        _label.Destroy();
        _label = default;
        _isShown = false;
        _firstEntity = 0;
    }

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (inputEvent.Type != InputEventType.KeyDown || inputEvent.Key != Key.F1)
        {
            return false;
        }

        _isShown = !_isShown;
        return true;
    }

    public static void Show(
        World world,
        in UiWindowOptions options)
    {
        if (!_isShown || !_text.IsAlive || !world.IsAlive || !Ui.BeginWindow("Inspector (F1)"u8, options))
        {
            return;
        }

        Ui.Text("World {0}, {1} entities"u8, world.Name, world.Count);
        if (Ui.CollapsingHeader("Systems"u8))
        {
            ShowSystems(world);
        }

        if (Ui.CollapsingHeader("Singletons"u8))
        {
            ShowSingletons(world);
        }

        if (Ui.CollapsingHeader("Tables"u8))
        {
            ShowTables(world);
        }

        if (Ui.CollapsingHeader("Entities"u8))
        {
            ShowEntities(world);
        }

        Ui.EndWindow();
    }

    private static void ShowSystems(World world)
    {
        if (world.SystemCount == 0)
        {
            Ui.Text("No systems"u8);
            return;
        }

        for (var i = 0; i < world.SystemCount; i++)
        {
            _label.Clear();
            _ = _label.Append(GetPhaseName(world.GetSystemPhase(i)));
            _ = _label.Append("  "u8);
            AppendName(_label, world.GetSystemName(i), i);
            Ui.Text(_label.AsUtf8());
            _text.Clear();
            world.DescribeSystem(i, new EntityFields(_text));
            ShowFields();
        }
    }

    private static void ShowSingletons(World world)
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
            Ui.Text(_label.AsUtf8());
            _text.Clear();
            world.DescribeSingleton(component, new EntityFields(_text));
            ShowFields();
        }

        if (isEmpty)
        {
            Ui.Text("No singletons"u8);
        }
    }

    private static void ShowTables(World world)
    {
        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            _label.Clear();
            _ = _label.AppendFormat("{0}  "u8, table.Count);
            AppendComponentNames(world, table);
            Ui.Text(_label.AsUtf8());
        }
    }

    private static void ShowEntities(World world)
    {
        var count = world.Count;
        if (count == 0)
        {
            Ui.Text("No entities"u8);
            return;
        }

        _firstEntity = Math.Clamp(_firstEntity, 0, Math.Max(count - 1, 0) / EntitiesPerPage * EntitiesPerPage);
        if (Ui.Button("Previous"u8))
        {
            _firstEntity = Math.Max(_firstEntity - EntitiesPerPage, 0);
        }

        Ui.SameLine();
        if (Ui.Button("Next"u8) && _firstEntity + EntitiesPerPage < count)
        {
            _firstEntity += EntitiesPerPage;
        }

        Ui.SameLine();
        Ui.Text(
            "{0} to {1} of {2}"u8,
            count == 0 ? 0 : _firstEntity + 1,
            Math.Min(_firstEntity + EntitiesPerPage, count),
            count);

        var skipped = 0;
        var shown = 0;
        for (var i = 0; i < world.TableCount && shown < EntitiesPerPage; i++)
        {
            var table = world.GetTable(i);
            var entities = table.GetEntities();
            if (skipped + entities.Length <= _firstEntity)
            {
                skipped += entities.Length;
                continue;
            }

            for (var row = _firstEntity - skipped; row < entities.Length && shown < EntitiesPerPage; row++)
            {
                ShowEntity(
                    world,
                    table,
                    entities[row],
                    row);
                shown++;
            }

            skipped = _firstEntity;
        }
    }

    private static void ShowEntity(
        World world,
        EntityTable table,
        Entity entity,
        int row)
    {
        Ui.Separator();
        _label.Clear();
        EntityFields.Write(_label, entity);
        Ui.Text(_label.AsUtf8());
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!table.HasComponent(component))
            {
                continue;
            }

            _label.Clear();
            _ = _label.Append("  "u8);
            AppendName(_label, world.GetComponentName(component), component);
            if (EntityComponents.IsRelationship(component))
            {
                _ = _label.Append("  "u8);
                EntityFields.Write(_label, table.GetTarget(component, row));
            }

            Ui.Text(_label.AsUtf8());
            if (EntityComponents.IsRelationship(component) || EntityComponents.IsTag(component))
            {
                continue;
            }

            _text.Clear();
            table.DescribeComponent(
                component,
                row,
                new EntityFields(_text));
            ShowFields();
        }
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
            Ui.Text("    {0}"u8, line);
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

    private static ReadOnlySpan<byte> GetPhaseName(SystemPhase phase)
    {
        return phase switch
        {
            SystemPhase.OnLoad => "OnLoad"u8,
            SystemPhase.PostLoad => "PostLoad"u8,
            SystemPhase.PreUpdate => "PreUpdate"u8,
            SystemPhase.OnUpdate => "OnUpdate"u8,
            SystemPhase.OnValidate => "OnValidate"u8,
            SystemPhase.PostUpdate => "PostUpdate"u8,
            SystemPhase.PreStore => "PreStore"u8,
            _ => "OnStore"u8
        };
    }
}
