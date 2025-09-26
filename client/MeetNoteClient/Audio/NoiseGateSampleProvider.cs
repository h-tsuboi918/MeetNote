using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetNoteClient.Audio
{
    internal sealed class NoiseGateSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private readonly float _threshold;
        private readonly int _releaseSamples;
        private int _belowThresholdSamples;

        public NoiseGateSampleProvider(ISampleProvider source, double thresholdDb, double releaseMs)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            WaveFormat = source.WaveFormat;
            _threshold = (float)Math.Pow(10, thresholdDb / 20.0);
            _releaseSamples = (int)(WaveFormat.SampleRate * releaseMs / 1000.0);
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var read = _source.Read(buffer, offset, count);
            var end = offset + read;

            for (var n = offset; n < end; n++)
            {
                if (Math.Abs(buffer[n]) < _threshold)
                {
                    _belowThresholdSamples++;
                    if (_belowThresholdSamples > _releaseSamples)
                    {
                        buffer[n] = 0f;
                    }
                }
                else
                {
                    _belowThresholdSamples = 0;
                }
            }

            return read;
        }
    }
}
