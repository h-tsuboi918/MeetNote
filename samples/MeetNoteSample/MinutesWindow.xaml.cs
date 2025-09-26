using System.Windows;

namespace MeetNoteSample
{
    public partial class MinutesWindow : Window
    {
        public MinutesWindow(string audioFilePath)
        {
            InitializeComponent();
            DataContext = new MinutesViewModel(audioFilePath);
        }
    }
}
