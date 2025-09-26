using MeetNoteClient.ViewModels;

namespace MeetNoteClient.Audio
{
    public sealed record AudioDeviceInfo(string Id, string Name, AudioDeviceKind Kind);
}
