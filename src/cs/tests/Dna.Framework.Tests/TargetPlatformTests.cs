// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Reflection;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class TargetPlatformTests
{
    private const byte CallCode = 0x28;
    private const byte CallVirtualCode = 0x6F;
    private const int MethodDefinitionTable = 0x06;
    private const int MemberReferenceTable = 0x0A;
    private const int MethodSpecificationTable = 0x2B;

    [Fact]
    public void EachSwitchIsThePlatformItRunsOn()
    {
        Assert.Equal(OperatingSystem.IsBrowser(), TargetPlatform.IsBrowser);
        Assert.Equal(OperatingSystem.IsMacOS(), TargetPlatform.IsMacOS);
        Assert.Equal(OperatingSystem.IsLinux(), TargetPlatform.IsLinux);
        Assert.Equal(OperatingSystem.IsWindows(), TargetPlatform.IsWindows);
    }

    [Theory]
    [InlineData(TargetPlatform.IsBrowserSwitch)]
    [InlineData(TargetPlatform.IsLinuxSwitch)]
    [InlineData(TargetPlatform.IsMacOSSwitch)]
    [InlineData(TargetPlatform.IsWindowsSwitch)]
    public void TheBuildFilesSpellEachSwitchAsTargetPlatformDoes(string name)
    {
        var targets = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ZeroCSharp.targets"));

        Assert.Contains($"_DnaZeroFeature Include=\"{name}=", targets, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTargetPlatformAsksWhichPlatformItRunsOn()
    {
        var callers = new List<string>();
        var flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var type in typeof(TargetPlatform).Assembly.GetTypes().Concat(typeof(StringInline).Assembly.GetTypes()).Concat(typeof(Files).Assembly.GetTypes()))
        {
            if (type == typeof(TargetPlatform))
            {
                continue;
            }

            var methods = type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags));
            foreach (var method in methods)
            {
                if (CallsOperatingSystem(method))
                {
                    callers.Add($"{type.FullName}.{method.Name}");
                }
            }
        }

        Assert.Empty(callers);
    }

    private static bool CallsOperatingSystem(MethodBase method)
    {
        var code = method.GetMethodBody()?.GetILAsByteArray();
        if (code == null)
        {
            return false;
        }

        for (var i = 0; i + 4 < code.Length; i++)
        {
            if (code[i] != CallCode && code[i] != CallVirtualCode)
            {
                continue;
            }

            var token = BitConverter.ToInt32(code, i + 1);
            var table = token >>> 24;
            if (table != MethodDefinitionTable && table != MemberReferenceTable && table != MethodSpecificationTable)
            {
                continue;
            }

            var called = Resolve(method, token);
            if (called?.DeclaringType == typeof(OperatingSystem) && called.Name.StartsWith("Is", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static MethodBase? Resolve(
        MethodBase method,
        int token)
    {
        try
        {
            var typeArguments = method.DeclaringType is { IsGenericType: true } type ? type.GetGenericArguments() : null;
            var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
            return method.Module.ResolveMethod(token, typeArguments, methodArguments);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
