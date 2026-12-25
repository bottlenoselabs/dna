// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Testing;

internal sealed class TestRunner(string[] arguments)
{
    private readonly string _filter = arguments.Length == 0 ? string.Empty : arguments[0];
    private int _passedCount;
    private int _failedCount;
    private int _skippedCount;

    public void Run(string name, Action test)
    {
        if (!name.Contains(_filter, StringComparison.Ordinal))
        {
            return;
        }

        Console.WriteLine(name);
        switch (Catch.Run(test))
        {
            case null:
                _passedCount++;
                break;
            case SkipException skipped:
                _skippedCount++;
                Console.WriteLine($"  skipped: {skipped.Message}");
                break;
            case { } failed:
                _failedCount++;
                Console.WriteLine($"  FAILED: {failed.Message}");
                break;
        }
    }

    public int End()
    {
        Console.WriteLine($"{_passedCount} passed, {_failedCount} failed, {_skippedCount} skipped");
        return _failedCount == 0 && _passedCount + _skippedCount > 0 ? 0 : 1;
    }
}
