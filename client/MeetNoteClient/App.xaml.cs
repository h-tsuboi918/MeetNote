using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using MeetNoteClient.Audio;
using MeetNoteClient.Services;
using MeetNoteClient.ViewModels;

namespace MeetNoteClient
{
    public partial class App : Application
    {
        private readonly IAudioDeviceEnumerator _enumerator;
        private readonly IAudioCaptureService _captureService;

        public App()
        {
            _enumerator = CreateEnumerator();
            _captureService = new AudioCaptureService();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var deviceService = new AudioDeviceService(_enumerator);
            var mainWindow = new MainWindow()
            {
                DataContext = new MainViewModel(_enumerator, deviceService, _captureService)
            };
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            if (_captureService is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        private static IAudioDeviceEnumerator CreateEnumerator()
        {
            if (DesignerProperties.GetIsInDesignMode(new DependencyObject()))
            {
                return new FakeAudioDeviceEnumerator();
            }

            try
            {
                return new WasapiAudioDeviceEnumerator();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MeetNote] WASAPI enumerator init failed: {ex}");
                return new FakeAudioDeviceEnumerator();
            }
        }
    }
}
