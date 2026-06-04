using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Win32;

namespace Alto_Coordinates_Viewer.Abstract
{
    public abstract class ViewBaseModel : ObservableObject
    {
        protected virtual string ApplicationName => "Alto Coordinates Viewer 2026";
        protected virtual Version AppVersion => new Version(1, 0, 0, 0);
        public string Title => $"{ApplicationName} v{AppVersion}";

        #region Dialog Functions

        public static void ErrorMessage(Exception ex)
        {
            try
            {
                var stackTrace = new StackTrace(ex);
                var method = stackTrace.GetFrame(stackTrace.FrameCount - 1)?.GetMethod();
                string titleText = method?.Name ?? "Error";
                MessageBox.Show(
                    $"{ex.Message}\n\n{ex.StackTrace}\n\nPlease screenshot and send procedures on how this error occurred. Thank you.",
                    titleText, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
        }

        public static void InformationMessage(string message, string title = "Information")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static void WarningMessage(string message, string title = "Warning")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static MessageBoxResult YesNoCancelDialog(string message)
        {
            return MessageBox.Show(message, "Confirmation", MessageBoxButton.YesNoCancel, MessageBoxImage.Information);
        }

        #endregion

        #region File Dialogs

        public string? GetFilePath(string displayName, string extensionList, string title)
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                Filter = $"{displayName}|{extensionList}"
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public List<string>? GetFilePaths(string displayName, string extensionList, string title)
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                Filter = $"{displayName}|{extensionList}",
                Multiselect = true
            };
            return dialog.ShowDialog() == true ? dialog.FileNames.ToList() : null;
        }

        public string? GetFolderPath(string title, bool isMultiSelect = false)
        {
            var dialog = new OpenFolderDialog { Title = title };
            return dialog.ShowDialog() == true ? dialog.FolderName : null;
        }

        public string? ShowSaveDialog(string defaultFileName = "Name", string rawDisplayName = "PNG Image", string extensionList = "*.png")
        {
            var dialog = new SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = ".png",
                Filter = $"{rawDisplayName}|{extensionList}"
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        #endregion

        #region Utilities

        public static string CreateMD5(string input)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            byte[] hash = md5.ComputeHash(System.Text.Encoding.ASCII.GetBytes(input));
            return string.Concat(hash.Select(b => b.ToString("X2")));
        }

        public static bool IsFileBeingUsed(string filePath)
        {
            try
            {
                using var fs = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
                return false;
            }
            catch (IOException) { return true; }
        }

        public static string GetRelativePath(string basePath, string fullPath)
        {
            var baseUri = new Uri(basePath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar);
            var fullUri = new Uri(fullPath);
            return Uri.UnescapeDataString(baseUri.MakeRelativeUri(fullUri).ToString()
                .Replace('/', Path.DirectorySeparatorChar));
        }

        public string GetExcelColumnName(int columnNumber)
        {
            string columnName = string.Empty;
            int dividend = columnNumber;
            while (dividend > 0)
            {
                int modulo = (dividend - 1) % 26;
                columnName = Convert.ToChar(65 + modulo) + columnName;
                dividend = (dividend - modulo) / 26;
            }
            return columnName;
        }

        #endregion
    }

    public static class ObservableCollectionExtensions
    {
        public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
        {
            ArgumentNullException.ThrowIfNull(collection);
            ArgumentNullException.ThrowIfNull(items);
            foreach (var item in items)
                collection.Add(item);
        }
    }
}
