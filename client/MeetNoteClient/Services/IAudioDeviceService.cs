using System.Threading.Tasks;
using MeetNoteClient.ViewModels;

namespace MeetNoteClient.Services
{
    public interface IAudioDeviceService
    {
        Task RefreshDevicesAsync(MainViewModel viewModel);
    }
}
