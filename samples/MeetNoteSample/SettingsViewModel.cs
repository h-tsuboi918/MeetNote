using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MeetNoteSample
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        public string? GcpProjectId { get; set; }
        public string? SpeechRecognizerLocation { get; set; }
        public string? SpeechRecognizerId { get; set; }
        public string? VertexAILocation { get; set; }
        public string? VertexAIPublisher { get; set; }
        public string? VertexAIModelId { get; set; }

        public ICommand SaveCommand { get; }
        public Action? CloseAction { get; set; }

        public SettingsViewModel()
        {
            var currentSettings = SettingsService.Instance.Settings;
            GcpProjectId = currentSettings.GcpProjectId;
            SpeechRecognizerLocation = currentSettings.SpeechRecognizerLocation;
            SpeechRecognizerId = currentSettings.SpeechRecognizerId;
            VertexAILocation = currentSettings.VertexAILocation;
            VertexAIPublisher = currentSettings.VertexAIPublisher;
            VertexAIModelId = currentSettings.VertexAIModelId;

            SaveCommand = new RelayCommand(param => SaveAndClose());
        }

        private void SaveAndClose()
        {
            var newSettings = new AppSettings
            {
                GcpProjectId = this.GcpProjectId,
                SpeechRecognizerLocation = this.SpeechRecognizerLocation,
                SpeechRecognizerId = this.SpeechRecognizerId,
                VertexAILocation = this.VertexAILocation,
                VertexAIPublisher = this.VertexAIPublisher,
                VertexAIModelId = this.VertexAIModelId
            };

            SettingsService.Instance.SaveSettings(newSettings);

            CloseAction?.Invoke();
        }

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion
    }
}