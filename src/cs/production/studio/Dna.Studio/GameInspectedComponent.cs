// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameInspectedComponent
{
    public int ComponentIndex;
    public int TargetSlot;
    public int FirstField;
    public int FieldCount;
    public int NameOffset;
    public int NameLength;
    public bool IsTag;
    public bool IsRelationship;
}
