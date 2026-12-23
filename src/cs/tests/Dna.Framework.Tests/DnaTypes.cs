// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class DnaTypes
{
    public static IEnumerable<Type> GetAll()
    {
        return Directory.GetFiles(AppContext.BaseDirectory, "bottlenoselabs.Dna.*.dll")
            .SelectMany(static path => Assembly.Load(Path.GetFileNameWithoutExtension(path)).GetTypes());
    }
}
