using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public partial class PeriodPickerView : UserControl
    {
        private static readonly PeriodKind[] Kinds = { PeriodKind.Week, PeriodKind.Month, PeriodKind.Year };

        // Back-left, back-right, then the period's top game in front.
        private static readonly double[] FanAngle = { -9, 8, -2 };
        private static readonly double[] FanX = { -175, 175, 0 };
        private static readonly double[] FanY = { 34, 20, 0 };

        public event Action<WrappedReport> Launch;

        private readonly LibrarySnapshot snap;
        private readonly CalcOptions opts;
        private readonly Action<GameInfo> setBackdrop;
        private readonly Dictionary<PeriodKind, IReadOnlyList<Period>> available = new Dictionary<PeriodKind, IReadOnlyList<Period>>();
        private readonly Dictionary<Period, WrappedReport> reports = new Dictionary<Period, WrappedReport>();
        private readonly Dictionary<PeriodKind, Button> tabs = new Dictionary<PeriodKind, Button>();
        private PeriodKind kind = PeriodKind.Month;
        private int index; // 0 = newest period of the kind

        public PeriodPickerView(LibrarySnapshot snap, CalcOptions opts, DayOfWeek firstDay, Action<GameInfo> setBackdrop, Period? initial = null)
        {
            InitializeComponent();
            this.snap = snap;
            this.opts = opts;
            this.setBackdrop = setBackdrop;
            foreach (var k in Kinds)
            {
                available[k] = PeriodAvailability.Available(k, snap.Sessions, snap.Achievements, firstDay, opts.NowLocal);
                var tab = new Button { Content = Loc.Get("LOCWrapped_Kind_" + k), Margin = new Thickness(0, 0, 12, 0) };
                tab.SetResourceReference(StyleProperty, "Pill");
                var captured = k;
                tab.Click += (_, __) => SelectKind(captured);
                tabs[k] = tab;
                Tabs.Children.Add(tab);
            }
            LaunchButton.Content = Loc.Get("LOCWrapped_Picker_Launch");
            Keys.Text = Loc.Get("LOCWrapped_Picker_Keys");
            Hint.Text = snap.HasAchievements ? "" : Loc.Get("LOCWrapped_AchievementsHint");
            Hint.Visibility = snap.HasAchievements ? Visibility.Collapsed : Visibility.Visible;
            if (initial.HasValue && available[initial.Value.Kind].Contains(initial.Value))
            {
                kind = initial.Value.Kind;
                index = available[kind].ToList().IndexOf(initial.Value);
            }
            Loaded += (_, __) => Refresh(true);
        }

        private Period? Selected => available[kind].Count == 0 ? (Period?)null : available[kind][index];

        private WrappedReport Report(Period p)
        {
            if (!reports.TryGetValue(p, out var r))
                reports[p] = r = WrappedCalculator.Calculate(p, snap.Sessions, snap.Achievements, snap.Library, opts);
            return r;
        }

        public void SelectKind(PeriodKind k)
        {
            if (k == kind) return;
            // Keep the moment: March 2026 → 2026 → the newest week of March that has data.
            var prev = Selected;
            kind = k;
            var list = available[kind];
            index = 0;
            if (prev.HasValue)
            {
                var overlap = Enumerable.Range(0, list.Count).Where(i => list[i].Start < prev.Value.End && list[i].End > prev.Value.Start).DefaultIfEmpty(-1).First();
                var older = Enumerable.Range(0, list.Count).Where(i => list[i].Start < prev.Value.Start).DefaultIfEmpty(-1).First();
                index = overlap >= 0 ? overlap : older >= 0 ? older : 0;
            }
            Refresh(true);
        }

        private void Step(int delta)
        {
            var next = index + delta;
            if (next < 0 || next >= available[kind].Count) return;
            index = next;
            Refresh(true);
        }

        /// <summary>Re-applies the backdrop when the story closes and the picker comes back.</summary>
        public void Refresh(bool animate)
        {
            foreach (var kv in tabs)
            {
                var on = kv.Key == kind;
                kv.Value.Background = on ? (Brush)FindResource("Paper") : new SolidColorBrush(Color.FromArgb(0x1F, 255, 255, 255));
                kv.Value.Foreground = on ? (Brush)FindResource("Ink") : (Brush)FindResource("Paper");
                kv.Value.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            }

            var p = Selected;
            OlderButton.IsEnabled = p.HasValue && index < available[kind].Count - 1;
            NewerButton.IsEnabled = p.HasValue && index > 0;
            LaunchButton.Visibility = p.HasValue ? Visibility.Visible : Visibility.Collapsed;
            Fan.Children.Clear();

            if (!p.HasValue)
            {
                KindLine.Text = Format.ByKind("LOCWrapped_Intro_Title", kind);
                PeriodText.Text = "";
                Preview.Text = Loc.Get("LOCWrapped_Picker_Empty");
                return;
            }

            var r = Report(p.Value);
            KindLine.Text = Format.ByKind("LOCWrapped_Intro_Title", kind);
            PeriodText.Text = Format.PeriodLabel(p.Value);
            var hours = Format.HoursShort(r.TotalTime);
            var games = Format.Count("LOCWrapped_Games", r.DistinctGames);
            Preview.Text = r.TotalTime == TimeSpan.Zero
                ? Loc.Format("LOCWrapped_Picker_PreviewUnlocksOnly", Format.Count("LOCWrapped_Unlocks", r.UnlockCount))
                : r.UnlockCount > 0
                ? Loc.Format("LOCWrapped_Picker_PreviewUnlocks", hours, games, Format.Count("LOCWrapped_Unlocks", r.UnlockCount))
                : Loc.Format("LOCWrapped_Picker_Preview", hours, games);

            var covers = r.PlayedGames.Select(snap.Library.Find).Where(g => g != null && ArtCache.Cover(g) != null).Take(3).ToList();
            setBackdrop(covers.FirstOrDefault() ?? r.PlayedGames.Select(snap.Library.Find).FirstOrDefault());
            BuildFan(covers);

            if (!animate) return;
            Anim.FadeUp(PeriodBox, 0, 24, 520);
            var step = 0;
            foreach (UIElement card in Fan.Children) Anim.Reveal(card, 60 * step++, 0.92, 700);
        }

        /// <summary>Fan slots drawn back to front: 0 and 1 are behind, 2 (the period's top game) is in front.</summary>
        public static int[] FanSlots(int covers) =>
            covers <= 0 ? new int[0] : covers == 1 ? new[] { 2 } : covers == 2 ? new[] { 1, 2 } : new[] { 0, 1, 2 };

        private void BuildFan(IReadOnlyList<GameInfo> covers)
        {
            var slots = FanSlots(covers.Count);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var game = covers[slots.Length - 1 - i];
                var front = slot == 2;
                var card = new Border
                {
                    Width = 380, Height = 532, CornerRadius = new CornerRadius(16),
                    Background = new ImageBrush(ArtCache.Cover(game)) { Stretch = Stretch.UniformToFill },
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Opacity = front ? 1 : 0.88,
                    Effect = front ? new DropShadowEffect { BlurRadius = 60, ShadowDepth = 18, Opacity = 0.55, Direction = 270 } : null
                };
                var tg = new TransformGroup();
                tg.Children.Add(new RotateTransform(FanAngle[slot]));
                tg.Children.Add(new TranslateTransform(FanX[slot], FanY[slot]));
                // Wrapped in a panel: Anim.Reveal owns the element's RenderTransform, the fan pose stays on the card.
                card.RenderTransform = tg;
                var holder = new Grid();
                holder.Children.Add(card);
                Fan.Children.Add(holder);
            }
        }

        public bool HandleKey(Key key)
        {
            switch (key)
            {
                case Key.Left: Step(1); return true;
                case Key.Right: Step(-1); return true;
                case Key.Up: SelectKind(Kinds[(Array.IndexOf(Kinds, kind) + 2) % 3]); return true;
                case Key.Down: SelectKind(Kinds[(Array.IndexOf(Kinds, kind) + 1) % 3]); return true;
                case Key.Enter: case Key.Space: Launch_Click(this, null); return true;
                default: return false;
            }
        }

        private void Launch_Click(object sender, RoutedEventArgs e)
        {
            var p = Selected;
            if (p.HasValue) Launch?.Invoke(Report(p.Value));
        }

        private void Older_Click(object sender, RoutedEventArgs e) => Step(1);
        private void Newer_Click(object sender, RoutedEventArgs e) => Step(-1);
    }
}
