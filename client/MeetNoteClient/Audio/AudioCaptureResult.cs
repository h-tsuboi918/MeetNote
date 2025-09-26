namespace MeetNoteClient.Audio
{
    public sealed class AudioCaptureResult
    {
        public AudioCaptureResult(string filePath)
        {
            FilePath = filePath;
        }

        public string FilePath { get; }
    }
}
