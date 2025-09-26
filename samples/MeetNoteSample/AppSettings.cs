namespace MeetNoteSample
{
    public class AppSettings
    {
        public string? GcpProjectId { get; set; }

        public string? SpeechRecognizerLocation { get; set; } = "us-cnetral1";
        public string? SpeechRecognizerId { get; set; } = "chirp-ja";

        public string? VertexAILocation { get; set; } = "us-central1";
        public string? VertexAIPublisher { get; set; } = "google";
        public string? VertexAIModelId { get; set; } = "gemini-2.5-pro";
    }
}