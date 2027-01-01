// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

[assembly: AssemblyFixture(typeof(bottlenoselabs.Dna.Framework.Tests.TestGpuProcess))]

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class TestGpuProcess
{
    public TestGpuProcess()
    {
        Gpu.AreTestsWithoutGpu = Environment.GetEnvironmentVariable("DNA_TESTS_NO_GPU") == "1";
    }
}
