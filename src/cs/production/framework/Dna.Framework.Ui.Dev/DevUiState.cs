// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiState
{
    public long ShownUiFrame;
    public bool IsLastKeyTaken;
    public DevUiGamepad Gamepad;
    public DevUiBar Bar;
    public DevUiMenu Menu;
    public DevUiPause Pause;
    public DevUiTrap Trap;
    public DevUiView View;
    public bool IsViewFocused;
    public bool HasViewHadAKeyDown;
    public DevUiMemoryBudgets MemoryBudgets;
    public DevUiMemoryHistory MemoryHistory;
    public DevUiMemorySamples MemorySamples;
    public DevUiMemorySnapshots MemorySnapshots;
    public DevUiTimeHistory TimeHistory;
    public DevUiTimeHistoryLayout Layout;
    public DevUiKinds Kinds;
}
