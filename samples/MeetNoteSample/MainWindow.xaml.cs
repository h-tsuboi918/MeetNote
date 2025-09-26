using Microsoft.Win32;
using System.ComponentModel;
using System.Linq;
using System.Windows;

namespace MeetNoteSample
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();

            _viewModel.ShowMinutesWindowRequested += (audioPath) =>
            {
                var minutesWindow = new MinutesWindow(audioPath);
                minutesWindow.Owner = this;
                minutesWindow.Show();
            };

            _viewModel.ShowSettingsWindowRequested += () =>
            {
                var settingsWindow = new SettingsWindow();
                settingsWindow.Owner = this;
                settingsWindow.ShowDialog();
            };

            DataContext = _viewModel;
        }

        private void RecordButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_viewModel.InputDevices.Any(d => d.IsSelected) && !_viewModel.OutputDevices.Any(d => d.IsSelected))
            {
                MessageBox.Show("録音するデバイスを1つ以上選択してください。", "デバイス未選択", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Wave File (*.wav)|*.wav";
            saveFileDialog.FileName = $"meeting_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.wav";
            if (saveFileDialog.ShowDialog() == true)
            {
                _viewModel.RecordCommand.Execute(saveFileDialog.FileName);
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.StopCommand.Execute(null);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _viewModel.Cleanup();
            base.OnClosing(e);
        }
    }
}