// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestGpuApi
{
    [ModuleInitializer]
    internal static void Choose()
    {
        var name = Environment.GetEnvironmentVariable("DNA_TESTS_GPU_API");
        if (!string.IsNullOrEmpty(name))
        {
            GpuDevice.DefaultApi = Enum.Parse<GpuApi>(name);
        }
    }
}
