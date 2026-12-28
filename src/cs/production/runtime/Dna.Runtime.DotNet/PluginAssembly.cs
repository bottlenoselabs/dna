// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace bottlenoselabs.Dna.Runtime;

internal static class PluginAssembly
{
    public static bool TryLoad(ReadOnlySpan<byte> path, out nint assembly)
    {
        assembly = 0;
        var assemblyPath = Encoding.UTF8.GetString(path).Trim();
        if (!File.Exists(assemblyPath))
        {
            return false;
        }

        assembly = GCHandle.ToIntPtr(GCHandle.Alloc(Assembly.LoadFrom(assemblyPath)));
        return true;
    }

    public static nint FindFunction(nint assembly, ReadOnlySpan<byte> name)
    {
        var loaded = (Assembly)GCHandle.FromIntPtr(assembly).Target!;
        var entryPoint = Encoding.UTF8.GetString(name);
        foreach (var type in loaded.GetExportedTypes())
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>()?.EntryPoint == entryPoint)
                {
                    return method.MethodHandle.GetFunctionPointer();
                }
            }
        }

        return 0;
    }
}
