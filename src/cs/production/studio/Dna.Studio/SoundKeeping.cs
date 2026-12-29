// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class SoundKeeping
{
    private const int MaximumOriginBytes = 64 * 1024;

    private static ReadOnlySpan<byte> SoundsFolder => "/assets/raw/sounds"u8;

    private static ReadOnlySpan<byte> RecipeExtension => ".sound.json"u8;

    private static ReadOnlySpan<byte> RecordingExtension => ".wav"u8;

    private static ReadOnlySpan<byte> OriginExtension => ".origin.json"u8;

    public static void Keep(ref SoundDraft draft, ReadOnlySpan<byte> project)
    {
        if (!draft.IsCooked || draft.IsBeingMade)
        {
            return;
        }

        draft.Result.Clear();
        var name = draft.Name.AsUtf8();
        if (!IsName(name))
        {
            _ = draft.Result.Append("Give the sound a name of the letters a to z, digits, - and _, such as jump."u8);
            return;
        }

        var game = GameListFunctions.GetName(project);
        var gameFolder = GameListFunctions.GetFolder(project);
        var folder = Memory.LocalStack.CreateStringBounded(gameFolder.Length + SoundsFolder.Length);
        _ = folder.Append(gameFolder);
        _ = folder.Append(SoundsFolder);
        if (Exists(folder.AsUtf8(), name, RecipeExtension) || Exists(folder.AsUtf8(), name, RecordingExtension))
        {
            _ = draft.Result.AppendFormat("{0} has a sound named {1}, and it's locked. Choose another name."u8, game, name);
        }
        else if (TryWrite(draft, folder.AsUtf8(), name))
        {
            _ = draft.Result.AppendFormat("Kept in {0}, as sounds/{1}.sound.json."u8, game, name);
        }

        folder.Destroy();
    }

    private static bool IsName(ReadOnlySpan<byte> name)
    {
        foreach (var character in name)
        {
            if (!char.IsAsciiLetterLower((char)character) && !char.IsAsciiDigit((char)character) && character is not ((byte)'-' or (byte)'_'))
            {
                return false;
            }
        }

        return !name.IsEmpty;
    }

    private static bool TryWrite(
        in SoundDraft draft,
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> name)
    {
        var created = Files.CreateFolder(FileFolder.System, folder);
        if (created.IsError)
        {
            _ = draft.Result.Append(created.Error);
            return false;
        }

        var origin = StringBounded.Create(Memory.Allocator, MaximumOriginBytes);
        WriteOrigin(draft, origin);
        var originPath = CreatePath(
            folder,
            name,
            OriginExtension);
        var recipePath = CreatePath(
            folder,
            name,
            RecipeExtension);
        var isWritten = TryReplace(draft, originPath.AsUtf8(), origin.AsUtf8())
            && TryReplace(draft, recipePath.AsUtf8(), draft.Recipe.AsUtf8());
        recipePath.Destroy();
        originPath.Destroy();
        origin.Destroy();
        return isWritten;
    }

    private static void WriteOrigin(in SoundDraft draft, StringBounded origin)
    {
        _ = origin.Append("{\n  \"prompt\": \""u8);
        _ = JsonFunctions.AppendEscaped(origin, draft.Prompt.AsUtf8());
        _ = origin.Append("\",\n  \"service\": \"Claude Code\",\n  \"model\": \""u8);
        _ = JsonFunctions.AppendEscaped(origin, draft.Model.AsUtf8());
        _ = origin.AppendFormat("\",\n  \"date\": \"{0:yyyy-MM-dd}\",\n"u8, DateTime.Now);
        _ = origin.AppendFormat("  \"hash\": \"{0:x16}\"\n"u8, Utf8.GetHash(draft.Recipe.AsUtf8()));
        _ = origin.Append("}\n"u8);
    }

    private static bool Exists(
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> extension)
    {
        var path = CreatePath(
            folder,
            name,
            extension);
        var exists = Files.Exists(FileFolder.System, path.AsUtf8());
        path.Destroy();
        return exists;
    }

    private static bool TryReplace(
        in SoundDraft draft,
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> bytes)
    {
        var written = Files.Replace(FileFolder.System, path, bytes);
        if (written.IsError)
        {
            _ = draft.Result.Append(written.Error);
        }

        return !written.IsError;
    }

    private static StringBounded CreatePath(
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> extension)
    {
        var path = StringBounded.Create(Memory.Allocator, folder.Length + 1 + name.Length + extension.Length);
        _ = path.Append(folder);
        _ = path.Append("/"u8);
        _ = path.Append(name);
        _ = path.Append(extension);
        return path;
    }
}
