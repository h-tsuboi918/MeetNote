using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;
using NAudio.Wave.SampleProviders;

namespace MeetNoteSample
{
    internal class AudioDevice : INotifyPropertyChanged
    {
        public string Name { get; set; } = "";
        public MMDevice Device { get; set; } = null!;

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetField(ref _isSelected, value);
        }

        private double _volume = 1.0;
        public double Volume
        {
            get => _volume;
            set
            {
                if (SetField(ref _volume, value))
                {
                    if (VolumeProvider != null && !IsGated)
                    {
                        VolumeProvider.Volume = (float)value;
                    }
                }
            }
        }

        private double _peakValue;
        public double PeakValue
        {
            get => _peakValue;
            set => SetField(ref _peakValue, value);
        }

        private double _noiseGateThreshold = 0.02;
        public double NoiseGateThreshold
        {
            get => _noiseGateThreshold;
            set => SetField(ref _noiseGateThreshold, value);
        }

        public bool IsGated { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
