using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MeetNoteClient.ViewModels
{
    public enum AudioDeviceKind
    {
        Input,
        Output
    }

    public sealed class AudioDeviceViewModel : INotifyPropertyChanged
    {
        private bool _isSelected;
        private double _gainDb;
        private double _noiseGateThresholdDb;
        private double _currentLevel;
        private double _currentLevelDb = -80;

        public AudioDeviceViewModel(string id, string displayName, AudioDeviceKind kind)
        {
            Id = id;
            DisplayName = displayName;
            Kind = kind;
            _gainDb = 0;
            _noiseGateThresholdDb = -50;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public AudioDeviceKind Kind { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetField(ref _isSelected, value);
        }

        public double GainDb
        {
            get => _gainDb;
            set => SetField(ref _gainDb, Math.Round(value, 1));
        }

        /// <summary>
        /// ノイズゲートのしきい値（dB）。入力デバイスでのみ利用します。
        /// </summary>
        public double NoiseGateThresholdDb
        {
            get => _noiseGateThresholdDb;
            set => SetField(ref _noiseGateThresholdDb, Math.Round(value, 1));
        }

        /// <summary>
        /// 現在のレベル（0.0〜1.0）。UI 表示用のプレースホルダーです。
        /// </summary>
        public double CurrentLevel
        {
            get => _currentLevel;
            set
            {
                var clamped = Math.Clamp(value, 0.0, 1.0);
                if (!Equals(_currentLevel, clamped))
                {
                    SetField(ref _currentLevel, clamped);
                    var db = clamped <= 0
                        ? -80
                        : Math.Max(-80, 20 * Math.Log10(clamped));
                    SetField(ref _currentLevelDb, db, nameof(CurrentLevelDb));
                }
            }
        }

        public bool IsInput => Kind == AudioDeviceKind.Input;

        public double CurrentLevelDb => _currentLevelDb;

        public event PropertyChangedEventHandler? PropertyChanged;

        private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (!Equals(field, value))
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
