using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>The whole period on one frieze; each game pops in when the playhead reaches its first session.</summary>
    public partial class TimelineSlide : SlideBase
    {
        private const double X0 = 150, View = 1620, Axis = 700, CoverW = 100, StartMs = 600, ScrollMs = 9000;
        private const int MaxGames = 40;
        private static readonly double[] Lanes = { Axis - 24 - CoverW * 4 / 3, Axis + 60, Axis - 174 - CoverW * 4 / 3, Axis + 210 };

        private readonly List<KeyValuePair<UIElement, double>> pops = new List<KeyValuePair<UIElement, double>>();
        private readonly TranslateTransform head = new TranslateTransform();

        public TimelineSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Timeline.Count >= 2;

        public override TimeSpan Duration => TimeSpan.FromMilliseconds(StartMs + ScrollMs + 1500);

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var p = r.Period;
            Lead.Text = Loc.Get("LOCWrapped_Timeline_Lead");
            Playhead.RenderTransform = head;
            Title.Text = Format.ByKind("LOCWrapped_Timeline_Title", p.Kind);
            Func<DateTime, double> x = t => X0 + (t - p.Start).TotalSeconds / (p.End - p.Start).TotalSeconds * View;

            var line = new Rectangle { Width = View, Height = 2, Fill = Brushes.White, Opacity = 0.35 };
            Place(line, X0, Axis);
            for (var d = p.Start; d < p.End; d = d.AddDays(1))
            {
                if (p.Kind == PeriodKind.Year && d.Day != 1) continue;
                var label = p.Kind == PeriodKind.Week ? d.ToString("ddd d", Loc.Culture) : p.Kind == PeriodKind.Month ? (d.Day % 2 == 1 ? d.Day.ToString() : "") : d.ToString("MMM", Loc.Culture);
                Place(new Rectangle { Width = 2, Height = 14, Fill = Brushes.White, Opacity = 0.5 }, x(d), Axis - 6);
                var t = Text(label, "Lead", 22);
                t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                Place(t, x(d) + 6, Axis + 12);
            }

            var keep = new HashSet<Guid>(r.PlayedGames.Take(MaxGames));
            var entries = r.Timeline.Where(e => keep.Contains(e.GameId)).ToList();
            Featured = lib.Find(entries[0].GameId);
            var lastRight = Lanes.Select(_ => double.MinValue).ToArray();
            foreach (var e in entries)
            {
                var cx = x(e.FirstLocal);
                var left = cx - CoverW / 2;
                var lane = Enumerable.Range(0, Lanes.Length).Where(i => lastRight[i] + 8 <= left).DefaultIfEmpty(-1).First();
                if (lane < 0) lane = Array.IndexOf(lastRight, lastRight.Min());
                lastRight[lane] = left + CoverW;

                var cover = CoverTile(lib.Find(e.GameId), CoverW, 8);
                cover.ToolTip = $"{lib.Find(e.GameId)?.Name}\n{Format.Day(e.FirstLocal)}";
                Place(cover, left, Lanes[lane]);
                var dot = new Ellipse { Width = 12, Height = 12, Fill = Brushes.White };
                Place(dot, cx - 6, Axis - 5);
                var at = StartMs + ScrollMs * (cx - X0) / View;
                pops.Add(new KeyValuePair<UIElement, double>(cover, at));
                pops.Add(new KeyValuePair<UIElement, double>(dot, at));
            }
        }

        private void Place(UIElement e, double left, double top)
        {
            Canvas.SetLeft(e, left);
            Canvas.SetTop(e, top);
            Track.Children.Add(e);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Title, 100);
            head.Restart(TranslateTransform.XProperty, Anim.To(X0, X0 + View, ScrollMs, StartMs, Anim.Linear));
            Playhead.Restart(OpacityProperty, Anim.To(0.85, 0.85, 1));
            foreach (var kv in pops) Anim.Reveal(kv.Key, kv.Value, 0.5, 600);
        }
    }
}
