// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Result<T>
    where T : struct
{
    private readonly T _value;
    private readonly Error _error;
    private readonly bool _isSuccess;

    public Result(T value)
    {
        _value = value;
        _isSuccess = true;
    }

    public Result(Error error)
    {
        _error = error;
    }

    public bool IsError => !_isSuccess;

    public T Value
    {
        get
        {
            if (Checks.IsEnabled && !_isSuccess)
            {
                Checks.Fail("Result.Value is for a result that isn't an error, and this one is: {0}"u8, _error);
            }

            return _value;
        }
    }

    public Error Error => _error;

    public static implicit operator Result<T>(T value)
    {
        return new Result<T>(value);
    }

    public static implicit operator Result<T>(Error error)
    {
        return new Result<T>(error);
    }

    public Result ToResult()
    {
        return _isSuccess ? Result.Success : _error;
    }

    public bool TryGetValue(out T value)
    {
        value = _value;
        return _isSuccess;
    }
}
