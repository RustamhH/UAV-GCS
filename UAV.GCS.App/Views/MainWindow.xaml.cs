using System.Windows;
using UAV.GCS.App.ViewModels;

namespace UAV.GCS.App.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnClosed(EventArgs e)
        {
            (DataContext as MainViewModel)?.Dispose();
            base.OnClosed(e);
        }
    }
}
