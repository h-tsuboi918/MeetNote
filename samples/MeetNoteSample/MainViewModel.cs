using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace MeetNoteSample
{
    public class MainViewModel : INotifyPropertyChanged
    {
        #region Fields
        private List<IWaveIn> captureDevices = new List<IWaveIn>();
        private WaveFileWriter? waveFile;
        private MixingSampleProvider? mixer;
        private Task? recordingTask;
        private CancellationTokenSource? cancellationTokenSource;
        private readonly DispatcherTimer _vuMeterTimer;
        private string? _lastRecordingPath;
        private string _currentRecordingPath = "";
        #endregion

        #region Properties
        private string _statusText = "準備完了";
        public string StatusText { get => _statusText; set => SetField(ref _statusText, value); }

        private bool _isRecording;
        public bool IsRecording
        {
            get => _isRecording;
            set
            {
                if (SetField(ref _isRecording, value))
                {
                    ((RelayCommand)RecordCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)StopCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)CreateMinutesCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)OpenSettingsCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public ObservableCollection<AudioDevice> InputDevices { get; }
        public ObservableCollection<AudioDevice> OutputDevices { get; }
        #endregion

        #region Commands
        public ICommand RecordCommand { get; }
        public ICommand StopCommand { get; }
        public ICommand CreateMinutesCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        #endregion

        public event Action<string>? ShowMinutesWindowRequested;
        public event Action? ShowSettingsWindowRequested;

        public MainViewModel()
        {
            InputDevices = new ObservableCollection<AudioDevice>();
            OutputDevices = new ObservableCollection<AudioDevice>();

            RecordCommand = new RelayCommand(param => StartRecording((string)param!), param => !IsRecording);
            StopCommand = new RelayCommand(param => StopRecording(), param => IsRecording);
            CreateMinutesCommand = new RelayCommand(param => ShowMinutesWindow(), param => !IsRecording && !string.IsNullOrEmpty(_lastRecordingPath));
            OpenSettingsCommand = new RelayCommand(param => ShowSettingsWindowRequested?.Invoke(), param => !IsRecording);

            LoadAudioDevices();
            _vuMeterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _vuMeterTimer.Tick += VuMeterTimer_Tick;
            _vuMeterTimer.Start();

            LogProxyInfo();
        }

        private void LogProxyInfo()
        {
            try
            {
                var proxy = System.Net.Http.HttpClient.DefaultProxy;
                if (proxy != null)
                {
                    var proxyAddress = proxy.GetProxy(new Uri("https://speech.googleapis.com"));
                    if (proxyAddress != null)
                    {
                        string logMsg = $"Proxy detected: {proxyAddress}";
                        Debug.WriteLine(logMsg);
                        StatusText = logMsg;
                    }
                }
                else
                {
                    string logMsg = "No default proxy detected.";
                    Debug.WriteLine(logMsg);
                    StatusText = logMsg;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error detecting proxy: {ex.Message}");
            }
        }

        private void ShowMinutesWindow()
        {
            if (_lastRecordingPath != null) { ShowMinutesWindowRequested?.Invoke(_lastRecordingPath); }
        }

        private void VuMeterTimer_Tick(object? sender, EventArgs e)
        {
            foreach (var dev in InputDevices.Concat(OutputDevices))
            {
                try { dev.PeakValue = dev.Device.AudioMeterInformation.MasterPeakValue; }
                catch { dev.PeakValue = 0; }
            }

            if (IsRecording)
            {
                foreach (var dev in InputDevices)
                {
                    if (dev.VolumeProvider != null)
                    {
                        if (dev.PeakValue < dev.NoiseGateThreshold) { dev.VolumeProvider.Volume = 0; dev.IsGated = true; }
                        else { dev.VolumeProvider.Volume = (float)dev.Volume; dev.IsGated = false; }
                    }
                }
            }
        }

        private void LoadAudioDevices()
        {
            var enumerator = new MMDeviceEnumerator();
            InputDevices.Clear();
            OutputDevices.Clear();
            foreach (var endpoint in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active)) { InputDevices.Add(new AudioDevice { Name = endpoint.FriendlyName, Device = endpoint }); }
            foreach (var endpoint in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)) { OutputDevices.Add(new AudioDevice { Name = endpoint.FriendlyName, Device = endpoint }); }
        }

        public void StartRecording(string outputFilePath)
        {
            _lastRecordingPath = null;
            _currentRecordingPath = outputFilePath;
            ((RelayCommand)CreateMinutesCommand).RaiseCanExecuteChanged();

            var selectedDevices = InputDevices.Where(d => d.IsSelected).Concat(OutputDevices.Where(d => d.IsSelected)).ToList();
            if (!selectedDevices.Any()) { StatusText = "エラー: デバイスが選択されていません。"; return; }

            var mixerFormat = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
            mixer = new MixingSampleProvider(mixerFormat);

            foreach (var dev in selectedDevices)
            {
                IWaveIn capture = dev.Device.DataFlow == DataFlow.Render ? new WasapiLoopbackCapture(dev.Device) : new WasapiCapture(dev.Device);
                var sampleProvider = new WaveInProvider(capture).ToSampleProvider();
                var volumeProvider = new VolumeSampleProvider(sampleProvider) { Volume = (float)dev.Volume };
                dev.VolumeProvider = volumeProvider;
                ISampleProvider finalProvider = volumeProvider;
                if (finalProvider.WaveFormat.SampleRate != mixerFormat.SampleRate || finalProvider.WaveFormat.Channels != mixerFormat.Channels)
                {
                    finalProvider = new WdlResamplingSampleProvider(finalProvider, mixerFormat.SampleRate);
                    if (finalProvider.WaveFormat.Channels != mixerFormat.Channels) { finalProvider = new MonoToStereoSampleProvider(finalProvider); }
                }
                mixer.AddMixerInput(finalProvider);
                captureDevices.Add(capture);
            }

            var mixedWaveProvider = mixer.ToWaveProvider16();
            waveFile = new WaveFileWriter(outputFilePath, mixedWaveProvider.WaveFormat);
            cancellationTokenSource = new CancellationTokenSource();
            recordingTask = Task.Run(() => RecordLoop(mixedWaveProvider, cancellationTokenSource.Token));
            foreach (var capture in captureDevices) { capture.StartRecording(); }
            StatusText = "録音中...";
            IsRecording = true;
        }

        private void RecordLoop(IWaveProvider provider, CancellationToken token)
        {
            const int bufferMilliseconds = 20;
            var buffer = new byte[provider.WaveFormat.AverageBytesPerSecond * bufferMilliseconds / 1000];
            var stopwatch = new Stopwatch();
            while (!token.IsCancellationRequested)
            {
                stopwatch.Restart();
                int bytesRead = provider.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0) waveFile!.Write(buffer, 0, bytesRead);
                var elapsed = stopwatch.ElapsedMilliseconds;
                var sleepTime = bufferMilliseconds - elapsed;
                if (sleepTime > 0) Thread.Sleep((int)sleepTime);
            }
        }

        public void StopRecording()
        {
            cancellationTokenSource?.Cancel();
            try { recordingTask?.Wait(); } catch (AggregateException ex) { ex.Handle(x => x is OperationCanceledException); }
            foreach (var capture in captureDevices) { capture.StopRecording(); capture.Dispose(); }
            waveFile?.Dispose();
            waveFile = null;
            mixer = null;
            captureDevices.Clear();
            foreach (var dev in InputDevices.Concat(OutputDevices)) { dev.VolumeProvider = null; }

            _lastRecordingPath = _currentRecordingPath;
            StatusText = "録音停止。ファイルが保存されました。";
            IsRecording = false;
            ((RelayCommand)CreateMinutesCommand).RaiseCanExecuteChanged();
        }

        public void Cleanup()
        {
            _vuMeterTimer?.Stop();
            if (IsRecording) { StopRecording(); }
        }

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            return true;
        }
        #endregion
    }
}