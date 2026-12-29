// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct MusicStream
{
    public const int CapacitySampleCount = AudioMixer.SamplesPerSecond;
    public const int FadeSampleCount = AudioMixer.SamplesPerSecond;

    private MusicFile _file;
    private ArrayFrozen<short> _samples;
    private long _readCount;
    private long _playedCount;
    private int _nextSampleInFile;
    private int _fadedInCount;
    private int _fadedOutCount;
    private int _step;
    private int _isFadingOut;
    private bool _isUnreadable;

    public readonly bool HasMemory => _samples.IsAlive;

    public MusicStep Step
    {
        get => (MusicStep)Volatile.Read(ref _step);
        private set => Volatile.Write(ref _step, (int)value);
    }

    public bool TryAllocate()
    {
        _samples = ArrayFrozen.Create<short>(Memory.Allocator, CapacitySampleCount * AudioMixer.ChannelCount);
        return _samples.IsAlive;
    }

    public void Destroy()
    {
        if (Step != MusicStep.None)
        {
            _file.Close();
        }

        _samples.Destroy();
        this = default;
    }

    public void Start(in MusicFile file)
    {
        _file = file;
        _readCount = 0;
        _playedCount = 0;
        _nextSampleInFile = 0;
        _fadedInCount = 0;
        _fadedOutCount = 0;
        _isFadingOut = 0;
        _isUnreadable = false;
        Step = MusicStep.Playing;
    }

    public void FadeOut()
    {
        Volatile.Write(ref _isFadingOut, 1);
    }

    public void ReadAhead()
    {
        if (Step == MusicStep.Ended)
        {
            _file.Close();
            Step = MusicStep.None;
        }

        if (Step == MusicStep.None)
        {
            return;
        }

        var freeCount = CapacitySampleCount - (int)(_readCount - Volatile.Read(ref _playedCount));
        while (freeCount > 0 && !_isUnreadable)
        {
            var first = (int)(_readCount % CapacitySampleCount);
            var count = Math.Min(freeCount, Math.Min(CapacitySampleCount - first, _file.SampleCount - _nextSampleInFile));
            var samples = _samples.AsSpan().Slice(first * _file.ChannelCount, count * _file.ChannelCount);
            if (!_file.TryRead(_nextSampleInFile, samples))
            {
                _isUnreadable = true;
                Log.Error("The music stops, because its file couldn't be read."u8);
                return;
            }

            _nextSampleInFile = (_nextSampleInFile + count) % _file.SampleCount;
            freeCount -= count;
            Volatile.Write(ref _readCount, _readCount + count);
        }
    }

    public void AddTo(Span<float> mix, AudioRamp volume)
    {
        if (Step != MusicStep.Playing)
        {
            return;
        }

        var samples = _samples.AsSpan();
        var isFadingOut = Volatile.Read(ref _isFadingOut) != 0;
        var readCount = Volatile.Read(ref _readCount);
        var playedCount = _playedCount;
        for (var i = 0; i + 1 < mix.Length && _fadedOutCount < FadeSampleCount; i += AudioMixer.ChannelCount)
        {
            if (playedCount < readCount)
            {
                var fadeIn = (float)_fadedInCount / FadeSampleCount;
                var fadeOut = 1 - ((float)_fadedOutCount / FadeSampleCount);
                var scale = fadeIn * fadeOut * volume.GetVolume(i, mix.Length) / AudioVoice.LargestSample;
                var left = (int)(playedCount % CapacitySampleCount) * _file.ChannelCount;
                var right = left + _file.ChannelCount - 1;
                mix[i] += samples[left] * scale;
                mix[i + 1] += samples[right] * scale;
                playedCount++;
                _fadedInCount = Math.Min(_fadedInCount + 1, FadeSampleCount);
            }

            _fadedOutCount += isFadingOut ? 1 : 0;
        }

        Volatile.Write(ref _playedCount, playedCount);
        if (_fadedOutCount == FadeSampleCount)
        {
            Step = MusicStep.Ended;
        }
    }
}
