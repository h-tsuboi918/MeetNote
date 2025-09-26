using System;

namespace MeetNoteClient.ViewModels
{
    public sealed class LogEntryViewModel
    {
        public LogEntryViewModel(string message)
        {
            Timestamp = DateTimeOffset.Now;
            Message = message;
        }

        public DateTimeOffset Timestamp { get; }

        public string Message { get; }

        public string FormattedTimestamp => Timestamp.ToLocalTime().ToString("HH:mm:ss");
    }
}
