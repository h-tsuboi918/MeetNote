using System.Collections.Generic;

namespace MeetNoteClient.Audio
{
    public interface IAudioDeviceEnumerator
    {
        IReadOnlyList<AudioDeviceInfo> EnumerateInputs();
        IReadOnlyList<AudioDeviceInfo> EnumerateOutputs();
    }
}
