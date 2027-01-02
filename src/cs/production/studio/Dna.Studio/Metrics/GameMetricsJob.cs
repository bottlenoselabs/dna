// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameMetricsJob
{
    public StringInline Name;
    public float MillisecondsPerFrame;
    public float BatchesPerFrame;
    public float CallsPerFrame;
    public float SlowestMilliseconds;
}
