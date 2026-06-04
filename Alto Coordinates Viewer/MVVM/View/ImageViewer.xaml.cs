using System.Windows.Controls;
using Alto_Coordinates_Viewer.MVVM.ViewModel;

namespace Alto_Coordinates_Viewer.MVVM.View
{
    public partial class ImageViewer : UserControl
    {
        private MainViewModel? ViewModel => DataContext as MainViewModel;

        public ImageViewer()
        {
            InitializeComponent();

            PreviewMouseWheel += (s, e) =>
                ViewModel?.ZoomImageViewerCommand.Execute(e);
        }
    }
}
