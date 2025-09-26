using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace MeetNoteSample
{
    public class MinutesViewModel : INotifyPropertyChanged
    {
        private readonly string _audioFilePath;
        private readonly SpeechToTextService _speechService = new SpeechToTextService();
        private readonly VertexAIService _vertexAIService = new VertexAIService();

        private string _rawTranscript = "";
        public string RawTranscript
        {
            get => _rawTranscript;
            set
            {
                if (SetField(ref _rawTranscript, value))
                {
                    ((RelayCommand)GenerateMinutesCommand).RaiseCanExecuteChanged();
                }
            }
        }

        private string _promptText = "以下の会議の文字起こしテキストを、要点をまとめた議事録の形式に整形してください.\n\n---\n{transcript}";
        public string PromptText
        {
            get => _promptText;
            set => SetField(ref _promptText, value);
        }

        private string _formattedMinutes = "";
        public string FormattedMinutes
        {
            get => _formattedMinutes;
            set => SetField(ref _formattedMinutes, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetField(ref _isBusy, value))
                {
                    ((RelayCommand)TranscribeCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)GenerateMinutesCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public ICommand TranscribeCommand { get; }
        public ICommand GenerateMinutesCommand { get; }

        public MinutesViewModel(string audioFilePath)
        {
            _audioFilePath = audioFilePath;
            TranscribeCommand = new RelayCommand(async param => await TranscribeAudio(), param => !IsBusy);
            GenerateMinutesCommand = new RelayCommand(async param => await GenerateMinutes(), param => !IsBusy && !string.IsNullOrEmpty(RawTranscript) && !RawTranscript.StartsWith("("));
        }

        private async Task TranscribeAudio()
        {
            IsBusy = true;
            RawTranscript = "文字起こしを実行中...";
            try
            {
                RawTranscript = await _speechService.TranscribeAsync(_audioFilePath, SettingsService.Instance.Settings);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task GenerateMinutes()
        {
            IsBusy = true;
            FormattedMinutes = "議事録を生成中...";
            try
            {
                string fullPrompt = PromptText.Replace("{transcript}", RawTranscript);
                FormattedMinutes = await _vertexAIService.GenerateMinutesAsync(fullPrompt, SettingsService.Instance.Settings);
            }
            finally
            {
                IsBusy = false;
            }
        }

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            return true;
        }
        #endregion
    }
}