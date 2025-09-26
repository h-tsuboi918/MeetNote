using System;
using System.Threading.Tasks;

namespace MeetNoteClient.Audio
{
    public interface IAudioCaptureService
    {
        Task<AudioCaptureResult> StartAsync(AudioCaptureRequest request);
        Task<AudioCaptureResult?> StopAsync();
        bool IsRunning { get; }
        event Action<string, double>? DeviceLevelUpdated;
    }
}
