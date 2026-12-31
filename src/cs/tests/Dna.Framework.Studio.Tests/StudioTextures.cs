// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class StudioTextures
{
    public const int Width = 24;
    public const int Height = 10;

    public static GpuSharedTextures CreateOrSkip()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Textures are only shared between programs on a Mac.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.SkipUnless(GpuSharedTextures.IsSupported, "Textures are only shared between programs with Metal.");
        Assert.False(GpuSharedTextures.Create(Width, Height, out var textures).IsError);
        Assert.True(textures.LendToNextProgram());
        return textures;
    }
}
