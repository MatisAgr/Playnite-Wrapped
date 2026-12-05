using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>The quiz screen: 10 questions on all-time data, 4 choices each, the answer explained, then a score.</summary>
    public class QuizView : UserControl
    {
        private static readonly Color Good = Color.FromRgb(0x7C, 0xF2, 0xB0), Wrong = Color.FromRgb(0xFF, 0x7A, 0x8A);

        public event Action Back;

        private readonly QuizData data;
        private readonly LibraryView lib;
        private readonly Action<GameInfo> setBackdrop;
        private readonly StackPanel body = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(150, 0, 150, 0) };
        private readonly List<Button> choiceButtons = new List<Button>();
        private readonly List<TextBlock> choiceNotes = new List<TextBlock>();
        private IReadOnlyList<QuizQuestion> questions;
        private int index, score, cursor = -1; // cursor: choice picked with arrows or a controller
        private bool answered, finished;
        private Button next;

        public QuizView(QuizData data, LibraryView lib, Action<GameInfo> setBackdrop)
        {
            this.data = data;
            this.lib = lib;
            this.setBackdrop = setBackdrop;
            var keys = Text(Loc.Get("LOCWrapped_Quiz_Keys"), "Small", 20);
            keys.Opacity = 0.55;
            keys.VerticalAlignment = VerticalAlignment.Bottom;
            keys.Margin = new Thickness(150, 0, 0, 40);
            Content = new Viewbox { Child = new Grid { Width = 1920, Height = 1080, Children = { body, keys } } };
            Start();
        }

        private void Start()
        {
            questions = Quiz.Build(data, new Random());
            index = score = 0;
            finished = false;
            if (questions.Count == 0) { ShowEnd(); return; }
            ShowQuestion();
        }

        private void ShowQuestion()
        {
            var q = questions[index];
            answered = false;
            cursor = -1;
            body.Children.Clear();
            choiceButtons.Clear();
            choiceNotes.Clear();
            // A game among the choices is the answer: its artwork and music wait for the answer.
            if (q.Game.HasValue && !q.Choices.Contains(q.Game.Value)) setBackdrop(lib.Find(q.Game.Value));

            body.Children.Add(Text(Loc.Format("LOCWrapped_Quiz_Counter", index + 1, questions.Count) + "   ·   " + Loc.Format("LOCWrapped_Quiz_Score", score), "Lead", 28));
            var title = Text(Loc.Format("LOCWrapped_Quiz_" + q.Key, q.Args.Select(Show).ToArray()), "Headline", 64);
            title.Margin = new Thickness(0, 18, 0, 0);
            title.MaxWidth = 1500;
            body.Children.Add(title);

            var grid = new UniformGrid { Columns = 2, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-8, 44, 0, 0) };
            for (var i = 0; i < q.Choices.Count; i++)
            {
                var choice = q.Choices[i];
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                var game = choice is Guid ? lib.Find((Guid)choice) : null;
                if (game != null)
                    row.Children.Add(new Border { Width = 60, Height = 80, CornerRadius = new CornerRadius(8), Background = ArtCache.CoverBrush(game), Margin = new Thickness(0, 0, 22, 0) });
                var label = Text((i + 1) + "   " + Show(choice), "Lead", 30);
                // Follow the button's foreground: Paper, then Ink once the answer colours the tile.
                label.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) });
                label.VerticalAlignment = VerticalAlignment.Center;
                label.TextTrimming = TextTrimming.CharacterEllipsis;
                label.MaxWidth = game != null ? 560 : 640;
                // Filled once answered: what every choice was worth, not only the right one.
                var note = Text("", "Small", 22);
                note.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) });
                note.Visibility = Visibility.Collapsed;
                note.Margin = new Thickness(32, 2, 0, 0);
                choiceNotes.Add(note);
                row.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { label, note } });
                var b = new Button
                {
                    Content = row, Width = 700, Height = 112, Margin = new Thickness(8), Padding = new Thickness(26, 10, 26, 10),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(Color.FromArgb(0x26, 255, 255, 255)),
                };
                b.SetResourceReference(StyleProperty, "Tile");
                b.SetResourceReference(ForegroundProperty, "Paper");
                var captured = i;
                b.Click += (_, __) => Answer(captured);
                choiceButtons.Add(b);
                grid.Children.Add(b);
            }
            body.Children.Add(grid);
            Anim.FadeUp(title, 0, 24, 520);
            Anim.Stagger(grid.Children.Cast<UIElement>(), 70, 120);
        }

        private void Answer(int pick)
        {
            if (answered || finished) return;
            answered = true;
            var q = questions[index];
            var right = pick == q.Answer;
            if (right) { score++; Audio.Play(Sfx.Reveal); }
            if (q.Game.HasValue && q.Choices.Contains(q.Game.Value)) setBackdrop(lib.Find(q.Game.Value));
            for (var i = 0; i < choiceButtons.Count; i++)
            {
                var b = choiceButtons[i];
                b.IsHitTestVisible = false;
                b.Effect = null;
                if (i == q.Answer) { b.Background = new SolidColorBrush(Good); b.SetResourceReference(ForegroundProperty, "Ink"); }
                else if (i == pick) { b.Background = new SolidColorBrush(Wrong); b.SetResourceReference(ForegroundProperty, "Ink"); }
                else b.Opacity = 0.55;
                if (i < q.Notes.Count && q.Notes[i] != null)
                {
                    choiceNotes[i].Text = Show(q.Notes[i]);
                    choiceNotes[i].Visibility = Visibility.Visible;
                    Anim.FadeUp(choiceNotes[i], 80 * i, 10, 400);
                }
            }
            var verdict = Loc.Get(right ? "LOCWrapped_Quiz_Good" : "LOCWrapped_Quiz_Wrong");
            var explain = Text(verdict + " " + Loc.Format("LOCWrapped_Quiz_" + q.Key + "_A", q.ExplainArgs.Select(Show).ToArray()), "Lead", 32);
            explain.Margin = new Thickness(0, 36, 0, 0);
            explain.MaxWidth = 1420;
            body.Children.Add(explain);
            next = PillButton(Loc.Get(index + 1 < questions.Count ? "LOCWrapped_Quiz_Next" : "LOCWrapped_Quiz_Finish"), true, Advance);
            next.Margin = new Thickness(0, 32, 0, 0);
            body.Children.Add(next);
            Anim.FadeUp(explain, 0, 20, 500);
            Anim.FadeUp(next, 150, 20, 500);
        }

        private void Advance()
        {
            if (!answered) return;
            if (++index < questions.Count) ShowQuestion(); else ShowEnd();
        }

        private void ShowEnd()
        {
            finished = true;
            body.Children.Clear();
            choiceButtons.Clear();
            choiceNotes.Clear();
            if (questions.Count == 0)
                body.Children.Add(Text(Loc.Get("LOCWrapped_Quiz_Empty"), "Headline", 64));
            else
            {
                var big = Text(Loc.Format("LOCWrapped_Quiz_End", score, questions.Count), "Hero", 220);
                body.Children.Add(big);
                var ratio = (double)score / questions.Count;
                var comment = ratio >= 1 ? "Perfect" : ratio >= 0.7 ? "High" : ratio >= 0.4 ? "Mid" : "Low";
                var lead = Text(Loc.Get("LOCWrapped_Quiz_End_" + comment), "Lead", 36);
                lead.Margin = new Thickness(0, 12, 0, 0);
                body.Children.Add(lead);
                Anim.CountUp(big, score, Loc.Format("LOCWrapped_Quiz_End", "{0}", questions.Count), 900);
                Anim.FadeUp(lead, 300, 20, 600);
            }
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 56, 0, 0) };
            if (questions.Count > 0) buttons.Children.Add(PillButton(Loc.Get("LOCWrapped_Quiz_Replay"), true, Start));
            var back = PillButton(Loc.Get("LOCWrapped_Quiz_Back"), questions.Count == 0, () => Back?.Invoke());
            back.Margin = new Thickness(questions.Count > 0 ? 20 : 0, 0, 0, 0);
            buttons.Children.Add(back);
            body.Children.Add(buttons);
            Anim.FadeUp(buttons, 500, 20, 600);
        }

        public bool HandleKey(Key key)
        {
            if (finished)
            {
                if (key == Key.Enter || key == Key.Space) { if (questions.Count > 0) Start(); else Back?.Invoke(); return true; }
                return false;
            }
            var pick = key >= Key.D1 && key <= Key.D4 ? key - Key.D1
                : key >= Key.NumPad1 && key <= Key.NumPad4 ? key - Key.NumPad1
                : key >= Key.A && key <= Key.D ? key - Key.A : -1;
            if (pick >= 0 && pick < choiceButtons.Count) { Answer(pick); return true; }
            if (!answered && choiceButtons.Count > 0)
            {
                var move = key == Key.Left ? -1 : key == Key.Right ? 1 : key == Key.Up ? -2 : key == Key.Down ? 2 : 0;
                if (move != 0) { MoveCursor(move); return true; }
                if ((key == Key.Enter || key == Key.Space) && cursor >= 0) { Answer(cursor); return true; }
            }
            if (key == Key.Enter || key == Key.Right || key == Key.Space) { Advance(); return true; }
            return false;
        }

        private static readonly System.Windows.Media.Effects.DropShadowEffect Glow =
            new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.White, ShadowDepth = 0, BlurRadius = 30, Opacity = 0.9 };

        private void MoveCursor(int move)
        {
            var next = cursor < 0 ? 0 : cursor + move;
            if (next < 0 || next >= choiceButtons.Count) return;
            if (cursor >= 0) choiceButtons[cursor].Effect = null;
            cursor = next;
            choiceButtons[cursor].Effect = Glow;
        }

        /// <summary>How an argument or a choice reads on screen.</summary>
        private string Show(object o)
        {
            var c = Loc.Culture;
            if (o is Guid) return lib.Find((Guid)o)?.Name ?? "?";
            if (o is QuizHours) return Format.HoursShort(TimeSpan.FromHours(((QuizHours)o).Hours));
            if (o is QuizMonth) return c.TextInfo.ToTitleCase(((QuizMonth)o).Start.ToString("MMMM yyyy", c));
            if (o is QuizDays) return Format.Away(((QuizDays)o).Days);
            if (o is TimeSpan) return Format.Duration((TimeSpan)o);
            if (o is DateTime) return ((DateTime)o).ToString("d MMMM yyyy", c);
            if (o is DayOfWeek) return c.TextInfo.ToTitleCase(c.DateTimeFormat.GetDayName((DayOfWeek)o));
            if (o is int) return ((int)o).ToString("N0", c);
            return Format.ShareName(o?.ToString() ?? "");
        }

        private static TextBlock Text(string text, string style, double size)
        {
            var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(StyleProperty, style);
            return t;
        }

        private Button PillButton(string text, bool primary, Action click)
        {
            var b = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Left, FontSize = 28, Padding = new Thickness(44, 20, 44, 20) };
            b.SetResourceReference(StyleProperty, "Pill");
            if (primary)
            {
                b.SetResourceReference(BackgroundProperty, "Paper");
                b.SetResourceReference(ForegroundProperty, "Ink");
            }
            b.Click += (_, __) => click();
            return b;
        }
    }
}
