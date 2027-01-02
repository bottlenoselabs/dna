// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal struct SoundLayer
{
    public SoundWave Wave;
    public float StartHertz;
    public float EndHertz;
    public float DelaySeconds;
    public float FadeInSeconds;
    public float Seconds;
    public float Volume;
}
