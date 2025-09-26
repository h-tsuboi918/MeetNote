using System.Collections.Generic;

namespace MeetNoteClient.Audio
{
    public sealed class AudioCaptureRequest
    {
        public AudioCaptureRequest(
            IReadOnlyList<AudioDeviceCaptureConfig> inputDevices,
            IReadOnlyList<AudioDeviceCaptureConfig> outputDevices,
            bool noiseGateEnabled,
            double globalNoiseGateThresholdDb,
            double noiseGateReleaseMs)
        {
            InputDevices = inputDevices;
            OutputDevices = outputDevices;
            NoiseGateEnabled = noiseGateEnabled;
            GlobalNoiseGateThresholdDb = globalNoiseGateThresholdDb;
            NoiseGateReleaseMs = noiseGateReleaseMs;
        }

        public IReadOnlyList<AudioDeviceCaptureConfig> InputDevices { get; }

        public IReadOnlyList<AudioDeviceCaptureConfig> OutputDevices { get; }

        public bool NoiseGateEnabled { get; }

        public double GlobalNoiseGateThresholdDb { get; }

        public double NoiseGateReleaseMs { get; }
    }
}
