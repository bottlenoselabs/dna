// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

internal sealed class BlockingInput : MemoryStream
{
    private readonly ManualResetEventSlim _ended = new();

    public void End()
    {
        _ended.Set();
    }

    public override int Read(Span<byte> buffer)
    {
        _ended.Wait();
        return 0;
    }

    public override int Read(
        byte[] buffer,
        int offset,
        int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ended.Set();
            _ended.Dispose();
        }

        base.Dispose(disposing);
    }
}
