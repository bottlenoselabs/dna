// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct TestState
{
    public byte Kind;
    public int Count;
    public Entity Target;

    [NotState]
    public int Shown;

    private int _hidden;

    public void SetHidden(int value)
    {
        _hidden = value;
    }

    public readonly int GetHidden()
    {
        return _hidden;
    }
}
