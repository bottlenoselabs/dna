// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class GameUi
{
    private static GameUiScreen* _screen;

    internal static ref GameUiScreen Screen
    {
        get
        {
            unsafe
            {
                if (_screen == null)
                {
                    _screen = Memory.GetSharedState<GameUiScreen>("GameUi"u8, out _);
                }

                return ref *_screen;
            }
        }
    }

    public static void Shutdown()
    {
        ref var screen = ref Screen;
        screen.Hint.Destroy();
        screen.OtherHint.Destroy();
        screen = default;
    }
}
