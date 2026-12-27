// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Testing;

public sealed class AssertException : Exception
{
    public AssertException()
    {
    }

    public AssertException(string message)
        : base(message)
    {
    }

    public AssertException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
