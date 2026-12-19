// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public static partial class InGameEditor
{
    private const int EntitiesPerPage = 4;
    private const int MaximumWorldCount = 16;

    private static MemoryBlock _firstEntities;
    private static MemoryBlock _worlds;

    public static void ShowEntities()
    {
        if (!_text.IsAlive || !Ui.CollapsingHeader("Entities"u8))
        {
            return;
        }

        Ui.Indent();
        var worlds = _worlds.AsSpan<World>();
        var count = WorldList.Read(worlds);
        if (count == 0)
        {
            Ui.Text("No worlds"u8);
        }

        for (var i = 0; i < count; i++)
        {
            Ui.PushId(i);
            ShowWorld(worlds[i], ref _firstEntities.AsSpan<int>()[i]);
            Ui.PopId();
        }

        var hidden = WorldList.Count - count;
        if (hidden > 0)
        {
            Ui.Text("and {0} more worlds"u8, hidden);
        }

        Ui.Unindent();
    }

    private static void ShowWorld(World world, ref int firstEntity)
    {
        if (!world.IsAlive)
        {
            return;
        }

        _label.Clear();
        _ = _label.AppendFormat("World: {0}"u8, world.Name);
        if (!Ui.CollapsingHeader(_label.AsUtf8()))
        {
            return;
        }

        Ui.Indent();
        Ui.Text("{0} entities"u8, world.Count);
        if (Ui.CollapsingHeader("Systems"u8))
        {
            Ui.Indent();
            ShowSystems(world);
            Ui.Unindent();
        }

        if (Ui.CollapsingHeader("Singletons"u8))
        {
            Ui.Indent();
            ShowSingletons(world);
            Ui.Unindent();
        }

        if (Ui.CollapsingHeader("Tables"u8))
        {
            Ui.Indent();
            ShowTables(world);
            Ui.Unindent();
        }

        if (Ui.CollapsingHeader("Entities"u8))
        {
            Ui.Indent();
            ShowWorldEntities(world, ref firstEntity);
            Ui.Unindent();
        }

        Ui.Unindent();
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
        var digits = 1;
        for (var i = 0; i < world.TableCount; i++)
        {
            digits = Math.Max(digits, CountDigits(world.GetTable(i).Count));
        }

        for (var i = 0; i < world.TableCount; i++)
        {
            var table = world.GetTable(i);
            if (table.Count == 0 && !HasComponents(table))
            {
                continue;
            }

            _label.Clear();
            for (var space = CountDigits(table.Count); space < digits; space++)
            {
                _ = _label.Append(" "u8);
            }

            _ = _label.AppendFormat("{0}  "u8, table.Count);
            AppendComponentNames(world, table);
            Ui.Text(_label.AsUtf8());
        }
    }

    private static int CountDigits(int number)
    {
        var digits = 1;
        while (number >= 10)
        {
            number /= 10;
            digits++;
        }

        return digits;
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

    private static void ShowWorldEntities(World world, ref int firstEntity)
    {
        var count = world.Count;
        if (count == 0)
        {
            Ui.Text("No entities"u8);
            return;
        }

        firstEntity = Math.Clamp(firstEntity, 0, Math.Max(count - 1, 0) / EntitiesPerPage * EntitiesPerPage);
        if (Ui.Button("Previous"u8))
        {
            firstEntity = Math.Max(firstEntity - EntitiesPerPage, 0);
        }

        Ui.SameLine();
        if (Ui.Button("Next"u8) && firstEntity + EntitiesPerPage < count)
        {
            firstEntity += EntitiesPerPage;
        }

        Ui.SameLine();
        Ui.Text(
            "{0} to {1} of {2}"u8,
            count == 0 ? 0 : firstEntity + 1,
            Math.Min(firstEntity + EntitiesPerPage, count),
            count);

        var skipped = 0;
        var shown = 0;
        for (var i = 0; i < world.TableCount && shown < EntitiesPerPage; i++)
        {
            var table = world.GetTable(i);
            var entities = table.GetEntities();
            if (skipped + entities.Length <= firstEntity)
            {
                skipped += entities.Length;
                continue;
            }

            for (var row = firstEntity - skipped; row < entities.Length && shown < EntitiesPerPage; row++)
            {
                ShowEntity(
                    world,
                    table,
                    entities[row],
                    row);
                shown++;
            }

            skipped = firstEntity;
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
