using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MeetNoteClient.Audio;
using MeetNoteClient.Commands;
using MeetNoteClient.Services;

namespace MeetNoteClient.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly IAudioDeviceService _deviceService;
        private readonly IAudioCaptureService _captureService;
        private bool _isCaptureStarting;
        private string _connectionStatus = "未接続";
        private string _transportStatus = "未選択";
        private bool _isRecording;
        private bool _noiseGateEnabled = true;
        private double _globalNoiseGateThresholdDb = -45;
        private double _noiseGateReleaseMs = 100;
        private double _globalInputLevel;
        private double _globalInputLevelDb = -80;

        public MainViewModel()
            : this(new FakeAudioDeviceEnumerator())
        {
        }

        public MainViewModel(IAudioDeviceEnumerator enumerator)
            : this(enumerator, new AudioDeviceService(enumerator))
        {
        }

        public MainViewModel(IAudioDeviceEnumerator enumerator, IAudioDeviceService deviceService)
            : this(enumerator, deviceService, new AudioCaptureService())
        {
        }

        public MainViewModel(IAudioDeviceEnumerator enumerator, IAudioDeviceService deviceService, IAudioCaptureService captureService)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            _captureService = captureService ?? throw new ArgumentNullException(nameof(captureService));
            _captureService.DeviceLevelUpdated += OnDeviceLevelUpdated;

            InputDevices = new ObservableCollection<AudioDeviceViewModel>();
            OutputDevices = new ObservableCollection<AudioDeviceViewModel>();

            InitializeDevices(InputDevices, enumerator.EnumerateInputs());
            InitializeDevices(OutputDevices, enumerator.EnumerateOutputs());

            Logs = new ObservableCollection<LogEntryViewModel>
            {
                new("アプリケーションを起動しました"),
                new("デモ: 未接続状態です")
            };

            StartCommand = new RelayCommand(async () => await StartRecordingAsync(), () => !IsRecording && !_isCaptureStarting && HasAnySelectedDevice());
            StopCommand = new RelayCommand(async () => await StopRecordingAsync(), () => (IsRecording || _captureService.IsRunning) && !_isCaptureStarting);
            RefreshCommand = new RelayCommand(async () => await RefreshDevicesAsync());

            UpdateRecordingCommandStates();
        }

        public ObservableCollection<AudioDeviceViewModel> InputDevices { get; }

        public ObservableCollection<AudioDeviceViewModel> OutputDevices { get; }

        public ObservableCollection<LogEntryViewModel> Logs { get; }

        public ICommand StartCommand { get; }

        public ICommand StopCommand { get; }

        public ICommand RefreshCommand { get; }

        public string ConnectionStatus
        {
            get => _connectionStatus;
            set => SetField(ref _connectionStatus, value);
        }

        public string TransportStatus
        {
            get => _transportStatus;
            set => SetField(ref _transportStatus, value);
        }

        public bool IsRecording
        {
            get => _isRecording;
            private set
            {
                if (SetField(ref _isRecording, value))
                {
                    (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (StopCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        public bool NoiseGateEnabled
        {
            get => _noiseGateEnabled;
            set => SetField(ref _noiseGateEnabled, value);
        }

        public double GlobalNoiseGateThresholdDb
        {
            get => _globalNoiseGateThresholdDb;
            set => SetField(ref _globalNoiseGateThresholdDb, Math.Round(value, 1));
        }

        public double NoiseGateReleaseMs
        {
            get => _noiseGateReleaseMs;
            set => SetField(ref _noiseGateReleaseMs, Math.Clamp(Math.Round(value, 0), 10, 1000));
        }

        public double GlobalInputLevel
        {
            get => _globalInputLevel;
            private set => SetField(ref _globalInputLevel, Math.Clamp(value, 0.0, 1.0));
        }

        public double GlobalInputLevelDb
        {
            get => _globalInputLevelDb;
            private set => SetField(ref _globalInputLevelDb, Math.Clamp(value, -80.0, 0.0));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public async Task RefreshDevicesAsync()
        {
            AppendLog("デバイス一覧を更新しています...");
            await _deviceService.RefreshDevicesAsync(this);
            AppendLog("デバイス一覧を更新しました");
        }

        private AudioCaptureRequest BuildCaptureRequest()
        {
            var inputs = InputDevices
                .Where(d => d.IsSelected)
                .Select(d => new AudioDeviceCaptureConfig(d.Id, d.DisplayName, d.Kind, d.GainDb, d.NoiseGateThresholdDb))
                .ToList();

            var outputs = OutputDevices
                .Where(d => d.IsSelected)
                .Select(d => new AudioDeviceCaptureConfig(d.Id, d.DisplayName, d.Kind, d.GainDb, d.NoiseGateThresholdDb))
                .ToList();

            return new AudioCaptureRequest(
                inputs,
                outputs,
                NoiseGateEnabled,
                GlobalNoiseGateThresholdDb,
                NoiseGateReleaseMs);
        }

        public void SyncDevices(IReadOnlyList<AudioDeviceInfo> inputs, IReadOnlyList<AudioDeviceInfo> outputs)
        {
            SyncCollection(InputDevices, inputs);
            SyncCollection(OutputDevices, outputs);
            UpdateRecordingCommandStates();
            UpdateGlobalInputLevel();
        }

        private async Task StartRecordingAsync()
        {
            if (_isCaptureStarting || IsRecording)
            {
                return;
            }

            try
            {
                _isCaptureStarting = true;
                UpdateRecordingCommandStates();

                var request = BuildCaptureRequest();
                var result = await _captureService.StartAsync(request).ConfigureAwait(true);

                IsRecording = true;
                ConnectionStatus = "ローカル録音中";
                TransportStatus = "ローカルファイル";
                AppendLog($"録音を開始しました: {Path.GetFileName(result.FilePath)}");
            }
            catch (Exception ex)
            {
                AppendLog($"録音開始に失敗しました: {ex.Message}");
            }
            finally
            {
                _isCaptureStarting = false;
                UpdateRecordingCommandStates();
            }
        }

        private async Task StopRecordingAsync()
        {
            if (!IsRecording && !_captureService.IsRunning)
            {
                return;
            }

            try
            {
                AppendLog("録音を停止しています...");
                var result = await _captureService.StopAsync().ConfigureAwait(true);
                IsRecording = false;
                ConnectionStatus = "停止";
                TransportStatus = "未選択";

                if (result is not null)
                {
                    AppendLog($"録音ファイルを保存しました: {Path.GetFileName(result.FilePath)}");
                }
                else
                {
                    AppendLog("録音を停止しました");
                }
            }
            catch (Exception ex)
            {
                AppendLog($"録音停止でエラー: {ex.Message}");
            }
            finally
            {
                UpdateRecordingCommandStates();
            }
        }

        private void SyncCollection(ObservableCollection<AudioDeviceViewModel> target, IReadOnlyList<AudioDeviceInfo> source)
        {
            var current = target.ToDictionary(d => d.Id);

            foreach (var device in current.Values)
            {
                device.PropertyChanged -= OnDevicePropertyChanged;
            }

            target.Clear();

            foreach (var info in source)
            {
                if (!current.TryGetValue(info.Id, out var vm))
                {
                    vm = new AudioDeviceViewModel(info.Id, info.Name, info.Kind);
                }

                AttachDeviceHandlers(vm);
                target.Add(vm);
            }

            if (target.Count > 0 && target.All(d => !d.IsSelected))
            {
                target[0].IsSelected = true;
            }
        }

        private void InitializeDevices(ObservableCollection<AudioDeviceViewModel> target, IReadOnlyList<AudioDeviceInfo> source)
        {
            var index = 0;
            foreach (var info in source)
            {
                var vm = new AudioDeviceViewModel(info.Id, info.Name, info.Kind)
                {
                    IsSelected = index == 0
                };
                AttachDeviceHandlers(vm);
                target.Add(vm);
                index++;
            }

            UpdateRecordingCommandStates();
            UpdateGlobalInputLevel();
        }

        private void UpdateRecordingCommandStates()
        {
            (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (StopCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        private void AttachDeviceHandlers(AudioDeviceViewModel device)
        {
            device.PropertyChanged -= OnDevicePropertyChanged;
            device.PropertyChanged += OnDevicePropertyChanged;
        }

        private void OnDevicePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AudioDeviceViewModel.IsSelected))
            {
                UpdateRecordingCommandStates();
                UpdateGlobalInputLevel();
            }
        }

        private bool HasAnySelectedDevice()
        {
            return InputDevices.Any(d => d.IsSelected) || OutputDevices.Any(d => d.IsSelected);
        }

        private void AppendLog(string message)
        {
            Logs.Insert(0, new LogEntryViewModel(message));
            while (Logs.Count > 100)
            {
                Logs.RemoveAt(Logs.Count - 1);
            }
        }

        private void OnDeviceLevelUpdated(string deviceId, double level)
        {
            void ApplyLevel()
            {
                var device = InputDevices.FirstOrDefault(d => d.Id == deviceId)
                             ?? OutputDevices.FirstOrDefault(d => d.Id == deviceId);
                if (device != null)
                {
                    device.CurrentLevel = level;
                    UpdateGlobalInputLevel();
                }
            }

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                ApplyLevel();
            }
            else
            {
                dispatcher.BeginInvoke((Action)ApplyLevel);
            }
        }

        private void UpdateGlobalInputLevel()
        {
            var level = InputDevices
                .Where(d => d.IsSelected)
                .Select(d => d.CurrentLevel)
                .DefaultIfEmpty(0.0)
                .Max();
            GlobalInputLevel = level;
            GlobalInputLevelDb = level <= 0
                ? -80
                : Math.Max(-80, 20 * Math.Log10(level));
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (!Equals(field, value))
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
                return true;
            }

            return false;
        }
    }
}
