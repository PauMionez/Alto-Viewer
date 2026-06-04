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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Document;
using Redaction_Tool_2026.MVVM.Model;
using Redaction_Tool_2026.Services;

namespace Redaction_Tool_2026.MVVM.ViewModel
{
    public partial class MainViewModel : Abstract.ViewBaseModel
    {
        private TextEditor? _codingTextControl;

        #region Properties

        [ObservableProperty] private double _xmlTextFontSize = 12;
        [ObservableProperty] private TextDocument _codingTxtDocument = new();
        [ObservableProperty] private BitmapSource? _selectedImageSource;
        [ObservableProperty] private ObservableCollection<AltoModel> _altoCollection = [];
        [ObservableProperty] private double _originalImagePixelWidth;
        [ObservableProperty] private double _originalImagePixelHeight;
        [ObservableProperty] private double _imageHeight;
        [ObservableProperty] private double _imageWidth;
        [ObservableProperty] private double _canvasHeight;
        [ObservableProperty] private double _canvasWidth;
        [ObservableProperty] private int _boxTicknessUi = 5;
        [ObservableProperty] private string _xmlFileName = "...";
        [ObservableProperty] private string _imageFileName = "...";
        [ObservableProperty] private bool _isAutoHighlightString;
        [ObservableProperty] private string _selectedStringContent = string.Empty;

        public string GlobalXmlFilePath = string.Empty;

        // Side effects when certain properties change
        partial void OnImageHeightChanged(double value) => CanvasHeight = value;
        partial void OnImageWidthChanged(double value) => CanvasWidth = value;
        partial void OnBoxTicknessUiChanged(int value)
        {
            foreach (var box in AltoCollection)
                box.BoxTickness = value;
        }

        /// <summary>
        /// Fires on every keystroke in the String Content textbox.
        /// 1. Highlights every box whose CONTENT matches (green) or not (red).
        /// 2. Immediately jumps the XML editor to the first matching &lt;String&gt; tag.
        /// </summary>
        partial void OnSelectedStringContentChanged(string value)
        {
            // — Highlight boxes —
            foreach (var box in AltoCollection)
            {
                bool isMatch = !string.IsNullOrEmpty(value) &&
                               string.Equals(box.Content, value, StringComparison.OrdinalIgnoreCase);

                box.ColorBox           = isMatch ? Brushes.Green     : Brushes.Red;
                box.BackgroundBoxColor = isMatch ? Brushes.Green      : Brushes.Transparent;
                box.OpacityBackground  = isMatch ? 0.3               : (string.IsNullOrEmpty(value) ? 100 : 0.5);
            }

            // — Jump XML to first match —
            if (string.IsNullOrEmpty(value) || _codingTextControl?.Document == null) return;

            string pattern = $@"<String\b[^>]*\bCONTENT=""{Regex.Escape(value)}""[^>]*/>";
            Match  xmlMatch = Regex.Match(_codingTextControl.Text, pattern, RegexOptions.IgnoreCase);
            if (xmlMatch.Success)
            {
                _codingTextControl.Select(xmlMatch.Index, xmlMatch.Length);
                _codingTextControl.ScrollToLine(
                    _codingTextControl.Document.GetLineByOffset(xmlMatch.Index).LineNumber);
            }
        }

        #endregion

        public MainViewModel() { }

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

        [RelayCommand]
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

        [RelayCommand]
        private async Task SelectImageFiles()
        {
            try
            {
                const string filterExtensions = "*.pdf";
                string? imageFilePath = GetFilePath($"PDF files ({filterExtensions})", filterExtensions, "Open PDF file");
                if (imageFilePath == null) return;

                string imageName = Path.GetFileNameWithoutExtension(imageFilePath);
                string altoName = Path.GetFileNameWithoutExtension(GlobalXmlFilePath);

                if (!string.Equals(imageName, altoName, StringComparison.OrdinalIgnoreCase))
                {
                    InformationMessage("Image name and ALTO name must be the same", "Not Match");
                    return;
                }

                ImageFileName = Path.GetFileName(imageFilePath);

                BitmapImage bitmap = await LoadPdfPageAsync(imageFilePath);

                SelectedImageSource = bitmap;
                ImageWidth = bitmap.PixelWidth;
                ImageHeight = bitmap.PixelHeight;

                if (_codingTextControl != null)
                    ParseAlto(_codingTextControl.Text);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        /// <summary>
        /// Renders the first page of a PDF file to a BitmapImage
        /// using the built-in Windows.Data.Pdf WinRT API.
        /// </summary>
        private static async Task<BitmapImage> LoadPdfPageAsync(string pdfPath)
        {
            var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(pdfPath);
            var pdfDoc = await Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file);

            using var page = pdfDoc.GetPage(0);
            using var rasStream = new Windows.Storage.Streams.InMemoryRandomAccessStream();
            await page.RenderToStreamAsync(rasStream);

            var ms = new MemoryStream();
            await rasStream.AsStream().CopyToAsync(ms);
            ms.Position = 0;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = ms;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        #endregion

        #region Event Handlers

        [RelayCommand]
        private void XmlTextChanged()
        {
            // Edit restrictions guarantee only CONTENT values can change.
            // Coordinates never move → no need to call ParseAlto at all.
            // Just sync the Content property of the one model on the current line.
            try
            {
                SyncEditedModelContent();
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        /// <summary>
        /// Updates <see cref="AltoModel.Content"/> for the &lt;String&gt; tag on the
        /// current caret line — without touching coordinates or rebuilding the collection.
        /// </summary>
        private void SyncEditedModelContent()
        {
            if (_codingTextControl?.Document == null || AltoCollection.Count == 0) return;

            int caretOffset = _codingTextControl.CaretOffset;
            var line        = _codingTextControl.Document.GetLineByOffset(caretOffset);
            string lineText = _codingTextControl.Document.GetText(line);

            // Quick bail-out: only String tags carry HPOS
            if (!lineText.Contains("HPOS", StringComparison.OrdinalIgnoreCase)) return;

            // Parse every attribute on this one line
            var attrRegex = new Regex(@"(\w+)=""([^""]*)""", RegexOptions.Compiled);
            var attrs = attrRegex.Matches(lineText)
                .Cast<Match>()
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value,
                              StringComparer.OrdinalIgnoreCase);

            if (!attrs.TryGetValue("HPOS", out var hposStr) ||
                !attrs.TryGetValue("VPOS", out var vposStr)) return;

            if (!double.TryParse(hposStr, out double hpos) ||
                !double.TryParse(vposStr, out double vpos)) return;

            string newContent = attrs.TryGetValue("CONTENT", out var c) ? c : string.Empty;

            // Find and update only the matching model — O(n) but no collection rebuild
            var model = AltoCollection.FirstOrDefault(m =>
                Math.Abs(m.X - hpos) < 0.1 && Math.Abs(m.Y - vpos) < 0.1);

            if (model == null) return;

            model.Content    = newContent;
            model.IsRedacted = string.IsNullOrEmpty(newContent);
        }

        [RelayCommand]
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

        [RelayCommand]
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
                        string content = sElement.Attribute("CONTENT")?.Value ?? string.Empty;
                        AltoCollection.Add(new AltoModel
                        {
                            StringName = sElement.Attribute("ID")?.Value ?? string.Empty,
                            Content    = content,
                            X = hpos,
                            Y = vpos,
                            Width = width,
                            Height = height,
                            IsRedacted = string.IsNullOrEmpty(content),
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
                    box.OpacityBackground = 0.5;
                    box.BackgroundBoxColor = Brushes.Transparent;
                }
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #endregion

        #region Save and Insert

        [RelayCommand]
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

        [RelayCommand]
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
                int maxIdNum = 0;
                string idPrefix = "string_";

                foreach (Match m in idRegex.Matches(_codingTextControl.Text))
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
                _codingTextControl.Document.Insert(insertOffset, Environment.NewLine + "\t\t\t\t\t\t\t" + newTag);
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }

        #endregion


        /// <summary>
        /// Clears the CONTENT attribute value of the currently selected &lt;String&gt; tag.
        /// </summary>
        [RelayCommand]
        private void ClearSelectedContent()
        {
            try
            {
                if (_codingTextControl?.Document == null) return;

                string fullText = _codingTextControl.Text;
                int caretOrSelStart = _codingTextControl.SelectionStart;
                int selectionLength = _codingTextControl.SelectionLength;

                var stringRegex = new Regex(@"<String\b[^>]*/?>", RegexOptions.Compiled | RegexOptions.Singleline);

                foreach (Match match in stringRegex.Matches(fullText))
                {
                    bool overlaps = selectionLength > 0
                        ? caretOrSelStart >= match.Index && caretOrSelStart < match.Index + match.Length
                        : caretOrSelStart >= match.Index && caretOrSelStart <= match.Index + match.Length;

                    if (!overlaps) continue;

                    string oldTag = match.Value;
                    string newTag = Regex.Replace(oldTag, @"CONTENT=""[^""]*""", @"CONTENT=""""");

                    if (oldTag == newTag) break; // already empty or absent

                    _codingTextControl.Document.Replace(match.Index, match.Length, newTag);
                    _codingTextControl.Select(match.Index, newTag.Length);
                    break;
                }
            }
            catch (Exception ex) { ErrorMessage(ex); }
        }


        /// <summary>
        /// Click a bounding box on the image → select and scroll to the matching &lt;String&gt; tag in the XML editor.
        /// </summary>
        [RelayCommand]
        private void BoxClicked(AltoModel clickedBox)
        {
            try
            {
                if (clickedBox == null || _codingTextControl?.Document == null) return;

                string fullText = _codingTextControl.Text;

                Regex stringRegex = new Regex(@"<String\b[^>]*/?>", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase);
                Regex attrRegex = new Regex(@"(\w+)=""([^""]*)""", RegexOptions.Compiled);

                foreach (Match match in stringRegex.Matches(fullText))
                {
                    var attrs = attrRegex.Matches(match.Value).Cast<Match>()
                        .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

                    if (!attrs.ContainsKey("HPOS") || !attrs.ContainsKey("VPOS") ||
                        !attrs.ContainsKey("WIDTH") || !attrs.ContainsKey("HEIGHT"))
                        continue;

                    if (Math.Abs(double.Parse(attrs["HPOS"]) - clickedBox.X) < 0.1 &&
                        Math.Abs(double.Parse(attrs["VPOS"]) - clickedBox.Y) < 0.1 &&
                        Math.Abs(double.Parse(attrs["WIDTH"]) - clickedBox.Width) < 0.1 &&
                        Math.Abs(double.Parse(attrs["HEIGHT"]) - clickedBox.Height) < 0.1)
                    {
                        _codingTextControl.Select(match.Index, match.Length);
                        _codingTextControl.ScrollToLine(_codingTextControl.Document.GetLineByOffset(match.Index).LineNumber);
                        _codingTextControl.Focus();

                        // Reflect CONTENT in the textbox (also triggers highlight via OnSelectedStringContentChanged)
                        SelectedStringContent = attrs.TryGetValue("CONTENT", out var c) ? c : string.Empty;

                        new SelectedStringChanged().AvalonTextSelectionChanged(_codingTextControl, AltoCollection);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage(ex);
            }
        }


       
    }
}
