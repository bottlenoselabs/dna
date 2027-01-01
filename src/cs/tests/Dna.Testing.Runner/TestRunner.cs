// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Testing;

internal sealed class TestRunner(string[] arguments)
{
    private readonly string _filter = arguments.Length == 0 ? string.Empty : arguments[0];
    private readonly bool _isCatching = !SpanExtensions.Contains<string>(arguments, "--no-catch");
    private int _passedCount;
    private int _failedCount;
    private int _skippedCount;
    private object[] _fixtures = [];

    public void CreateFixtures(string assembly, Func<object[]> create)
    {
        CountFailure(assembly, RunAndCatch(() => _fixtures = create()));
    }

    public void DisposeFixtures(string assembly)
    {
        foreach (var fixture in _fixtures)
        {
            if (fixture is IDisposable disposable)
            {
                CountFailure(assembly, RunAndCatch(() => disposable.Dispose()));
            }
        }

        _fixtures = [];
    }

    public void Run(
        string name,
        Func<object> create,
        Action<object> test)
    {
        if (!name.Contains(_filter, StringComparison.Ordinal))
        {
            return;
        }

        Console.WriteLine(name);
        object? testClass = null;
        var thrown = RunAndCatch(() =>
        {
            testClass = create();
            test(testClass);
        });
        if (testClass is IDisposable disposable)
        {
            var thrownByDispose = RunAndCatch(() => disposable.Dispose());
            thrown ??= thrownByDispose;
        }

        switch (thrown)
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

    private Exception? RunAndCatch(Action action)
    {
        if (_isCatching)
        {
            return Catch.Run(action);
        }

        action();
        return null;
    }

    private void CountFailure(string assembly, Exception? thrown)
    {
        if (thrown is null)
        {
            return;
        }

        _failedCount++;
        Console.WriteLine($"{assembly}'s fixtures");
        Console.WriteLine($"  FAILED: {thrown.Message}");
    }
}
