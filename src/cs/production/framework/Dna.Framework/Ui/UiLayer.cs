// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiLayer
{
    public uint Id;
    public UiRectangle Rectangle;
    public long LastFrame;
    public UiLayerLevel Level;
    public int Order;
    public int OuterIndex;
    public bool IsHidden;
    public bool IsModal;
    public bool IsCancellable;
    public bool IsCancelledByBackspace;
    public bool IsCancelledSoon;
    public bool IsCancelled;
}
