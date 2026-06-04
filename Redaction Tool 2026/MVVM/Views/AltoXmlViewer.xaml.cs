using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Redaction_Tool_2026.MVVM.ViewModel;

namespace Redaction_Tool_2026.MVVM.Views
{
    public partial class AltoXmlViewer : UserControl
    {
        private MainViewModel? ViewModel => DataContext as MainViewModel;

        // Pre-compiled regex — matches the VALUE inside CONTENT="…"
        private static readonly Regex ContentValueRegex =
            new(@"CONTENT=""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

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

            // ── Restrict editing to CONTENT="…" values only ──────────────────────
            avalonTextEditor.AllowDrop = false; // block drag-drop edits
            avalonTextEditor.TextArea.TextEntering  += TextArea_TextEntering;
            avalonTextEditor.TextArea.PreviewKeyDown += TextArea_PreviewKeyDown;
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns (lineText, lineOffset) for the line that contains <paramref name="offset"/>.
        /// Scanning only one line is vastly faster than scanning the whole document.
        /// </summary>
        private (string lineText, int lineOffset) GetLineAt(int offset)
        {
            var line = avalonTextEditor.Document.GetLineByOffset(offset);
            return (avalonTextEditor.Document.GetText(line), line.Offset);
        }

        /// <summary>
        /// True when the current caret / selection is entirely inside a CONTENT="…" value.
        /// Only scans the current line — ALTO String tags are always single-line.
        /// </summary>
        private bool IsEditAllowed()
        {
            if (avalonTextEditor.Document == null) return false;

            int selStart = avalonTextEditor.SelectionStart;
            int selEnd   = selStart + avalonTextEditor.SelectionLength;

            var (lineText, lineOffset) = GetLineAt(selStart);

            foreach (Match m in ContentValueRegex.Matches(lineText))
            {
                int vStart = lineOffset + m.Groups[1].Index;
                int vEnd   = vStart + m.Groups[1].Length;

                if (selStart >= vStart && selEnd <= vEnd)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// True when the character that Delete/Backspace would remove is inside a CONTENT value.
        /// </summary>
        private bool IsDeleteAllowed(bool forward)
        {
            if (avalonTextEditor.Document == null) return false;

            if (avalonTextEditor.SelectionLength > 0)
                return IsEditAllowed();

            int caret     = avalonTextEditor.CaretOffset;
            int delOffset = forward ? caret : caret - 1;

            if (delOffset < 0 || delOffset >= avalonTextEditor.Document.TextLength)
                return false;

            var (lineText, lineOffset) = GetLineAt(delOffset);

            foreach (Match m in ContentValueRegex.Matches(lineText))
            {
                int vStart = lineOffset + m.Groups[1].Index;
                int vEnd   = vStart + m.Groups[1].Length;

                if (delOffset >= vStart && delOffset < vEnd)
                    return true;
            }
            return false;
        }

        // ── Event handlers ───────────────────────────────────────────────────────

        /// <summary>
        /// Intercepts all printable character input (typing, paste-as-text).
        /// </summary>
        private void TextArea_TextEntering(object sender, TextCompositionEventArgs e)
        {
            if (!IsEditAllowed())
                e.Handled = true;
        }

        /// <summary>
        /// Intercepts key-level operations that bypass TextEntering
        /// (Delete, Backspace, Ctrl+V, Ctrl+X, etc.).
        /// </summary>
        private void TextArea_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool ctrl  = (e.KeyboardDevice.Modifiers & ModifierKeys.Control) != 0;
            bool shift = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift)   != 0;

            // ── Always allow: navigation, modifier-only, function keys ──────────
            switch (e.Key)
            {
                case Key.Left: case Key.Right: case Key.Up: case Key.Down:
                case Key.Home: case Key.End:  case Key.PageUp: case Key.PageDown:
                case Key.LeftCtrl:  case Key.RightCtrl:
                case Key.LeftShift: case Key.RightShift:
                case Key.LeftAlt:   case Key.RightAlt:
                case Key.CapsLock:  case Key.Escape:
                case Key.F1: case Key.F2: case Key.F3: case Key.F4:
                case Key.F5: case Key.F6: case Key.F7: case Key.F8:
                case Key.F9: case Key.F10: case Key.F11: case Key.F12:
                    return;
            }

            // ── Always allow: Ctrl+C, Ctrl+A, Ctrl+Z, Ctrl+Y, Ctrl+F ───────────
            if (ctrl && !shift)
            {
                switch (e.Key)
                {
                    case Key.C: // copy
                    case Key.A: // select all
                    case Key.Z: // undo
                    case Key.Y: // redo
                    case Key.F: // find
                        return;
                }
            }

            // ── Delete / Backspace — check char-level boundary ───────────────────
            if (e.Key == Key.Delete)
            {
                if (!IsDeleteAllowed(forward: true))
                    e.Handled = true;
                return;
            }
            if (e.Key == Key.Back)
            {
                if (!IsDeleteAllowed(forward: false))
                    e.Handled = true;
                return;
            }

            // ── All other keys (Ctrl+V, Ctrl+X, Enter, Tab, printable …) ─────────
            if (!IsEditAllowed())
                e.Handled = true;
        }
    }
}
