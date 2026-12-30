// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct PluginStateType
{
    internal readonly int SizeBytes;
    internal readonly ulong LayoutHash;

    private readonly delegate*<nint, void> _setAddress;

    private PluginStateType(
        int sizeBytes,
        ulong layoutHash,
        delegate*<nint, void> setAddress)
    {
        SizeBytes = sizeBytes;
        LayoutHash = layoutHash;
        _setAddress = setAddress;
    }

    public static PluginStateType Create<TState>()
        where TState : unmanaged, IPluginState
    {
        unsafe
        {
            return new PluginStateType(sizeof(TState), TState.LayoutHash, &PluginStateAddress<TState>.Set);
        }
    }

    internal void SetAddress(nint address)
    {
        unsafe
        {
            if (_setAddress != null)
            {
                _setAddress(address);
            }
        }
    }
}
