using System.Collections.Generic;
using MeetNoteClient.ViewModels;
using NAudio.CoreAudioApi;

namespace MeetNoteClient.Audio
{
    public sealed class WasapiAudioDeviceEnumerator : IAudioDeviceEnumerator
    {
        private readonly MMDeviceEnumerator _enumerator = new();

        public IReadOnlyList<AudioDeviceInfo> EnumerateInputs()
        {
            var devices = new List<AudioDeviceInfo>();
            foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                devices.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, AudioDeviceKind.Input));
            }

            return devices;
        }

        public IReadOnlyList<AudioDeviceInfo> EnumerateOutputs()
        {
            var devices = new List<AudioDeviceInfo>();
            foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                devices.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, AudioDeviceKind.Output));
            }

            return devices;
        }
    }
}
