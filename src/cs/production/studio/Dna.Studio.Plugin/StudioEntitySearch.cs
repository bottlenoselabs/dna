// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Plugin;

public readonly ref struct StudioEntitySearch
{
    private readonly ReadOnlySpan<byte> _text;
    private readonly int _slot;
    private readonly bool _isNumber;

    public StudioEntitySearch(StringSpan text)
    {
        var trimmed = text.AsUtf8().Trim((byte)' ');
        _text = trimmed.StartsWith("#"u8) ? trimmed[1..] : trimmed;
        _isNumber = !_text.IsEmpty && Utf8.ReadInteger(_text, out _slot) == _text.Length;
    }

    public ReadOnlySpan<Entity> Find(World world, EntityTable table)
    {
        var entities = table.GetEntities();
        if (!_isNumber)
        {
            return _text.IsEmpty || HasComponent(world, table) ? entities : default;
        }

        for (var i = 0; i < entities.Length; i++)
        {
            if (entities[i].Slot == _slot)
            {
                return entities.Slice(i, 1);
            }
        }

        return default;
    }

    private bool HasComponent(World world, EntityTable table)
    {
        for (var component = 0; component < EntityComponents.Count; component++)
        {
            if (table.HasComponent(component) && Utf8.ContainsIgnoringCase(world.GetComponentName(component).AsUtf8(), _text))
            {
                return true;
            }
        }

        return false;
    }
}
