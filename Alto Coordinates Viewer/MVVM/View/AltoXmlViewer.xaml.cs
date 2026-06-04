using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Alto_Coordinates_Viewer.MVVM.ViewModel;

namespace Alto_Coordinates_Viewer.MVVM.View
{
    public partial class AltoXmlViewer : UserControl
    {
        private MainViewModel? ViewModel => DataContext as MainViewModel;

        public AltoXmlViewer()
        {
            InitializeComponent();

            avalonTextEditor.Loaded += (s, e) =>
                ViewModel?.InitializeEditor(avalonTextEditor);

            avalonTextEditor.PreviewMouseWheel += (s, e) =>
                ViewModel?.ZoomXmlTextViewerCommand.Execute(e);

            avalonTextEditor.TextChanged += (s, e) =>
                ViewModel?.XmlTextChangedCommand.Execute(null);

            avalonTextEditor.PreviewMouseUp += (s, e) =>
                ViewModel?.AutoHighlightStringCommand.Execute(null);
        }
    }
}
