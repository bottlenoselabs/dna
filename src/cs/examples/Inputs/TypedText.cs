// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct TypedText
{
    public const int CharactersPerRow = 64;
    public const int RowCount = 16;

    private ArrayBoundedInline<int, TypedCharacters> _characters;

    public void Add(int character)
    {
        ref var characters = ref _characters;
        if (characters.Count == characters.Capacity)
        {
            RemoveFirstRow();
        }

        _ = characters.Add(character);
    }

    public void RemoveLast()
    {
        if (!_characters.IsEmpty)
        {
            _characters.RemoveAt(_characters.Count - 1);
        }
    }

    public readonly void Draw(Vector2 position, MemoryAllocatorLinearCpu memory)
    {
        if (_characters.IsEmpty)
        {
            Ui.AddText(position, "Type or paste something"u8, Ui.Colors.TextMuted);
            return;
        }

        var text = memory.CreateStringBounded((_characters.Count * EventText.MostBytesPerCharacter) + RowCount);
        for (var i = 0; i < _characters.Count; i++)
        {
            if (i > 0 && i % CharactersPerRow == 0)
            {
                _ = text.Append("\n"u8);
            }

            EventText.AppendCharacter(text, _characters[i]);
        }

        Ui.AddText(
            position,
            text,
            UiTextStyle.Value,
            Ui.Colors.Text);
    }

    private void RemoveFirstRow()
    {
        for (var i = 0; i < CharactersPerRow; i++)
        {
            _characters.RemoveAt(0);
        }
    }
}
