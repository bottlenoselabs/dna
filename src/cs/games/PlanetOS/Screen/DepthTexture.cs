// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct DepthTexture
{
    private GpuTexture _texture;

    public void Destroy()
    {
        _texture.Destroy();
    }

    public GpuTexture GetMatching(GpuTexture renderTarget)
    {
        if (_texture.IsAlive && _texture.Width == renderTarget.Width && _texture.Height == renderTarget.Height)
        {
            return _texture;
        }

        GpuDevice.WaitIdle();
        _texture.Destroy();
        _texture = GpuDevice.CreateRenderTexture(renderTarget.Width, renderTarget.Height, GpuFormat.Depth32Float).Value;
        return _texture;
    }
}
