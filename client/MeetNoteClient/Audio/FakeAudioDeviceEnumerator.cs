using System.Collections.Generic;
using MeetNoteClient.ViewModels;

namespace MeetNoteClient.Audio
{
    public sealed class FakeAudioDeviceEnumerator : IAudioDeviceEnumerator
    {
        public IReadOnlyList<AudioDeviceInfo> EnumerateInputs() => new List<AudioDeviceInfo>
        {
            new("input-default", "既定のマイク", AudioDeviceKind.Input),
            new("input-array", "会議室アレイマイク", AudioDeviceKind.Input)
        };

        public IReadOnlyList<AudioDeviceInfo> EnumerateOutputs() => new List<AudioDeviceInfo>
        {
            new("output-speakers", "スピーカー (Realtek)", AudioDeviceKind.Output),
            new("output-zoom", "ZoomMeetingAudio", AudioDeviceKind.Output)
        };
    }
}
