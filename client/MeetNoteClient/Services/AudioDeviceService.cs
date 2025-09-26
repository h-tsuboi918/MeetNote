using System.Linq;
using System.Threading.Tasks;
using MeetNoteClient.Audio;
using MeetNoteClient.ViewModels;

namespace MeetNoteClient.Services
{
    public sealed class AudioDeviceService : IAudioDeviceService
    {
        private readonly IAudioDeviceEnumerator _enumerator;

        public AudioDeviceService(IAudioDeviceEnumerator enumerator)
        {
            _enumerator = enumerator;
        }

        public Task RefreshDevicesAsync(MainViewModel viewModel)
        {
            var inputs = _enumerator.EnumerateInputs();
            var outputs = _enumerator.EnumerateOutputs();

            viewModel.SyncDevices(inputs, outputs);
            return Task.CompletedTask;
        }
    }
}
