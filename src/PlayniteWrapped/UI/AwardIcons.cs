using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>Line icons on a 24×24 grid, drawn with a stroke (not filled).</summary>
    public static class AwardIcons
    {
        public const string Trophy = "M8,4 H16 V10 A4,4 0 0 1 8,10 Z M8,6 H5 A3,3 0 0 0 8,11 M16,6 H19 A3,3 0 0 1 16,11 M12,14 V18 M8,21 H16 M9,18 H15";

        private static readonly Dictionary<AwardId, string> data = new Dictionary<AwardId, string>
        {
            [AwardId.Marathon] = "M12,6 A8,8 0 1 1 11.99,6 M12,10 V14 L15,16 M10,2 H14 M12,2 V6",
            [AwardId.NightOwl] = "M20,14.5 A8.5,8.5 0 1 1 9.5,4 A6.5,6.5 0 0 0 20,14.5 Z",
            [AwardId.EarlyBird] = "M12,8 A4,4 0 1 1 11.99,8 M12,2 V4 M12,20 V22 M2,12 H4 M20,12 H22 M4.9,4.9 L6.3,6.3 M17.7,17.7 L19.1,19.1 M4.9,19.1 L6.3,17.7 M17.7,6.3 L19.1,4.9",
            [AwardId.Loyal] = "M12,20 C12,20 3,14.5 3,8.5 A4.5,4.5 0 0 1 12,6.5 A4.5,4.5 0 0 1 21,8.5 C21,14.5 12,20 12,20 Z",
            [AwardId.Explorer] = "M12,3 A9,9 0 1 1 11.99,3 M15.5,8.5 L13.5,13.5 L8.5,15.5 L10.5,10.5 Z",
            [AwardId.Regular] = "M4,6 H20 V20 H4 Z M4,10 H20 M8,3 V7 M16,3 V7 M9,15 L11,17 L15,13",
            [AwardId.WeekendWarrior] = "M13,2 L5,13 H11 L10,22 L19,10 H13 Z",
            [AwardId.Retro] = "M7,8 H17 A5,5 0 0 1 17,18 C15,18 14,15.5 12,15.5 C10,15.5 9,18 7,18 A5,5 0 0 1 7,8 Z M7,11 V15 M5,13 H9 M16,12 L16.1,12 M18,14 L18.1,14",
            [AwardId.RareHunter] = "M6,3 H18 L22,9 L12,21 L2,9 Z M2,9 H22 M12,21 L8,9 L10,3 M12,21 L16,9 L14,3",
            [AwardId.Completionist] = "M12,3 A9,9 0 1 1 11.99,3 M8,12 L11,15 L16,9",
            [AwardId.Versatile] = "M12,3 L21,8 L12,13 L3,8 Z M3,12.5 L12,17.5 L21,12.5 M3,17 L12,22 L21,17",
        };

        public static Geometry Get(AwardId id) => Parse(data[id]);

        /// <summary>The award's round medal, tinted with the given colour.</summary>
        public static Grid Medal(AwardId id, double size, Color accent)
        {
            var medal = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Left };
            medal.Children.Add(new Ellipse
            {
                Fill = new LinearGradientBrush(ArtCache.Mix(accent, Colors.White, 0.45), ArtCache.Mix(accent, Color.FromRgb(0x14, 0x0F, 0x2E), 0.45), 45),
                Stroke = new SolidColorBrush(Color.FromArgb(0x66, 255, 255, 255)), StrokeThickness = 3
            });
            medal.Children.Add(Line(Get(id), 1.7, size * 0.27));
            return medal;
        }

        /// <summary>A white line icon.</summary>
        public static Path Line(Geometry g, double thickness, double margin = 0) => new Path
        {
            Data = g, Stroke = Brushes.White, StrokeThickness = thickness, Stretch = Stretch.Uniform,
            StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Margin = new Thickness(margin)
        };

        public static Geometry Parse(string path)
        {
            var g = Geometry.Parse(path);
            g.Freeze();
            return g;
        }
    }
}
