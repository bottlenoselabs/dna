// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct WorldState
{
    private const int ValueCapacity = 1024;
    private const int MaximumOwnerLength = 16;

    public readonly void WriteText(StringSpan name, ArrayDynamic<byte> text)
    {
        var value = Memory.LocalStack.CreateStringBounded(ValueCapacity);
        _ = value.AppendFormat("World {0} progressed {1} times\n"u8, name, _progressCount);
        _ = text.AddRange(value.AsUtf8());
        Span<int> components = stackalloc int[World.MaximumComponentCount];
        components = components[..ListStateByName(components)];
        for (var slot = 1; slot < _records.Count; slot++)
        {
            if (_records[slot].Row >= 0)
            {
                WriteEntity(
                    slot,
                    components,
                    value,
                    text);
            }
        }

        foreach (var component in components)
        {
            if (HasSingleton(component))
            {
                WriteData(
                    "Singleton "u8,
                    ReadDescriber(component),
                    (nint)_singletons[component].Address,
                    value,
                    text);
            }
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            if (system.Code.Describer.IsState)
            {
                WriteData(
                    "System "u8,
                    system.Code.Describer,
                    (nint)system.Data.Address,
                    value,
                    text);
            }
        }

        value.Destroy();
    }

    private readonly int ListStateByName(Span<int> components)
    {
        var count = 0;
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (!ReadDescriber(component).IsState)
            {
                continue;
            }

            var name = ReadDescriber(component).GetName().AsUtf8();
            var place = count++;
            while (place > 0 && ReadDescriber(components[place - 1]).GetName().AsUtf8().SequenceCompareTo(name) > 0)
            {
                components[place] = components[place - 1];
                place--;
            }

            components[place] = component;
        }

        return count;
    }

    private readonly void WriteEntity(
        int slot,
        ReadOnlySpan<int> components,
        StringBounded value,
        ArrayDynamic<byte> text)
    {
        ref readonly var record = ref _records[slot];
        ref readonly var table = ref _tables[record.Table];
        value.Clear();
        _ = value.AppendFormat("#{0} generation {1}, row {2} of #{3}'s table\n"u8, slot, record.Generation, record.Row, table.Entities.Block.AsSpan<Entity>()[0].Slot);
        _ = text.AddRange(value.AsUtf8());
        Span<byte> owner = stackalloc byte[MaximumOwnerLength];
        value.Clear();
        _ = value.AppendFormat("#{0} "u8, slot);
        value.AsUtf8().CopyTo(owner);
        owner = owner[..value.Length];
        foreach (var component in components)
        {
            if (!table.Mask.Has(component))
            {
                continue;
            }

            ref readonly var describer = ref ReadDescriber(component);
            if (!EntityComponents.IsTag(component) && !EntityComponents.IsRelationship(component))
            {
                var column = (nint)ReadColumnBlock(table, component).Address;
                WriteData(
                    owner,
                    describer,
                    column + ((nint)record.Row * EntityComponents.GetSize(component)),
                    value,
                    text);
                continue;
            }

            _ = text.AddRange(owner);
            _ = text.AddRange(describer.GetName().AsUtf8());
            if (EntityComponents.IsRelationship(component))
            {
                value.Clear();
                _ = value.Append(" "u8);
                EntityFields.Write(value, GetTargetOfTable(record.Table, component, record.Row));
                _ = text.AddRange(value.AsUtf8());
            }

            _ = text.AddRange("\n"u8);
        }
    }

    private static void WriteData(
        ReadOnlySpan<byte> owner,
        in EntityTypeFunctions describer,
        nint data,
        StringBounded value,
        ArrayDynamic<byte> text)
    {
        var start = text.Count;
        _ = text.AddRange(owner);
        _ = text.AddRange(describer.GetName().AsUtf8());
        WorldTextFields.SetOwner(text, start);
        value.Clear();
        _ = value.AppendFormat(" {0:x16}\n"u8, describer.Hash(data, 1));
        _ = text.AddRange(value.AsUtf8());
        describer.Inspect(data, EntityFields.CreateStateOnly<WorldTextFields>(value));
    }
}
