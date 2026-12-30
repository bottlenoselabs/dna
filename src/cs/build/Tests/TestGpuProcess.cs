// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestGpuProcess
{
    [ModuleInitializer]
    internal static void Prepare()
    {
        GpuDevice.AreTestsWithoutGpu = Environment.GetEnvironmentVariable("DNA_TESTS_NO_GPU") == "1";
    }
}
