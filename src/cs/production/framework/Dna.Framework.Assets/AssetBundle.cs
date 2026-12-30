// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct AssetBundle
{
    private readonly int _number;

    internal AssetBundle(int number)
    {
        _number = number;
    }

    public bool IsAlive => Assets.IsBundleLoaded(_number);

    public void Destroy()
    {
        Assets.UnloadBundle(_number);
    }
}
