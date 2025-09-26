using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetNoteClient.Audio
{
    internal sealed class GainSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private float _gain;

        public GainSampleProvider(ISampleProvider source, double gainDb)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            WaveFormat = source.WaveFormat;
            GainDb = gainDb;
        }

        public WaveFormat WaveFormat { get; }

        public double GainDb
        {
            get => 20 * Math.Log10(_gain <= 0 ? 1 : _gain);
            set => _gain = (float)Math.Pow(10, value / 20.0);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            var read = _source.Read(buffer, offset, count);
            if (Math.Abs(_gain - 1f) < 0.0001f)
            {
                return read;
            }

            var end = offset + read;
            for (var n = offset; n < end; n++)
            {
                buffer[n] *= _gain;
            }
            return read;
        }
    }
}
