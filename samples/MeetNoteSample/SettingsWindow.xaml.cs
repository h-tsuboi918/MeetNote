using System.Windows;

namespace MeetNote
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            var viewModel = new SettingsViewModel();
            viewModel.CloseAction = this.Close;
            DataContext = viewModel;
        }
    }
}
