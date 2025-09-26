using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MeetNoteClient.ViewModels;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetNoteClient.Audio
{
    /// <summary>
    /// 褁E�E��E�チE�E��E�イスを同時キャプチャし、単一のミックスをWAVに保存すめEPoC 実裁E�E��E�E    /// </summary>
    public sealed class AudioCaptureService : IAudioCaptureService, IDisposable
    {
        private const int TargetSampleRate = 48000;
        private const int TargetChannels = 1;
        private const int BufferMilliseconds = 20;

        private readonly MMDeviceEnumerator _enumerator = new();
        private readonly List<DeviceCaptureSession> _sessions = new();
        private readonly Dictionary<DeviceCaptureSession, string> _sessionDeviceIds = new();
        private readonly object _writerLock = new();

        private CancellationTokenSource? _cts;
        private Task? _writerTask;
        private MixingSampleProvider? _mixer;
        private IWaveProvider? _waveProvider;
        private WaveFileWriter? _writer;
        private string? _currentFilePath;
        private bool _disposed;

        public bool IsRunning => _writerTask is not null && !_writerTask.IsCompleted;

        public event Action<string, double>? DeviceLevelUpdated;

        public async Task<AudioCaptureResult> StartAsync(AudioCaptureRequest request)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("Already recording");
            }

            var deviceConfigs = request.OutputDevices.Concat(request.InputDevices).ToList();
            if (deviceConfigs.Count == 0)
            {
                throw new InvalidOperationException("No capture devices selected");
            }

            try
            {
                foreach (var cfg in deviceConfigs)
                {
                    var device = _enumerator.GetDevice(cfg.Id);
                    var effectiveThresholdDb = request.NoiseGateEnabled
                        ? Math.Max(cfg.NoiseGateThresholdDb, request.GlobalNoiseGateThresholdDb)
                        : 0d;

                    var session = new DeviceCaptureSession(
                        device,
                        cfg,
                        request.NoiseGateEnabled,
                        effectiveThresholdDb,
                        request.NoiseGateReleaseMs,
                        level => OnDeviceLevelUpdated(cfg.Id, level));
                    _sessions.Add(session);
                    _sessionDeviceIds[session] = cfg.Id;
                    OnDeviceLevelUpdated(cfg.Id, 0);
                }

                _mixer = new MixingSampleProvider(_sessions.Select(s => s.SampleProvider))
                {
                    ReadFully = true
                };

                _waveProvider = _mixer.ToWaveProvider16();

                var targetDirectory = EnsureRecordingDirectory();
                Directory.CreateDirectory(targetDirectory);
                _currentFilePath = Path.Combine(targetDirectory, $"meeting_{DateTime.Now:yyyyMMdd_HHmmss}.wav");

                _writer = new WaveFileWriter(_currentFilePath, _waveProvider.WaveFormat);

                foreach (var session in _sessions)
                {
                    session.Start();
                }

                _cts = new CancellationTokenSource();
                _writerTask = Task.Run(() => WriteLoopAsync(_waveProvider!, _cts.Token));

                return await Task.FromResult(new AudioCaptureResult(_currentFilePath));
            }
            catch
            {
                await StopAsync().ConfigureAwait(false);
                throw;
            }
        }

        public async Task<AudioCaptureResult?> StopAsync()
        {
            if (!IsRunning)
            {
                return _currentFilePath is null ? null : new AudioCaptureResult(_currentFilePath);
            }

            string? resultPath = null;

            try
            {
                var tokenSource = _cts;
                tokenSource?.Cancel();

                if (_writerTask is not null)
                {
                    try
                    {
                        await _writerTask.ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        // expected on cancellation
                    }
                }

                foreach (var session in _sessions.ToArray())
                {
                    try
                    {
                        session.Stop();
                    }
                    catch
                    {
                        // ignore stop errors for PoC
                    }
                    finally
                    {
                        if (_sessionDeviceIds.TryGetValue(session, out var deviceId))
                        {
                            OnDeviceLevelUpdated(deviceId, 0);
                            _sessionDeviceIds.Remove(session);
                        }
                        session.Dispose();
                    }
                }
                _sessions.Clear();

                resultPath = _currentFilePath;
            }
            finally
            {
                _writer?.Dispose();
                _writer = null;

                _cts?.Dispose();
                _cts = null;

                _writerTask = null;
                _mixer = null;
                _waveProvider = null;
                _currentFilePath = null;
                _sessionDeviceIds.Clear();
            }

            return resultPath is null ? null : new AudioCaptureResult(resultPath);
        }

        private async Task WriteLoopAsync(IWaveProvider provider, CancellationToken token)
        {
            if (_writer is null)
            {
                return;
            }

            var bytesPerBuffer = CalculateBytesPerBuffer(provider.WaveFormat);
            var buffer = new byte[bytesPerBuffer];
            var stopwatch = Stopwatch.StartNew();

            while (!token.IsCancellationRequested)
            {
                stopwatch.Restart();

                var read = provider.Read(buffer, 0, buffer.Length);
                if (read > 0)
                {
                    lock (_writerLock)
                    {
                        _writer?.Write(buffer, 0, read);
                    }
                }

                var elapsed = stopwatch.ElapsedMilliseconds;
                var delay = BufferMilliseconds - (int)elapsed;

                if (read == 0 && delay < 5)
                {
                    delay = 5;
                }

                if (delay > 0)
                {
                    try
                    {
                        await Task.Delay(delay, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
                else
                {
                    await Task.Yield();
                }
            }

            if (!token.IsCancellationRequested)
            {
                DrainRemainingSamples(provider);
            }
        }

        private void OnDeviceLevelUpdated(string deviceId, double level)
        {
            try
            {
                DeviceLevelUpdated?.Invoke(deviceId, level);
            }
            catch
            {
                // Level notifications should not break capture; ignore handler exceptions
            }
        }

        private static int CalculateBytesPerBuffer(WaveFormat format)
        {
            var bytes = (int)Math.Ceiling(format.AverageBytesPerSecond * BufferMilliseconds / 1000.0);
            return Math.Max(1, bytes);
        }

        private void DrainRemainingSamples(IWaveProvider provider)
        {
            if (_writer is null)
            {
                return;
            }

            var buffer = new byte[CalculateBytesPerBuffer(provider.WaveFormat)];
            while (true)
            {
                var read = provider.Read(buffer, 0, buffer.Length);
                if (read <= 0)
                {
                    break;
                }

                lock (_writerLock)
                {
                    _writer?.Write(buffer, 0, read);
                }

                if (read < buffer.Length)
                {
                    break;
                }
            }
        }

        private static string EnsureRecordingDirectory()
        {
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var targetDir = Path.Combine(baseDir, "MeetNote", "recordings");
            return targetDir;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                StopAsync().GetAwaiter().GetResult();
            }
            catch
            {
                // dispose best-effort
            }
            _enumerator.Dispose();
        }
    }
}



















