// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Assets
{
    public const int MaximumReloadCount = 8;

    private static AssetsSharedState* _sharedState;

    public static long ReloadCount
    {
        get
        {
            ref var state = ref SharedState;
            state.Lock.Enter();
            var count = state.ReloadCount;
            state.Lock.Exit();
            return count;
        }
    }

    private static ref AssetsSharedState SharedState
    {
        get
        {
            unsafe
            {
                if (_sharedState == null)
                {
                    _sharedState = Memory.GetSharedState<AssetsSharedState>("Assets"u8, out _);
                }

                return ref *_sharedState;
            }
        }
    }

    public static bool TryGetReload(long number, out AssetReload reload)
    {
        ref var state = ref SharedState;
        state.Lock.Enter();
        var isKept = number >= 1 && number <= state.ReloadCount && number > state.ReloadCount - MaximumReloadCount;
        reload = isKept ? state.Reloads[GetReloadIndex(number)] : default;
        state.Lock.Exit();
        return isKept;
    }

    public static void NoteReload(StringSpan path)
    {
        var reload = new AssetReload
        {
            Time = DateTime.Now,
            PathHash = Utf8.GetHashIgnoringCase(path.AsUtf8())
        };
        ref var state = ref SharedState;
        state.Lock.Enter();
        state.ReloadCount++;
        state.Reloads[GetReloadIndex(state.ReloadCount)] = reload;
        state.Lock.Exit();
        StudioConnection.TellReload(path);
    }

    private static int GetReloadIndex(long number)
    {
        return (int)(number % MaximumReloadCount);
    }
}
