using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class SummarySlide : SlideBase
    {
        private WrappedReport report;
        private LibraryView lib;

        public override bool ForOneGame => true;
        public SummarySlide()
        {
            InitializeComponent();
            Perf.Still(CardHost);
        }

        public override bool HasData(WrappedReport r) => !r.IsEmpty;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            if (!Perf.Shadows) CardFrame.Effect = null;
            report = r;
            this.lib = lib;
            Featured = r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            Music = Featured;
            Title.Text = Loc.Get("LOCWrapped_Summary_Title");
            Sub.Text = Loc.Get("LOCWrapped_Summary_Sub");
            ExportButton.Content = Loc.Get("LOCWrapped_Summary_Export");
            CopyButton.Content = Loc.Get("LOCWrapped_Summary_Copy");
            VideoButton.Content = Loc.Get("LOCWrapped_Summary_Video");
            GifButton.Content = Loc.Get("LOCWrapped_Summary_Gif");
            if (!Mp4Writer.Available) VideoButton.Visibility = Visibility.Collapsed; // Windows "N" without its media pack
            WideButton.Content = Loc.Get("LOCWrapped_Summary_Wide");
            TallButton.Content = Loc.Get("LOCWrapped_Summary_Tall");
            ShowCard();
        }

        private bool wide = true;

        private void Wide_Click(object sender, RoutedEventArgs e) { wide = true; ShowCard(); }
        private void Tall_Click(object sender, RoutedEventArgs e) { wide = false; ShowCard(); }

        /// <summary>Previews the chosen format: the card on screen is the one Export and Copy produce.</summary>
        private void ShowCard()
        {
            var size = SummaryCard.ShareSize(wide);
            CardHost.Width = CardHost.Height * size.Width / size.Height;
            CardClip.OpacityMask = new VisualBrush(new Border { Width = CardHost.Width, Height = CardHost.Height, CornerRadius = new CornerRadius(28), Background = Brushes.Black });
            CardBox.Child = SummaryCard.BuildShare(report, lib, wide);
            Select(WideButton, wide);
            Select(TallButton, !wide);
        }

        private static void Select(Button b, bool on)
        {
            if (on)
            {
                b.SetResourceReference(BackgroundProperty, "Paper");
                b.SetResourceReference(ForegroundProperty, "Ink");
            }
            else
            {
                b.ClearValue(BackgroundProperty);
                b.ClearValue(ForegroundProperty);
            }
        }

        // A fresh card each time (an element lives in one visual tree), rendered at the size the settings pick.
        private System.Windows.Media.Imaging.BitmapSource RenderCard()
        {
            var size = SummaryCard.ShareSize(wide);
            return Perf.Export(() => ShareCardExporter.Render(SummaryCard.BuildShare(report, lib, wide), (int)size.Width, (int)size.Height, Settings.ImageHeight / 1080.0));
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "PNG|*.png",
                FileName = FileBase() + ".png"
            };
            var owner = Window.GetWindow(this);
            var saved = dialog.ShowDialog(owner) == true;
            owner?.Activate(); // Windows hands focus back to Playnite's window, which would then cover Wrapped
            if (!saved) return;
            try
            {
                ShareCardExporter.RetryWithFreedMemory(() => ShareCardExporter.SavePng(RenderCard(), dialog.FileName));
                Flash(ExportButton, "LOCWrapped_Summary_Exported", "LOCWrapped_Summary_Export");
            }
            catch (Exception ex)
            {
                Playnite.SDK.LogManager.GetLogger().Error(ex, "PNG export failed");
                ShowFailure(ex);
            }
        }

        private void ShowFailure(Exception ex)
        {
            var owner = Window.GetWindow(this);
            if (!(ex is OutOfMemoryException)) MessageBox.Show(owner, ex.Message, "Playnite Wrapped");
            else if (MessageBox.Show(owner, Loc.Format("LOCWrapped_Summary_NoMemory", Settings.ImageHeight), "Playnite Wrapped", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                WrappedPlugin.OpenSettings();
        }

        private string FileBase() => "Wrapped-" + string.Concat(Format.PeriodLabel(report.Period).Split(Path.GetInvalidFileNameChars())).Replace(' ', '-');

        /// <summary>The window renders the story into this file and shows the progress.</summary>
        public event Action<string> VideoRequested;

        /// <summary>Read at each export: the image size can change while the story is open.</summary>
        public WrappedSettings Settings { get; set; }

        /// <summary>The MP4's size and frame rate from the settings, shown in the save dialog.</summary>
        public string VideoFormat { get; set; } = "MP4";

        private void Video_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = sender == GifButton ? Loc.Get("LOCWrapped_Video_Gif") + "|*.gif" : VideoFormat + "|*.mp4",
                FileName = FileBase()
            };
            var owner = Window.GetWindow(this);
            var saved = dialog.ShowDialog(owner) == true;
            owner?.Activate();
            if (saved) VideoRequested?.Invoke(dialog.FileName);
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShareCardExporter.RetryWithFreedMemory(() => Clipboard.SetImage(RenderCard()));
                Flash(CopyButton, "LOCWrapped_Summary_Copied", "LOCWrapped_Summary_Copy");
            }
            catch (Exception ex)
            {
                // The clipboard can be locked by another app for a moment.
                Playnite.SDK.LogManager.GetLogger().Warn(ex, "Clipboard copy failed");
                ShowFailure(ex);
            }
        }

        private static void Flash(Button b, string doneKey, string backKey)
        {
            b.Content = Loc.Get(doneKey);
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
            t.Tick += (_, __) => { t.Stop(); b.Content = Loc.Get(backKey); };
            t.Start();
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.FadeUp(Sub, 150);
            Anim.Reveal(CardHost, 200, 0.86, 1300);
            Anim.FadeUp(Actions, 900);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(15);
    }
}
