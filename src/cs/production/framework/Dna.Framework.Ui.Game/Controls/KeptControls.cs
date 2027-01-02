// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class KeptControls
{
    private static StringSpan Path => "controls.txt"u8;

    public static void Read(ref InputActionTable table)
    {
        if (!File.IsPlayerDataKept || File.IsSafeMode || !File.Exists(FileFolder.PlayerData, Path))
        {
            return;
        }

        Span<byte> text = stackalloc byte[InputActionText.MostBytes];
        var file = File.Open(FileFolder.PlayerData, Path);
        var read = file.Read(text, 0);
        file.Close();
        if (read.TryGetValue(out var length))
        {
            InputActionText.Read(ref table, text[..length]);
        }
    }

    public static void Write(in InputActionTable table)
    {
        if (!File.IsPlayerDataKept)
        {
            return;
        }

        var text = Memory.LocalStack.CreateStringBounded(InputActionText.MostBytes);
        InputActionText.Write(table, text);
        var replaced = File.Replace(FileFolder.PlayerData, Path, text.AsUtf8());
        text.Destroy();
        if (replaced.IsError)
        {
            Log.Warning("The next game won't have these controls: {0}"u8, replaced.Error);
        }
    }
}
