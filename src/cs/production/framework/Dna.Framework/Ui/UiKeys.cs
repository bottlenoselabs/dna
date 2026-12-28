// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[PublicAPI]
public struct UiKeys
{
    public uint Id;
    public Vector2 Arrows;
    public bool IsShiftDown;
    public bool IsByWord;
    public bool IsPressed;
    public bool IsEnterPressed;
    public bool IsTabPressed;
    public bool IsHomePressed;
    public bool IsEndPressed;
    public int BackspaceCount;
    public int DeleteCount;
    public bool IsSelectAllPressed;
    public bool IsCopyPressed;
    public bool IsCutPressed;
}
