// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct ChatMessage
{
    public ChatRole Role;
    public int Start;
    public int Length;
    public AnswerEnding Ending;
    public LocalTime Time;
    public LocalTime FrameTime;
    public StudioUiWrappedSize Size;
    public float CardHeight;
}
