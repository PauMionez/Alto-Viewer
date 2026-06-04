using System.Windows.Controls;
using Redaction_Tool_2026.MVVM.ViewModel;

namespace Redaction_Tool_2026.MVVM.Views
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
