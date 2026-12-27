using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;
using PlayniteWrapped.UI.Slides;

namespace PlayniteWrapped.UI
{
    public partial class WrappedWindow : Window
    {
        public const string GameActivityUrl = "https://playnite.link/addons.html#playnite-gameactivity-plugin";
        private static readonly TimeSpan HoldToPause = TimeSpan.FromMilliseconds(250);

        private readonly WrappedSettings settings;
        private readonly DispatcherTimer holdTimer;
        private readonly Dictionary<int, Rectangle> progressFills = new Dictionary<int, Rectangle>();
        private LibrarySnapshot snap;
        private PeriodPickerView picker;
        /// <summary>A game's own Wrapped: its story starts at once, over the period the settings pick, and closing it closes the window.</summary>
        private readonly Guid? oneGame;
        private readonly int selection;
        private QuizView quiz;
        private CalcOptions opts;
        private IReadOnlyList<ISlide> slides;
        private SlideDeck deck;
        private UIElement current;
        private Storyboard progress;
        private Rectangle progressTarget;
        private bool heldPaused, userPaused, hoverPaused;
        private static CancellationTokenSource exporting; // static: the export outlives the window that started it

        private bool InStory => deck != null;
        private readonly PadFocus focus;
        private readonly StackPanel storyHint;

        public WrappedWindow(Func<LibrarySnapshot> load, WrappedSettings settings, Period? initial = null, bool gamepad = false, Guid? oneGame = null, int selection = 0)
        {
            Perf.Apply(settings);
            InitializeComponent();
            this.oneGame = oneGame;
            this.selection = selection;
            this.settings = settings;
            // Resource references, not copies: a language picked in the settings while Wrapped is open applies at once.
            SkipButton.SetResourceReference(ContentProperty, "LOCWrapped_SkipToSummary");
            holdTimer = new DispatcherTimer { Interval = HoldToPause };
            holdTimer.Tick += (_, __) => { holdTimer.Stop(); heldPaused = true; UpdateClock(); };
            PauseButton.SetResourceReference(ToolTipProperty, "LOCWrapped_Pause_Tip");
            CloseButton.SetResourceReference(ToolTipProperty, "LOCWrapped_Close_Tip");
            // Hovering a sound button opens its bubble: what plays, and the volume, straight from the settings.
            musicBubble = new SoundBubble(MusicButton, () => settings.MusicVolume, v =>
            {
                settings.MusicVolume = v;
                if (settings.MusicMuted && v > 0) { settings.MusicMuted = false; ShowSound(); }
            }, () => settings.Plugin?.SavePluginSettings(settings));
            musicBubble.Opening += () =>
            {
                var game = Audio.PlayingGame;
                musicBubble.SetText(game != null ? Loc.Format("LOCWrapped_Music_NowPlaying", game) : Loc.Get("LOCWrapped_Music_Generated"),
                    Audio.PlayingTrack, Loc.Get("LOCWrapped_Music_Tip"));
            };
            effectsBubble = new SoundBubble(EffectsButton, () => settings.EffectsVolume, v =>
            {
                settings.EffectsVolume = v;
                if (settings.EffectsMuted && v > 0) { settings.EffectsMuted = false; ShowSound(); }
            }, () => { settings.Plugin?.SavePluginSettings(settings); Audio.Play(Sfx.Tick); }); // the tick lets the new level be heard
            effectsBubble.Opening += () => effectsBubble.SetText(Loc.Get("LOCWrapped_Settings_SoundEffects"), null, Loc.Get("LOCWrapped_Effects_Tip"));
            Root.Children.Insert(Root.Children.IndexOf(SheetHost), musicBubble);
            Root.Children.Insert(Root.Children.IndexOf(SheetHost), effectsBubble);
            PlaceSoundButtons(story: false);
            ShowSound();
            // Hovering anything that explains itself (a tooltip) holds the story while it is read.
            SlideHost.AddHandler(ToolTipOpeningEvent, new ToolTipEventHandler((_, __) => { hoverPaused = true; UpdateClock(); }));
            SlideHost.AddHandler(ToolTipClosingEvent, new ToolTipEventHandler((_, __) => { hoverPaused = false; UpdateClock(); }));
            // Any interaction a slide handles itself (a click on a cover, a drag, the wheel) pauses the story.
            SlideHost.AddHandler(MouseLeftButtonUpEvent, new MouseButtonEventHandler((_, e) => { if (e.Handled) PauseByInteraction(); }), true);
            SlideHost.AddHandler(MouseWheelEvent, new MouseWheelEventHandler((_, __) => PauseByInteraction()), true);
            SlideHost.PreviewMouseMove += (_, e) => Hover(e.OriginalSource as DependencyObject);
            SlideHost.MouseLeave += (_, __) => Hover(null);
            // Safety net: an exception thrown by Wrapped's own code while this window is open shows a message
            // here instead of reaching Playnite's crash handler.
            Dispatcher.UnhandledException += OnWrappedException;
            // Fullscreen mode is driven from the couch: the controller moves a free focus, like the arrow keys.
            focus = new PadFocus(this);
            storyHint = PadHints.Build(30, PadHints.Bumpers, "LOCWrapped_Pad_Slides", PadHints.DPad, "LOCWrapped_Pad_Move", PadHints.A, "LOCWrapped_Pad_Select", PadHints.B, "LOCWrapped_Pad_Home");
            storyHint.HorizontalAlignment = HorizontalAlignment.Left;
            storyHint.VerticalAlignment = VerticalAlignment.Bottom;
            storyHint.Margin = new Thickness(44, 0, 0, 40);
            storyHint.Opacity = 0.85;
            Root.Children.Insert(Root.Children.IndexOf(SheetHost), storyHint);
            UpdateStoryHint();
            Gamepad.InUseChanged += UpdateStoryHint;
            var pad = gamepad ? new Gamepad(PadPress) : null;
            Audio.Start(settings);
            // Hand the focus back before closing: after the close Windows may pick any other window instead of Playnite.
            Closed += (_, __) => { Dispatcher.UnhandledException -= OnWrappedException; Gamepad.InUseChanged -= UpdateStoryHint; ArtCache.Clear(); pad?.Dispose(); Audio.Stop(); };
            Loaded += async (_, __) =>
            {
                if (exporting != null) ShowExportChip(); // a video from an earlier Wrapped is still rendering
                try { await Open(load, initial); }
                catch (Exception e)
                {
                    // An exception escaping an async void handler would take Playnite down with it.
                    Playnite.SDK.LogManager.GetLogger().Error(e, "Wrapped failed");
                    ShowScreen(Message(Loc.Format("LOCWrapped_LoadError", e.Message), null, Loc.Get("LOCWrapped_Close"), Close));
                }
            };
        }

        private async Task Open(Func<LibrarySnapshot> load, Period? initial)
        {
                ShowScreen(Message(Loc.Get("LOCWrapped_Loading"), null, null, null, pulse: true));
                try { snap = await Task.Run(load); }
                catch (Exception e)
                {
                    ShowScreen(Message(Loc.Format("LOCWrapped_LoadError", e.Message), null, Loc.Get("LOCWrapped_Close"), Close));
                    return;
                }
                if (!snap.HasGameActivity)
                {
                    ShowScreen(Message(Loc.Get("LOCWrapped_NeedGameActivity_Title"), Loc.Get("LOCWrapped_NeedGameActivity"),
                        Loc.Get("LOCWrapped_NeedGameActivity_Button"), () => Process.Start(GameActivityUrl)));
                    return;
                }
                opts = new CalcOptions { ExcludeHidden = settings.ExcludeHidden, NowLocal = DateTime.Now, FirstDayOfWeek = FirstDayOfWeek, LaterTag = Loc.Get("LOCWrapped_LaterTag") };
                if (oneGame.HasValue)
                {
                    var period = GameStats.Scope(settings.GameScope, oneGame.Value, snap.Sessions, opts.NowLocal, FirstDayOfWeek, snap.Achievements.Unlocks);
                    var report = WrappedCalculator.Calculate(period, snap.Sessions, snap.Achievements, snap.Library, opts, snap.Screenshots);
                    report.Focus = oneGame;
                    if (report.IsEmpty)
                    {
                        ShowScreen(Message(Loc.Format("LOCWrapped_Game_Empty", Format.PeriodLabel(period)), null, Loc.Get("LOCWrapped_Close"), Close));
                        return;
                    }
                    ScreenHost.Children.Clear();
                    StartStory(report);
                    return;
                }
                picker = new PeriodPickerView(snap, settings, opts, FirstDayOfWeek, SetBackdrop, initial);
                picker.Launch += StartStory;
                picker.QuizRequested += OpenQuiz;
                ShowScreen(picker);
                Perf.Watch(settings, () => { if (!InStory && quiz == null) picker.Refresh(false); });
        }

        private void OpenQuiz()
        {
            quiz = new QuizView(QuizData.From(snap.Sessions, snap.Achievements, snap.Library, opts), snap.Library, g => SetBackdrop(g, true));
            quiz.Back += CloseQuiz;
            ShowScreen(quiz);
        }

        private void CloseQuiz()
        {
            quiz = null;
            ShowScreen(picker);
            picker.Refresh(true);
        }

        private void OnWrappedException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (e.Exception.StackTrace?.Contains("PlayniteWrapped.") != true) return;
            e.Handled = true;
            Playnite.SDK.LogManager.GetLogger().Error(e.Exception, "Wrapped failed");
            if (InStory && picker != null) StopStory();
            ShowScreen(Message(Loc.Format("LOCWrapped_LoadError", e.Exception.Message), null, Loc.Get("LOCWrapped_Close"), Close));
        }

        public static DayOfWeek FirstDayOfWeek => System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

        private void ShowScreen(UIElement screen)
        {
            ScreenHost.Children.Clear();
            ScreenHost.Children.Add(screen);
            Anim.FadeUp(screen, 0, 24, 600);
        }

        private static UIElement Message(string title, string body, string button, Action click, bool pulse = false)
        {
            var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(150, 0, 0, 0), Width = 1100 };
            var head = new TextBlock { Text = title };
            head.SetResourceReference(StyleProperty, "Headline");
            panel.Children.Add(head);
            if (body != null)
            {
                var tb = new TextBlock { Text = body, Margin = new Thickness(0, 28, 0, 0) };
                tb.SetResourceReference(StyleProperty, "Lead");
                panel.Children.Add(tb);
            }
            if (button != null)
            {
                var b = Pill(button, click, true);
                b.Margin = new Thickness(0, 56, 0, 0);
                b.HorizontalAlignment = HorizontalAlignment.Left;
                panel.Children.Add(b);
            }
            if (pulse)
                head.Restart(OpacityProperty, new DoubleAnimation(1, 0.45, TimeSpan.FromMilliseconds(900))
                    { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Anim.Soft });
            return new Viewbox { Child = new Grid { Width = 1920, Height = 1080, Children = { panel } } };
        }

        private static Button Pill(string text, Action click, bool primary = false)
        {
            var b = new Button { Content = text, FontSize = 28, Padding = new Thickness(44, 20, 44, 20), Margin = new Thickness(0, 0, 16, 0) };
            b.SetResourceReference(StyleProperty, "Pill");
            if (primary)
            {
                b.SetResourceReference(BackgroundProperty, "Paper");
                b.SetResourceReference(ForegroundProperty, "Ink");
            }
            b.Click += (_, __) => click();
            return b;
        }

        private static ISlide[] NewSlides() => new ISlide[]
        {
            new IntroSlide(), new TotalTimeSlide(), new RhythmSlide(), new PodiumGuessSlide(), new TopGameSlide(), new Top5Slide(), new MarathonSlide(), new MarathonTop5Slide(),
            new TimelineSlide(), new GanttSlide(), new MilestonesSlide(), new DiscoveriesSlide(), new ComebacksSlide(),
            new GenresProfileSlide(), new GenerationSlide(), new ReleaseAgesSlide(), new StudiosSlide(), new PlatformsSlide(), new HeatmapSlide(), new StreaksSlide(),
            new AchievementsSlide(), new RareTop5Slide(), new ScreenshotsSlide(), new BacklogSlide(), new AwardsSlide(), new SummarySlide(),
        };

        private string storyPeriod;

        private bool launching;

        private async void StartStory(WrappedReport report)
        {
            if (launching || InStory) return;
            launching = true;
            try
            {
                var ids = report.Games.Select(g => g.GameId).Concat(report.Backlog.Take(80)).Concat(report.Recommendations.Select(i => i.GameId))
                    .Concat(report.FirstTimeGames).Concat(report.AddedGames.Take(12));
                var large = report.PlayedGames.Take(15).Concat(report.FirstTimeGames.Take(12)).Concat(report.AddedGames.Take(12)).Concat(report.Milestones.SelectMany(m => m.Games).Take(12));
                await ArtCache.Prefetch(ids.Select(snap.Library.Find), small: true);
                await ArtCache.Prefetch(large.Select(snap.Library.Find), small: false);
            }
            finally { launching = false; }
            storyPeriod = report.Period.ToString();
            storyReport = report;
            report.Selection = selection;
            Perf.Apply(settings); // the settings can change on the home screen
            slides = NewSlides();
            if (report.Focus.HasValue) slides = slides.Where(s => s.ForOneGame).ToArray();
            foreach (var s in slides)
            {
                if (s.HasData(report)) s.Bind(report, snap.Library); // Bind may assume data
                var slide = s;
                s.Unblocked += () => { if (InStory && slides[deck.Current] == slide) UpdateClock(); };
                s.PauseRequested += () => { if (InStory && slides[deck.Current] == slide) { userPaused = true; UpdateClock(); } };
                s.GameOpened += OpenSheet;
                s.OverlayOpened += build => { if (!InStory) return; userPaused = true; UpdateClock(); CloseSheet(); OpenOver(build); };
                s.Spotlighted += (g, music) =>
                {
                    if (!InStory || slides[deck.Current] != slide) return;
                    Backdrop.Show(g);
                    if (!music) return;
                    Audio.Follow(g);
                    if (settings.Music && settings.AutoDownloadMusic) Audio.DownloadMissing(new[] { g.Id }); // plays from the next hover once downloaded
                };
                if (s is SummarySlide summary)
                {
                    summary.VideoRequested += ExportVideo;
                    summary.Settings = settings;
                    summary.VideoFormat = Loc.Format("LOCWrapped_Video_Format", settings.VideoHeight, settings.VideoFps);
                }
            }
            deck = new SlideDeck(slides.Select(s => s.HasData(report)).ToList());
            SlideHost.Children.Clear();
            current = null;
            BuildProgress();
            Progress.Visibility = SkipButton.Visibility = PauseButton.Visibility = Visibility.Visible;
            UpdateStoryHint();
            PlaceSoundButtons(story: true);
            var leaving = picker;
            if (leaving != null)
            {
                leaving.IsHitTestVisible = false;
                Anim.SlideOut(leaving, 320, () => { if (InStory) leaving.Visibility = Visibility.Collapsed; });
            }
            Show(deck.Current);
            if (settings.Music && settings.AutoDownloadMusic)
            {
                // Once the story is on screen: whatever UniPlaySong does with the request cannot hold the launch.
                // The podium's every choice: a choice without music would sound like a decoy.
                var wanted = slides.Where(s => s.HasData(report)).SelectMany(s => s is PodiumGuessSlide ? s.Shown : new List<GameInfo> { s.Music })
                    .Where(g => g != null).Select(g => g.Id).Concat(report.TopGames.Select(g => g.GameId)).Distinct().ToList();
                Dispatcher.BeginInvoke(new Action(() => Audio.DownloadMissing(wanted)), DispatcherPriority.ApplicationIdle);
            }
        }

        private WrappedReport storyReport;

        // The click that opened it already paused the story; closing leaves it paused.
        private void OpenSheet(GameInfo g, SheetAction action)
        {
            if (!InStory) return;
            userPaused = true;
            UpdateClock();
            SheetHost.Children.Clear();
            action = action ?? new SheetAction { Label = Loc.Get("LOCWrapped_Sheet_Show"), Run = () => ShowInPlaynite(g.Id) };
            var run = action.Run;
            action.Run = () => { CloseSheet(); run(); };
            SheetHost.Children.Add(GameSheet.Build(g, storyReport.Games.FirstOrDefault(x => x.GameId == g.Id),
                storyReport.UnlocksInPeriod.Count(u => u.GameId == g.Id), CloseSheet, action, OpenOver));
        }

        private void CloseSheet() => SheetHost.Children.Clear();

        /// <summary>Shows something over what is already there (a picture over a game's sheet); its close action goes back to it.</summary>
        private void OpenOver(Func<Action, FrameworkElement> build)
        {
            FrameworkElement over = null;
            over = build(() => { SheetHost.Children.Remove(over); KeepFocusLater(); });
            SheetHost.Children.Add(over);
            KeepFocusLater();
        }

        /// <summary>
        /// Renders the story into a video in the background: a chip shows the progress and Cancel while Wrapped stays
        /// usable. Closing Wrapped does not stop it; a Playnite notification then says when the file is ready.
        /// </summary>
        private async void ExportVideo(string path)
        {
            if (exporting != null) return; // one at a time: its chip already shows
            var cancel = exporting = new CancellationTokenSource();
            exportPercent = 0;
            exportResult = exportPath = null;
            ShowExportChip();
            try
            {
                await StoryVideo.Export(NewSlides(), storyReport, snap.Library, path, settings.VideoHeight, settings.VideoFps,
                    new Progress<double>(p => { exportPercent = (int)(Math.Min(1, p) * 100); ExportChanged?.Invoke(); }), cancel.Token);
                exportPath = path;
                exportResult = Loc.Get("LOCWrapped_Video_Done");
                if (!IsVisible) Notify(Loc.Format("LOCWrapped_Video_SavedTo", path), Playnite.SDK.NotificationType.Info, () => ShowFile(path));
            }
            catch (Exception ex)
            {
                try { File.Delete(path); } catch (Exception) { /* a leftover file is better than a second error */ }
                if (!(ex is OperationCanceledException))
                {
                    Playnite.SDK.LogManager.GetLogger().Error(ex, "Video export failed");
                    exportResult = Loc.Format("LOCWrapped_Video_Failed", ex.Message);
                    if (!IsVisible) Notify(exportResult, Playnite.SDK.NotificationType.Error, null);
                }
            }
            finally { exporting = null; ExportChanged?.Invoke(); }
        }

        // The export outlives the window that started it: these let a reopened Wrapped show its progress and Cancel.
        private static int exportPercent;
        private static string exportResult, exportPath;
        private static event Action ExportChanged;

        private static void ShowFile(string path) => Process.Start("explorer.exe", "/select,\"" + path + "\"");

        /// <summary>The export's chip: progress and Cancel while it runs, then the result. Cancelled, it goes away.</summary>
        private void ShowExportChip()
        {
            var label = new TextBlock();
            label.SetResourceReference(StyleProperty, "Small");
            var hint = new TextBlock { Text = Loc.Get("LOCWrapped_Video_CanClose"), FontSize = 16, Opacity = 0.8 };
            hint.SetResourceReference(StyleProperty, "Small");
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 12, 0), Children = { label, hint } };
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var chip = new Border
            {
                Child = actions, CornerRadius = new CornerRadius(22), Padding = new Thickness(14, 6, 6, 6),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(44, 0, 0, 36),
                Background = new SolidColorBrush(Color.FromArgb(0xD9, 0x0B, 0x08, 0x1A))
            };
            // Its clicks must not move the story behind it.
            chip.MouseLeftButtonDown += (_, e) => e.Handled = true;
            chip.MouseLeftButtonUp += (_, e) => e.Handled = true;
            Root.Children.Add(chip);
            var running = false;
            void close() { ExportChanged -= refresh; Root.Children.Remove(chip); }
            void refresh()
            {
                if (exporting != null)
                {
                    label.Text = Loc.Format("LOCWrapped_Video_Progress", exportPercent);
                    if (running) return;
                    running = true;
                    var cancel = exporting;
                    actions.Children.Clear();
                    actions.Children.Add(texts);
                    actions.Children.Add(ChipButton(Loc.Get("LOCWrapped_Video_Cancel"), cancel.Cancel));
                    return;
                }
                if (exportResult == null) { close(); return; } // cancelled
                label.Text = exportResult;
                hint.Visibility = Visibility.Collapsed;
                actions.Children.Clear();
                actions.Children.Add(texts);
                var path = exportPath;
                if (path != null) actions.Children.Add(ChipButton(Loc.Get("LOCWrapped_Video_ShowFile"), () => ShowFile(path)));
                actions.Children.Add(ChipButton("✕", close));
                ExportChanged -= refresh;
            }
            ExportChanged += refresh;
            Closed += (_, __) => ExportChanged -= refresh;
            refresh();
        }

        private static void Notify(string text, Playnite.SDK.NotificationType type, Action click)
        {
            try { Playnite.SDK.API.Instance.Notifications.Add(new Playnite.SDK.NotificationMessage("PlayniteWrapped-video", text, type, click)); }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Could not notify the end of the video"); }
        }

        private static Button ChipButton(string text, Action click)
        {
            var b = new Button { Content = text, FontSize = 18, Padding = new Thickness(18, 8, 18, 8), Margin = new Thickness(4, 0, 0, 0) };
            b.SetResourceReference(StyleProperty, "QuietButton");
            b.Click += (_, __) => click();
            return b;
        }

        private void ShowInPlaynite(Guid id)
        {
            try
            {
                var view = Playnite.SDK.API.Instance.MainView;
                view.SwitchToLibraryView(); // from the start page, selecting a game alone shows nothing
                view.SelectGame(id);
            }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Could not select the game in Playnite"); }
            Close(); // Wrapped is owned by Playnite's window and would stay in front of it
        }

        private void StopStory()
        {
            CloseSheet();
            progress?.Stop(progressTarget);
            progress = null;
            deck = null;
            current = null;
            Audio.CancelPending();
            Audio.Duck(false);
            SlideHost.Children.Clear();
            Progress.Visibility = SkipButton.Visibility = PauseButton.Visibility = Visibility.Collapsed;
            UpdateStoryHint();
            PlaceSoundButtons(story: false);
            picker.BeginAnimation(OpacityProperty, null);
            picker.RenderTransform = null; // drop the slide-out offset
            picker.Visibility = Visibility.Visible;
            picker.IsHitTestVisible = true;
            picker.Refresh(true);
            Anim.FadeUp(picker, 0, 24, 500);
        }

        private void BuildProgress()
        {
            Progress.Children.Clear();
            progressFills.Clear();
            for (var i = 0; i < slides.Count; i++)
            {
                if (!deck.IsVisible(i)) continue;
                var fill = new Rectangle { Fill = (Brush)FindResource("Paper"), RadiusX = 2, RadiusY = 2, Height = 4, RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5) };
                var bg = new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)), RadiusX = 2, RadiusY = 2, Height = 4 };
                var track = new Grid
                {
                    Margin = new Thickness(3, 0, 3, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand,
                    ToolTip = Loc.Get("LOCWrapped_Part_" + slides[i].GetType().Name)
                };
                ToolTipService.SetInitialShowDelay(track, 80);
                ToolTipService.SetPlacement(track, System.Windows.Controls.Primitives.PlacementMode.Bottom);
                track.Children.Add(bg);
                track.Children.Add(fill);
                track.MouseEnter += (_, __) => { bg.Height = fill.Height = 8; bg.RadiusX = bg.RadiusY = fill.RadiusX = fill.RadiusY = 4; };
                track.MouseLeave += (_, __) => { bg.Height = fill.Height = 4; bg.RadiusX = bg.RadiusY = fill.RadiusX = fill.RadiusY = 2; };
                var target = i;
                track.MouseLeftButtonDown += (_, e) => e.Handled = true;
                track.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (InStory && deck.JumpTo(target)) Show(target); };
                Progress.Children.Add(track);
                progressFills[i] = fill;
            }
        }

        private void Show(int index)
        {
            focus.Clear(); // each slide starts with nothing focused: left / right turn the pages
            if (current != null)
            {
                var old = current;
                old.IsHitTestVisible = false;
                Anim.SlideOut(old, 320, () => { if (old != current) SlideHost.Children.Remove(old); });
            }

            var slide = slides[index];
            var el = (UIElement)slide;
            el.BeginAnimation(OpacityProperty, null);
            el.Opacity = 1;
            el.RenderTransform = null;
            el.IsHitTestVisible = true;
            if (!SlideHost.Children.Contains(el)) SlideHost.Children.Add(el);
            current = el;
            userPaused = hoverPaused = false;
            Audio.CancelPending();
            Audio.Play(Sfx.Turn);

            if (slide is SummarySlide && !storyReport.Focus.HasValue && !settings.SeenPeriods.Contains(storyPeriod))
            {
                // Watched to the end: the picker may now show this period's podium.
                settings.SeenPeriods.Add(storyPeriod);
                settings.Plugin?.SavePluginSettings(settings);
            }
            if (slide.Featured != null) Backdrop.Show(slide.Featured);
            // The music matches a cover on screen; a slide without one keeps the previous game's.
            if (PodiumPending) Audio.Follow(null);
            // The slide's game, else another cover on screen that has music, else the last game music keeps playing.
            else if (slide.Music != null) Audio.Follow(new[] { slide.Music }.Concat(slide.Shown).FirstOrDefault(Audio.HasTrack) ?? slide.Music);
            else Audio.Keep();
            slide.PlayIn();
            StartProgress(index, slide.Duration);
        }

        private void StartProgress(int index, TimeSpan duration)
        {
            progress?.Stop(progressTarget);
            foreach (var kv in progressFills)
                ((ScaleTransform)kv.Value.RenderTransform).ScaleX = kv.Key < index ? 1 : 0;

            progressTarget = progressFills[index];
            // A progress bar is a clock, so it fills linearly on purpose.
            var fill = new DoubleAnimation(0, 1, duration);
            Storyboard.SetTarget(fill, progressTarget);
            Storyboard.SetTargetProperty(fill, new PropertyPath("RenderTransform.ScaleX"));
            var board = new Storyboard();
            Anim.Pace(board);
            board.Children.Add(fill);
            if (settings.AutoAdvance) board.Completed += (_, __) => { if (progress == board) Next(); };
            progress = board;
            board.Begin(progressTarget, true);
            UpdateClock();
        }

        /// <summary>The story clock runs only when nothing holds it: user pause, hover, press-and-hold or a slide waiting for an answer.</summary>
        private void UpdateClock()
        {
            PauseButton.Content = userPaused ? "\uE768" : "\uE769";
            Audio.Duck(InStory && userPaused);
            if (progress == null || !InStory) return;
            var run = settings.AutoAdvance && !userPaused && !hoverPaused && !heldPaused && !slides[deck.Current].Blocking;
            if (run) progress.Resume(progressTarget); else progress.Pause(progressTarget);
        }

        private void TogglePause()
        {
            if (!InStory) return;
            userPaused = !userPaused;
            UpdateClock();
        }

        private void PauseByInteraction()
        {
            if (!InStory || userPaused) return;
            userPaused = true;
            UpdateClock();
        }

        private static readonly DropShadowEffect Glow = Frozen(new DropShadowEffect { Color = Colors.White, ShadowDepth = 0, BlurRadius = 26, Opacity = 0.7 });
        private static DropShadowEffect Frozen(DropShadowEffect e) { e.Freeze(); return e; }
        private FrameworkElement hovered;

        /// <summary>Glows whatever under the mouse explains itself (tooltip) or reacts to a click; buttons have their own hover look.</summary>
        private void Hover(DependencyObject source)
        {
            FrameworkElement target = null;
            for (var d = source; d != null && d != SlideHost; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            {
                if (d is System.Windows.Controls.Primitives.ButtonBase) break;
                if (d is FrameworkElement f && (f.ToolTip != null || f.Cursor == Cursors.Hand)) { target = f; break; }
            }
            if (target == hovered) return;
            if (hovered != null && hovered.Effect == Glow) hovered.Effect = null;
            hovered = target;
            if (hovered != null && hovered.Effect == null) hovered.Effect = Glow;
        }

        private void Pause_Click(object sender, RoutedEventArgs e) => TogglePause();
        private void Close_Click(object sender, RoutedEventArgs e) => HandleKey(Key.Escape);

        private void Effects_Click(object sender, RoutedEventArgs e) => ToggleEffects();
        private void Music_Click(object sender, RoutedEventArgs e) => ToggleMusic();

        private void ToggleEffects() { settings.EffectsMuted = !settings.EffectsMuted; SaveSound(); }
        private void ToggleMusic() { settings.MusicMuted = !settings.MusicMuted; SaveSound(); }

        private void SaveSound()
        {
            settings.Plugin?.SavePluginSettings(settings);
            ShowSound();
        }

        /// <summary>In the story the sound buttons sit next to Pause and Close; in the picker Close tops its trophies / settings column and the sound buttons sit left of its "?".</summary>
        private void PlaceSoundButtons(bool story)
        {
            // In the story Pause sits between close and effects; on the home screen "?" heads the column right of close.
            CloseButton.Margin = new Thickness(0, 52, story ? 44 : 144, 0);
            var right = story ? 152 : 198;
            EffectsButton.Margin = new Thickness(0, 52, right, 0);
            MusicButton.Margin = new Thickness(0, 52, right + 54, 0);
            effectsBubble.Margin = new Thickness(0, 104, right, 0);
            musicBubble.Margin = new Thickness(0, 104, right + 54, 0);
        }

        // The music note has no "off" glyph in Segoe: a muted note is dimmed instead.
        private SoundBubble musicBubble, effectsBubble;

        private void ShowSound()
        {
            EffectsButton.Content = settings.EffectsMuted ? "\uE74F" : "\uE767";
            MusicButton.Opacity = settings.MusicMuted ? 0.4 : 1;
        }

        /// <param name="musicFollows">False plays the default music: a game's music names it as surely as its cover.</param>
        private void SetBackdrop(GameInfo game, bool musicFollows)
        {
            Backdrop.Show(game);
            Audio.Follow(musicFollows ? game : null);
        }

        /// <summary>The podium is still to be guessed: no slide's music may hint at the top games.</summary>
        private bool PodiumPending => slides.Any(s => s is PodiumGuessSlide podium && podium.Blocking);

        private void Next() { if (InStory && deck.Next()) Show(deck.Current); }
        private void Previous() { if (InStory && deck.Previous()) Show(deck.Current); }

        private void Skip_Click(object sender, RoutedEventArgs e)
        {
            if (!InStory) return;
            var before = deck.Current;
            deck.JumpToLast();
            if (deck.Current != before) Show(deck.Current);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            Gamepad.SetInUse(false);
            if (HandleKey(e.Key)) e.Handled = true;
            else base.OnPreviewKeyDown(e);
            KeepFocusLater();
        }

        /// <summary>Controller: the D-pad or stick moves the focus, A activates it, B goes back, LB / RB turn the story's pages.</summary>
        private void PadPress(Key key)
        {
            var reading = InStory && SheetHost.Children.Count == 0;
            if (key == Key.PageUp || key == Key.PageDown)
            {
                if (reading) { if (key == Key.PageUp) Previous(); else Next(); }
            }
            // A first shows where the focus is rather than running whatever the screen does on Enter; a story slide just goes on.
            else if (key == Key.Enter && focus.Current == null && !reading && PreferredFocus(FocusCandidates()) is FrameworkElement first) focus.Set(first);
            else HandleKey(key);
            KeepFocusLater();
        }

        private void UpdateStoryHint() => storyHint.Visibility = InStory && Gamepad.InUse ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>What the focus can go to: the open game sheet, else the open help card, else the whole window.</summary>
        private List<FrameworkElement> FocusCandidates()
        {
            FrameworkElement root = SheetHost.Children.Count > 0 ? (FrameworkElement)SheetHost.Children[SheetHost.Children.Count - 1]
                : picker != null && picker.IsVisible && picker.HelpOpen ? picker.HelpLayer : (FrameworkElement)Root;
            return focus.Candidates(root);
        }

        /// <summary>Where the focus starts: the home screen's launch button, else what is nearest the middle of the screen, on the slide first.</summary>
        private FrameworkElement PreferredFocus(List<FrameworkElement> all)
        {
            if (picker != null && all.Contains(picker.LaunchButton)) return picker.LaunchButton;
            var middle = new Point(ActualWidth / 2, ActualHeight / 2);
            return focus.Nearest(middle, all.Where(f => SlideHost.IsAncestorOf(f)), double.MaxValue) ?? focus.Nearest(middle, all, double.MaxValue);
        }

        /// <summary>Arrows: true when the focus moved or stayed put; false lets a story slide turn instead.</summary>
        private bool MoveFocus(Key key)
        {
            var dx = key == Key.Left ? -1 : key == Key.Right ? 1 : 0;
            var dy = key == Key.Up ? -1 : key == Key.Down ? 1 : 0;
            var all = FocusCandidates();
            var moved = focus.Move(dx, dy, all);
            // In a story, left / right with nothing focused, or past the last item, turn the page.
            if (!moved && InStory && SheetHost.Children.Count == 0 && dx != 0) { focus.Clear(); return false; }
            if (!moved && focus.Current == null) focus.Set(PreferredFocus(all));
            // Browsing a slide holds it, like hovering it with the mouse; the next slide starts the clock again.
            if (InStory && focus.Current != null) { hoverPaused = true; UpdateClock(); }
            return true;
        }

        private void KeepFocusLater() => Dispatcher.BeginInvoke(new Action(KeepFocus), DispatcherPriority.Loaded);

        /// <summary>After an action rebuilt the screen (a new grid page, the quiz's next question, a sheet), the focus finds its feet again.</summary>
        private void KeepFocus()
        {
            if (!focus.Engaged) return;
            var all = FocusCandidates();
            if (focus.Current != null && all.Contains(focus.Current)) return;
            var near = focus.Nearest(PadFocus.Center(focus.Last), all, 40);
            if (near != null) focus.Set(near);
            else if (!InStory || SheetHost.Children.Count > 0) focus.Set(PreferredFocus(all));
            else focus.Clear();
        }

        /// <summary>Keyboard and controller input: true when the key did something.</summary>
        private bool HandleKey(Key key)
        {
            // Once a quiz question is answered there is nothing left to pick: → turns to the next one, like a story page.
            if (key == Key.Right && quiz != null && quiz.Answered && SheetHost.Children.Count == 0) return quiz.HandleKey(key);
            if ((key == Key.Left || key == Key.Right || key == Key.Up || key == Key.Down) && MoveFocus(key)) return true;
            if (key == Key.Enter && focus.Current != null && FocusCandidates().Contains(focus.Current)) return focus.Activate();
            if (SheetHost.Children.Count > 0)
            {
                if (key == Key.Escape || key == Key.Back || key == Key.Enter) SheetHost.Children.RemoveAt(SheetHost.Children.Count - 1); // one level at a time
                return true;
            }
            if (key == Key.Escape)
            {
                if (InStory && picker != null) StopStory(); else if (quiz != null) CloseQuiz(); else if (picker != null && picker.HelpOpen) picker.CloseHelp(); else Close();
                return true;
            }
            if (key == Key.M) { ToggleMusic(); return true; }
            if (key == Key.E) { ToggleEffects(); return true; }
            if (!InStory) return quiz != null ? quiz.HandleKey(key) : picker != null && picker.IsVisible && picker.HandleKey(key);
            switch (key)
            {
                case Key.Right: case Key.Enter: case Key.PageDown: Next(); return true;
                case Key.Space: TogglePause(); return true;
                case Key.Left: case Key.Back: case Key.PageUp: Previous(); return true;
                case Key.S: Skip_Click(this, null); return true;
                default: return false;
            }
        }

        private void Root_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!InStory) return;
            heldPaused = false;
            holdTimer.Start();
        }

        private void Root_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!InStory) return;
            holdTimer.Stop();
            if (heldPaused)
            {
                heldPaused = false;
                UpdateClock();
                return;
            }
            if (slides[deck.Current].Blocking) return; // a waiting slide is answered by its own buttons
            if (e.GetPosition(Root).X < Root.ActualWidth / 3) Previous(); else Next();
        }
    }
}
