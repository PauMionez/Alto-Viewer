using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Redaction_Tool_2026.MVVM.Model
{
    public class AltoModel : ObservableObject
    {
        private string _stringName = string.Empty;
        public string StringName
        {
            get => _stringName;
            set => SetProperty(ref _stringName, value);
        }

        private string _content = string.Empty;
        public string Content
        {
            get => _content;
            set => SetProperty(ref _content, value);
        }

        private double _x;
        public double X { get => _x; set => SetProperty(ref _x, value); }

        private double _y;
        public double Y { get => _y; set => SetProperty(ref _y, value); }

        private double _width;
        public double Width { get => _width; set => SetProperty(ref _width, value); }

        private double _height;
        public double Height { get => _height; set => SetProperty(ref _height, value); }

        private double _scaledX;
        public double ScaledX { get => _scaledX; set => SetProperty(ref _scaledX, value); }

        private double _scaledY;
        public double ScaledY { get => _scaledY; set => SetProperty(ref _scaledY, value); }

        private double _scaledWidth;
        public double ScaledWidth { get => _scaledWidth; set => SetProperty(ref _scaledWidth, value); }

        private double _scaledHeight;
        public double ScaledHeight { get => _scaledHeight; set => SetProperty(ref _scaledHeight, value); }

        private Brush _colorBox = Brushes.Red;
        public Brush ColorBox { get => _colorBox; set => SetProperty(ref _colorBox, value); }

        private int _boxTickness = 5;
        public int BoxTickness { get => _boxTickness; set => SetProperty(ref _boxTickness, value); }

        private Brush _backgroundBoxColor = Brushes.Transparent;
        public Brush BackgroundBoxColor { get => _backgroundBoxColor; set => SetProperty(ref _backgroundBoxColor, value); }

        private double _opacityBackground = 100;
        public double OpacityBackground { get => _opacityBackground; set => SetProperty(ref _opacityBackground, value); }

        private bool _isRedacted;
        public bool IsRedacted { get => _isRedacted; set => SetProperty(ref _isRedacted, value); }
    }
}
