// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct RunLog
{
    private const int LineCapacity = 8 * 1024;

    public FileWriter Writer;
    public FileReader Reader;
    public LineBuffer Lines;
    public long ReadBytes;

    public static RunLog Create()
    {
        return new RunLog { Lines = LineBuffer.Create(LineCapacity) };
    }

    public void Destroy()
    {
        Writer.Close();
        Reader.Close();
        Lines.Destroy();
        this = default;
    }
}
