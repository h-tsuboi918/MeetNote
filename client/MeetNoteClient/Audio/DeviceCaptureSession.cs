using System;
using MeetNoteClient.ViewModels;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetNoteClient.Audio
{
    internal sealed class DeviceCaptureSession : IDisposable
    {
        private readonly WasapiCapture _capture;
        private readonly WaveInProvider _waveInProvider;
        private readonly Action<double> _levelCallback;

        public DeviceCaptureSession(
            MMDevice device,
            AudioDeviceCaptureConfig config,
            bool noiseGateEnabled,
            double effectiveThresholdDb,
            double releaseMs,
            Action<double> levelCallback)
        {
            _capture = config.Kind == AudioDeviceKind.Output
                ? new WasapiLoopbackCapture(device)
                : new WasapiCapture(device) { ShareMode = AudioClientShareMode.Shared };

            _waveInProvider = new WaveInProvider(_capture);
            _levelCallback = levelCallback ?? (_ => { });

            var provider = _waveInProvider.ToSampleProvider();
            provider = EnsureMono(provider);
            provider = EnsureSampleRate(provider, 48000);
            provider = new GainSampleProvider(provider, config.GainDb);

            if (noiseGateEnabled)
            {
                provider = new NoiseGateSampleProvider(provider, effectiveThresholdDb, releaseMs);
            }

            provider = new LevelMeterSampleProvider(provider, _levelCallback);

            SampleProvider = provider;
        }

        public ISampleProvider SampleProvider { get; }

        public WaveFormat CaptureFormat => _capture.WaveFormat;

        public void Start() => _capture.StartRecording();

        public void Stop()
        {
            try
            {
                _capture.StopRecording();
            }
            catch
            {
                // ignore errors during stop
            }
        }

        public void Dispose()
        {
            Stop();
            _capture.Dispose();
        }

        private static ISampleProvider EnsureSampleRate(ISampleProvider source, int targetSampleRate)
        {
            if (source.WaveFormat.SampleRate == targetSampleRate)
            {
                return source;
            }

            return new WdlResamplingSampleProvider(source, targetSampleRate);
        }

        private static ISampleProvider EnsureMono(ISampleProvider source)
        {
            if (source.WaveFormat.Channels == 1)
            {
                return source;
            }

            var mono = new StereoToMonoSampleProvider(source)
            {
                LeftVolume = 0.5f,
                RightVolume = 0.5f
            };
            return mono;
        }
    }
}
