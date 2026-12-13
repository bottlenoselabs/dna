// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Platform.Apple;

namespace bottlenoselabs.Dna.Platform;

[PublicAPI]
public readonly struct Window
{
    internal Window(nint handle)
    {
        Handle = handle;
    }

    public bool IsCreated => Handle != 0;

    public bool IsCloseRequested => AppKit.IsCloseRequested;

    internal nint Handle { get; }

    internal nint Layer => AppKit.GetLayer(Handle);

    public static Result<Window> Create(scoped in WindowOptions options)
    {
        return AppKit.IsInitialized
            ? AppKit.CreateWindow(options)
            : new Error(ErrorCode.NotSupported, "Initialize the platform before creating a window."u8);
    }

    public void Destroy()
    {
        AppKit.DestroyWindow(Handle);
    }
}
