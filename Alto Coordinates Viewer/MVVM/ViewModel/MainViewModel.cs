using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using Alto_Coordinates_Viewer.MVVM.Model;
using Alto_Coordinates_Viewer.Services;
using CommunityToolkit.Mvvm.Input;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;

namespace Alto_Coordinates_Viewer.MVVM.ViewModel
{
    public class MainViewModel : Abstract.ViewBaseModel
    {
        private TextEditor? _codingTextControl;

        #region Commands

        public AsyncRelayCommand SelectAltoFilesCommand { get; }
        public AsyncRelayCommand SelectImageFilesCommand { get; }
        public RelayCommand SaveUpdateXmlFileCommand { get; }
        public RelayCommand InsertStringTagCommand { get; }
        public RelayCommand<MouseWheelEventArgs> ZoomXmlTextViewerCommand { get; }
        public RelayCommand<MouseWheelEventArgs> ZoomImageViewerCommand { get; }
        public RelayCommand AutoHighlightStringCommand { get; }
        public RelayCommand XmlTextChangedCommand { get; }

        #endregion

        #region Properties

        private double _xmlTextFontSize = 12;
        public double XmlTextFontSize
        {
            get => _xmlTextFontSize;
            set => SetProperty(ref _xmlTextFontSize, value);
        }

        private TextDocument _codingTxtDocument = new();
        public TextDocument CodingTxtDocument
        {
            get => _codingTxtDocument;
            set => SetProperty(ref _codingTxtDocument, value);
        }

        private BitmapSource? _selectedImageSource;
        public BitmapSource? SelectedImageSource
        {
            get => _selectedImageSource;
            set => SetProperty(ref _selectedImageSource, value);
        }

        private ObservableCollection<AltoModel> _altoCollection = [];
        public ObservableCollection<AltoModel> AltoCollection
        {
            get => _altoCollection;
            set => SetProperty(ref _altoCollection, value);
        }

        private double _originalImagePixelWidth;
        public double OriginalImagePixelWidth
        {
            get => _originalImagePixelWidth;
            set => SetProperty(ref _originalImagePixelWidth, value);
        }

        private double _originalImagePixelHeight;
        public double OriginalImagePixelHeight
        {
            get => _originalImagePixelHeight;
            set => SetProperty(ref _originalImagePixelHeight, value);
        }

        private double _defaultZoom = 0.5;
        public double DefaultZoom
        {
            get => _defaultZoom;
            set => SetProperty(ref _defaultZoom, value);
        }

        private double _imageViewerScale;
        public double ImageViewerScale
        {
            get => _imageViewerScale;
            set => SetProperty(ref _imageViewerScale, value);
        }

        private double _imageHeight;
        public double ImageHeight
        {
            get => _imageHeight;
            set
            {
                SetProperty(ref _imageHeight, value);
                CanvasHeight = value;
            }
        }

        private double _imageWidth;
        public double ImageWidth
        {
            get => _imageWidth;
            set
            {
                SetProperty(ref _imageWidth, value);
                CanvasWidth = value;
            }
        }

        private double _canvasHeight;
        public double CanvasHeight
        {
            get => _canvasHeight;
            set => SetProperty(ref _canvasHeight, value);
        }

        private double _canvasWidth;
        public double CanvasWidth
        {
            get => _canvasWidth;
            set => SetProperty(ref _canvasWidth, value);
        }

        private int _boxTicknessUi = 5;
        public int BoxTicknessUi
        {
            get => _boxTicknessUi;
            set
            {
                if (SetProperty(ref _boxTicknessUi, value))
                    UpdateBoxThickness(value);
            }
        }

        private string _xmlFileName = "...";
        public string XmlFileName
        {
            get => _xmlFileName;
            set => SetProperty(ref _xmlFileName, value);
        }

        private string _imageFileName = "...";
        public string ImageFileName
        {
            get => _imageFileName;
            set => SetProperty(ref _imageFileName, value);
        }

        private bool _isAutoHighlightString;
        public bool IsAutoHighlightString
        {
            get => _isAutoHighlightString;
            set => SetProperty(ref _isAutoHighlightString, value);
        }

        public string GlobalXmlFilePath = string.Empty;

        #endregion

        public MainViewModel()
        {
            ImageViewerScale = DefaultZoom;

            SelectAltoFilesCommand = new AsyncRelayCommand(SelectAltoFiles);
            SelectImageFilesCommand = new AsyncRelayCommand(SelectImageFiles);
            SaveUpdateXmlFileCommand = new RelayCommand(SaveUpdateXmlFile);
            InsertStringTagCommand = new RelayCommand(InsertStringTag);
            ZoomXmlTextViewerCommand = new RelayCommand<MouseWheelEventArgs>(ZoomXmlTextViewer);
            ZoomImageViewerCommand = new RelayCommand<MouseWheelEventArgs>(ZoomImageViewer);
            AutoHighlightStringCommand = new RelayCommand(AutoHighlightString);
            XmlTextChangedCommand = new RelayCommand(XmlTextChanged);
        }

        public void InitializeEditor(TextEditor editor)
        {
            try
            {
                _codingTextControl = editor;
                _codingTextControl.TextArea.TextView.LineTransformers.Clear();
                _codingTextControl.TextArea.TextView.LineTransformers.Add(new TagChangeColor());
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #region File Selection

        private async Task SelectAltoFiles()
        {
            try
            {
                string? altoFilePath = GetFilePath("Select alto files (*.xml)", "*.xml", "Open XML document");
                if (altoFilePath == null) return;

                string textContent;
                using (var fs = new FileStream(altoFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(fs, Encoding.UTF8))
                {
                    textContent = await reader.ReadToEndAsync();
                }

                CodingTxtDocument = new TextDocument(textContent);
                GlobalXmlFilePath = altoFilePath;
                XmlFileName = Path.GetFileName(altoFilePath);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private async Task SelectImageFiles()
        {
            try
            {
                const string filterExtensions = "*.jpg;*.jpeg;*.png;*.tif;*.tiff";
                string? imageFilePath = GetFilePath($"Image files ({filterExtensions})", filterExtensions, "Open image file");
                if (imageFilePath == null) return;

                string imageName = Path.GetFileNameWithoutExtension(imageFilePath);
                string altoName = Path.GetFileNameWithoutExtension(GlobalXmlFilePath);

                if (!string.Equals(imageName, altoName, StringComparison.OrdinalIgnoreCase))
                {
                    InformationMessage("Image name and ALTO name must be the same", "Not Match");
                    return;
                }

                ImageFileName = Path.GetFileName(imageFilePath);

                byte[] imageData;
                using (var fs = new FileStream(imageFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096 * 3, useAsync: true))
                {
                    imageData = new byte[fs.Length];
                    await fs.ReadAsync(imageData);
                }

                using var ms = new MemoryStream(imageData);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.EndInit();
                bitmap.Freeze();

                SelectedImageSource = bitmap;
                ImageWidth = bitmap.PixelWidth;
                ImageHeight = bitmap.PixelHeight;

                if (_codingTextControl != null)
                    ParseAlto(_codingTextControl.Text);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #endregion

        #region Commands

        private void XmlTextChanged()
        {
            try
            {
                if (_codingTextControl != null && !string.IsNullOrWhiteSpace(_codingTextControl.Text))
                    ParseAlto(_codingTextControl.Text);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void AutoHighlightString()
        {
            try
            {
                var highlight = new SelectedStringChanged();
                if (_codingTextControl?.Document == null) return;

                if (!IsAutoHighlightString)
                {
                    highlight.AvalonTextSelectionChanged(_codingTextControl, AltoCollection);
                    return;
                }

                Dispatcher.CurrentDispatcher.BeginInvoke(() =>
                {
                    string fullText = _codingTextControl.Text;
                    int selectionStart = _codingTextControl.SelectionStart;

                    var stringRegex = new Regex(@"<String\s+[^>]*?/>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
                    foreach (Match match in stringRegex.Matches(fullText))
                    {
                        if (selectionStart >= match.Index && selectionStart <= match.Index + match.Length)
                        {
                            _codingTextControl.Select(match.Index, match.Length);
                            _codingTextControl.ScrollToLine(
                                _codingTextControl.Document.GetLineByOffset(match.Index).LineNumber);
                            highlight.AvalonTextSelectionChanged(_codingTextControl, AltoCollection);
                            return;
                        }
                    }
                }, DispatcherPriority.ApplicationIdle);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void ZoomXmlTextViewer(MouseWheelEventArgs? args)
        {
            try
            {
                if (args == null || CodingTxtDocument == null) return;
                if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
                {
                    XmlTextFontSize += args.Delta > 0 ? 0.5 : -0.5;
                    args.Handled = true;
                }
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void ZoomImageViewer(MouseWheelEventArgs? args)
        {
            try
            {
                if (args == null) return;

                double increment = (Keyboard.Modifiers & ModifierKeys.Control) != 0
                    ? (args.Delta > 0 ? 0.1 : -0.1)
                    : (args.Delta > 0 ? 0.01 : -0.01);

                double newScale = ImageViewerScale + increment;
                if (newScale < 0.01) return;
                ImageViewerScale = newScale;
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void UpdateBoxThickness(int thickness)
        {
            foreach (var box in AltoCollection)
                box.BoxTickness = thickness;
        }

        #endregion

        #region ALTO Parsing

        public void ParseAlto(string xmlText)
        {
            try
            {
                var xml = XDocument.Parse(xmlText);
                var ns = xml.Root?.GetDefaultNamespace() ?? XNamespace.None;

                var strings = xml.Descendants(ns + "String");
                var pageElement = xml.Descendants(ns + "Page").FirstOrDefault();

                AltoCollection.Clear();

                foreach (var sElement in strings)
                {
                    if (double.TryParse(sElement.Attribute("HPOS")?.Value, out double hpos) &&
                        double.TryParse(sElement.Attribute("VPOS")?.Value, out double vpos) &&
                        double.TryParse(sElement.Attribute("WIDTH")?.Value, out double width) &&
                        double.TryParse(sElement.Attribute("HEIGHT")?.Value, out double height))
                    {
                        AltoCollection.Add(new AltoModel
                        {
                            StringName = sElement.Attribute("ID")?.Value ?? string.Empty,
                            X = hpos,
                            Y = vpos,
                            Width = width,
                            Height = height,
                        });
                    }
                }

                if (pageElement != null)
                {
                    if (double.TryParse(pageElement.Attribute("WIDTH")?.Value, out double pw))
                        OriginalImagePixelWidth = pw;
                    if (double.TryParse(pageElement.Attribute("HEIGHT")?.Value, out double ph))
                        OriginalImagePixelHeight = ph;

                    UpdateAltoScales(ImageWidth, ImageHeight);
                }
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void UpdateAltoScales(double actualWidth, double actualHeight)
        {
            try
            {
                if (OriginalImagePixelWidth == 0 || OriginalImagePixelHeight == 0) return;

                double scaleX = actualWidth / OriginalImagePixelWidth;
                double scaleY = actualHeight / OriginalImagePixelHeight;

                foreach (var box in AltoCollection)
                {
                    box.ScaledX = box.X * scaleX;
                    box.ScaledY = box.Y * scaleY;
                    box.ScaledWidth = box.Width * scaleX;
                    box.ScaledHeight = box.Height * scaleY;
                    box.ColorBox = Brushes.Red;
                    box.BoxTickness = BoxTicknessUi;
                    box.OpacityBackground = 100;
                    box.BackgroundBoxColor = Brushes.Transparent;
                }
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #endregion

        #region Save and Insert

        private void SaveUpdateXmlFile()
        {
            try
            {
                if (CodingTxtDocument == null) return;

                string updatedXml = CodingTxtDocument.Text;
                File.WriteAllText(GlobalXmlFilePath, updatedXml, Encoding.UTF8);

                if (_codingTextControl != null)
                    _codingTextControl.Text = updatedXml;

                if (_codingTextControl != null)
                    ParseAlto(_codingTextControl.Text);

                InformationMessage("Save XML successful", "Success");
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        private void InsertStringTag()
        {
            try
            {
                if (_codingTextControl == null) return;

                string selectedText = _codingTextControl.TextArea.Selection.GetText()?.Trim() ?? string.Empty;

                var stringRegex = new Regex(
                    @"<String ID=""(.*?)"" HPOS=""(.*?)"" VPOS=""(.*?)"" WIDTH=""(.*?)"" HEIGHT=""(.*?)"" WC=""(.*?)"" CONTENT=""(.*?)""",
                    RegexOptions.Compiled);
                Match match = stringRegex.Match(selectedText);

                if (!match.Success) return;

                double selectedX = double.Parse(match.Groups[2].Value);
                double selectedY = double.Parse(match.Groups[3].Value);
                double selectedWidth = double.Parse(match.Groups[4].Value);
                double selectedHeight = double.Parse(match.Groups[5].Value);

                var idRegex = new Regex(@"<String ID=""(\D*?)(\d+)""", RegexOptions.Compiled);
                var allMatches = idRegex.Matches(_codingTextControl.Text);

                int maxIdNum = 0;
                string idPrefix = "string_";

                foreach (Match m in allMatches)
                {
                    if (int.TryParse(m.Groups[2].Value, out int num) && num > maxIdNum)
                    {
                        maxIdNum = num;
                        idPrefix = m.Groups[1].Value;
                    }
                }

                string newId = $"{idPrefix}{maxIdNum + 1}";
                double newX = selectedX + 40;

                string newTag = $"<String ID=\"{newId}\" HPOS=\"{newX}\" VPOS=\"{selectedY}\" WIDTH=\"{selectedWidth}\" HEIGHT=\"{selectedHeight}\" WC=\"0.95\" CONTENT=\"NewString\"/>";
                int insertOffset = _codingTextControl.SelectionStart + _codingTextControl.SelectionLength;
                string textToInsert = Environment.NewLine + "\t\t\t\t\t\t\t" + newTag;

                _codingTextControl.Document.Insert(insertOffset, textToInsert);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #endregion
    }
}
