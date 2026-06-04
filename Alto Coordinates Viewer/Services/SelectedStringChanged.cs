using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Media;
using Alto_Coordinates_Viewer.MVVM.Model;
using ICSharpCode.AvalonEdit;

namespace Alto_Coordinates_Viewer.Services
{
    public class SelectedStringChanged : Abstract.ViewBaseModel
    {
        private static readonly Regex TagRegex = new(@"<String\b[^>]*/?>", RegexOptions.Compiled | RegexOptions.Singleline);
        private static readonly Regex AttrRegex = new(@"(\w+)=""([^""]*)""", RegexOptions.Compiled);

        public void AvalonTextSelectionChanged(TextEditor editor, ObservableCollection<AltoModel> altoCollection)
        {
            try
            {
                string selectedText = editor.TextArea.Selection.GetText()?.Trim() ?? string.Empty;

                Match tagMatch = TagRegex.Match(selectedText);
                bool isStringTag = tagMatch.Success && tagMatch.Value.TrimStart().StartsWith("<String");

                Dictionary<string, string>? attrs = isStringTag
                    ? AttrRegex.Matches(tagMatch.Value)
                        .Cast<Match>()
                        .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value)
                    : null;

                bool hasCoords = isStringTag &&
                    attrs!.ContainsKey("HPOS") && attrs.ContainsKey("VPOS") &&
                    attrs.ContainsKey("WIDTH") && attrs.ContainsKey("HEIGHT");

                if (hasCoords)
                {
                    double sx = double.Parse(attrs!["HPOS"]);
                    double sy = double.Parse(attrs["VPOS"]);
                    double sw = double.Parse(attrs["WIDTH"]);
                    double sh = double.Parse(attrs["HEIGHT"]);

                    foreach (var word in altoCollection)
                    {
                        if (Math.Abs(word.X - sx) < 0.1 &&
                            Math.Abs(word.Y - sy) < 0.1 &&
                            Math.Abs(word.Width - sw) < 0.1 &&
                            Math.Abs(word.Height - sh) < 0.1)
                        {
                            word.ColorBox = Brushes.Green;
                            word.OpacityBackground = 0.3;
                            word.BackgroundBoxColor = Brushes.Green;
                        }
                        else
                        {
                            word.ColorBox = Brushes.Red;
                            word.OpacityBackground = 100;
                            word.BackgroundBoxColor = Brushes.Transparent;
                        }
                    }
                }
                else
                {
                    foreach (var word in altoCollection)
                    {
                        word.ColorBox = Brushes.Red;
                        word.OpacityBackground = 100;
                        word.BackgroundBoxColor = Brushes.Transparent;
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
