// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public struct PluginList
{
    public const int MaximumCount = 16;

    private const int MaximumFileBytes = MaximumCount * (StringInline.MaximumLength + 2);

    private ArrayBounded<Plugin> _plugins;

    public readonly bool IsAlive => _plugins.IsAlive;

    public readonly int Count => IsAlive ? _plugins.Count : 0;

    public readonly bool HasInput
    {
        get
        {
            var hasInput = false;
            for (var i = 0; i < Count; i++)
            {
                hasInput |= _plugins[i].HasInput;
            }

            return hasInput;
        }
    }

    public static Result<PluginList> Load()
    {
        return Load(PluginLibrary.GameName);
    }

    public static Result<PluginList> Load(StringSpan hostName)
    {
        var list = default(PluginList);
        Span<byte> text = stackalloc byte[MaximumFileBytes];
        if (TargetPlatform.IsBrowser || !PluginLibrary.TryReadList(hostName, text, out var length))
        {
            return new Result<PluginList>(list);
        }

        if (length == MaximumFileBytes)
        {
            return CreateTooManyError();
        }

        list._plugins = ArrayBounded.Create<Plugin>(Memory.Allocator, MaximumCount);
        ReadOnlySpan<byte> names = text[..length];
        while (!names.IsEmpty)
        {
            var name = TakeLine(ref names);
            if (name.IsEmpty)
            {
                continue;
            }

            if (list._plugins.Count == MaximumCount)
            {
                list.Destroy();
                return CreateTooManyError();
            }

            var loaded = Plugin.Load(name);
            if (loaded.IsError)
            {
                list.Destroy();
                return loaded.Error;
            }

            _ = list._plugins.Add(loaded.Value);
        }

        return new Result<PluginList>(list);
    }

    public readonly bool HandleEvent(in InputEvent inputEvent, bool isUsed = false)
    {
        for (var i = 0; i < Count; i++)
        {
            isUsed |= _plugins[i].HandleEvent(inputEvent, isUsed);
        }

        return isUsed;
    }

    public readonly void Update(ref GameClock clock)
    {
        for (var i = 0; i < Count; i++)
        {
            _plugins[i].Update(ref clock);
        }
    }

    public readonly GpuViewport Show(ref GameClock clock)
    {
        return Show(default, ref clock);
    }

    public readonly GpuViewport Show(Plugin host, ref GameClock clock)
    {
        for (var i = 0; i < Count; i++)
        {
            _ = _plugins[i].Show(host, ref clock);
        }

        return Ui.FreeArea;
    }

    public void Destroy()
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            _plugins[i].Destroy();
        }

        _plugins.Destroy();
        this = default;
    }

    private static Error CreateTooManyError()
    {
        return new Error(ErrorCode.OutOfRange, "A game or a plugin starts at most 16 plugins."u8);
    }

    private static ReadOnlySpan<byte> TakeLine(ref ReadOnlySpan<byte> text)
    {
        var length = text.IndexOf((byte)'\n');
        var line = length < 0 ? text : text[..length];
        text = length < 0 ? default : text[(length + 1)..];
        return line.TrimEnd((byte)'\r');
    }
}
