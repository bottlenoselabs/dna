// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class FailedCheckProcess
{
    public const string Variable = "DNA_TESTS_FAIL_A_CHECK";

    public const string Message = "This check fails on purpose.";

    [ModuleInitializer]
    internal static void FailACheckIfAsked()
    {
        if (Environment.GetEnvironmentVariable(Variable) == "1")
        {
            Checks.Fail(Encoding.UTF8.GetBytes(Message));
            Environment.Exit(0);
        }
    }
}
