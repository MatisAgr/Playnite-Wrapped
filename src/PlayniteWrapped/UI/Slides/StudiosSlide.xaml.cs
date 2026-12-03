using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class StudiosSlide : SlideBase
    {
        private readonly List<UIElement> rows = new List<UIElement>();

        public StudiosSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Developers.Count > 0 || r.Publishers.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Loc.Get("LOCWrapped_Studios_Title");
            var played = r.PlayedGames.Select(lib.Find).Where(g => g != null).ToList();
            AddColumn("LOCWrapped_Studios_Developers", r.Developers, name => played.FirstOrDefault(g => g.Developers.Contains(name, StringComparer.OrdinalIgnoreCase)));
            AddColumn("LOCWrapped_Studios_Publishers", r.Publishers, name => played.FirstOrDefault(g => g.Publishers.Contains(name, StringComparer.OrdinalIgnoreCase)));
        }

        private void AddColumn(string header, IReadOnlyList<ShareItem> items, Func<string, GameInfo> bestGame)
        {
            if (items.Count == 0) return;
            var col = new StackPanel { Margin = new Thickness(0, 0, 60, 0) };
            var h = Text(Loc.Get(header), "Lead", 34);
            col.Children.Add(h);
            rows.Add(h);
            foreach (var it in items)
            {
                var game = bestGame(it.Name);
                Featured = Featured ?? game;
                var row = new Grid { Margin = new Thickness(0, 30, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.Children.Add(CoverTile(game, 96, 8));
                var text = new StackPanel { Margin = new Thickness(32, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                text.Children.Add(Text(it.Name, "Headline", 50));
                var detail = Text(Format.HoursShort(it.Time) + "  ·  " + Format.Percent(it.Fraction), "Lead", 30);
                detail.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                text.Children.Add(detail);
                Grid.SetColumn(text, 1);
                row.Children.Add(text);
                col.Children.Add(row);
                rows.Add(row);
            }
            Columns.Children.Add(col);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(rows, 120, 300);
        }
    }
}
