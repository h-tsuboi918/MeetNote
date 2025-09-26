using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetNoteClient.Audio
{
    internal sealed class LevelMeterSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private readonly Action<double> _levelCallback;

        public LevelMeterSampleProvider(ISampleProvider source, Action<double> levelCallback)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _levelCallback = levelCallback ?? throw new ArgumentNullException(nameof(levelCallback));
            WaveFormat = source.WaveFormat;
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var read = _source.Read(buffer, offset, count);
            if (read > 0)
            {
                var end = offset + read;
                float peak = 0f;
                for (var i = offset; i < end; i++)
                {
                    var abs = Math.Abs(buffer[i]);
                    if (abs > peak)
                    {
                        peak = abs;
                    }
                }

                _levelCallback(Math.Clamp(peak, 0f, 1f));
            }
            else
            {
                _levelCallback(0);
            }

            return read;
        }
    }
}
