using System.Text.RegularExpressions;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace Alto_Coordinates_Viewer.Services
{
    public class TagChangeColor : DocumentColorizingTransformer
    {
        private readonly Regex _linkRegex = new(@"https?:\/\/[^\s""<>]+", RegexOptions.Compiled);
        private readonly Regex _tagRegex = new(@"<\??/?[\w:.-]+", RegexOptions.Compiled);
        private readonly Regex _tagEndRegex = new(@"(\?>|/>|>)", RegexOptions.Compiled);
        private readonly Regex _attributeRegex = new(@"[\w:.-]+(?=\s*=)", RegexOptions.Compiled);
        private readonly Regex _attributeValueRegex = new("\"([^\"]*)\"", RegexOptions.Compiled);
        private readonly Regex _equalQuoteRegex = new(@"=\s*[""']", RegexOptions.Compiled);
        private readonly Regex _textContentRegex = new(@">(.*?)<", RegexOptions.Compiled);

        protected override void ColorizeLine(DocumentLine line)
        {
            string text = CurrentContext.Document.GetText(line);

            foreach (Match m in _tagRegex.Matches(text))
                SetColor(line, m, Color.FromRgb(86, 156, 214));

            foreach (Match m in _tagEndRegex.Matches(text))
                SetColor(line, m, Color.FromRgb(86, 156, 214));

            foreach (Match m in _attributeRegex.Matches(text))
                SetColor(line, m, Color.FromRgb(156, 220, 254));

            foreach (Match m in _attributeValueRegex.Matches(text))
                SetColor(line, m, _linkRegex.IsMatch(m.Value)
                    ? Color.FromRgb(255, 192, 0)
                    : Color.FromRgb(206, 145, 120));

            foreach (Match m in _equalQuoteRegex.Matches(text))
                SetColor(line, m, Color.FromRgb(206, 145, 120));

            foreach (Match m in _textContentRegex.Matches(text))
                SetColor(line, m, Color.FromRgb(212, 212, 212));
        }

        private void SetColor(DocumentLine line, Match match, Color color)
        {
            if (!match.Success) return;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            ChangeLinePart(
                line.Offset + match.Index,
                line.Offset + match.Index + match.Length,
                el =>
                {
                    el.TextRunProperties.SetForegroundBrush(brush);
                    el.TextRunProperties.SetTextDecorations(null);
                });
        }
    }
}
