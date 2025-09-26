using MeetNoteClient.ViewModels;

namespace MeetNoteClient.Audio
{
    public sealed record AudioDeviceCaptureConfig(
        string Id,
        string Name,
        AudioDeviceKind Kind,
        double GainDb,
        double NoiseGateThresholdDb
    );
}
