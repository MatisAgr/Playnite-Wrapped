using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PlayniteWrapped.Stats;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;
using PlayniteWrapped.Localization;
using PlayniteWrapped.UI;

namespace PlayniteWrapped
{
    public class WrappedPlugin : GenericPlugin
    {
        public const string GitHubUrl = "https://github.com/MatisAgr/Playnite-Wrapped"; // the help hides its GitHub button while empty
        public static readonly Guid PluginId = Guid.Parse("0b7ea4b2-c613-48ea-bb16-097ab51a69ba");
        public static WrappedPlugin Instance { get; private set; }

        public override Guid Id => PluginId;
        public WrappedSettings Settings { get; }

        public WrappedPlugin(IPlayniteAPI api) : base(api)
        {
            Instance = this;
            Settings = LoadPluginSettings<WrappedSettings>() ?? new WrappedSettings();
            Loc.Load(api.ApplicationSettings.Language, Settings.Language);
            Settings.Plugin = this;
            Properties = new GenericPluginProperties { HasSettings = true };
            // Theme bricks: Wrapped_PluginButton, Wrapped_PluginPanel and {PluginSettings Plugin=Wrapped, Path=...} (docs/wiki/Theme-integration.md).
            AddCustomElementSupport(new AddCustomElementSupportArgs { SourceName = ThemeSource, ElementList = new List<string> { "PluginButton", "PluginPanel" } });
            AddSettingsSupport(new AddSettingsSupportArgs { SourceName = ThemeSource, SettingsRoot = nameof(Theme) });
        }

        public const string ThemeSource = "Wrapped";
        public ThemeData Theme { get; } = new ThemeData();

        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            switch (args.Name)
            {
                case "PluginButton": return new GameButton();
                case "PluginPanel": return new GamePanel();
                default: return null;
            }
        }

        private readonly object historyLock = new object();
        private Task<LibrarySnapshot> history;
        private DateTime historyAt;

        /// <summary>Every session and unlock, read in the background and reused for two minutes (a finished game refreshes it).</summary>
        public Task<LibrarySnapshot> History()
        {
            lock (historyLock)
            {
                if (history == null || history.IsFaulted || (history.IsCompleted && DateTime.Now - historyAt > TimeSpan.FromMinutes(2)))
                {
                    history = Task.Run(() => LibrarySnapshot.Load(PlayniteApi));
                    historyAt = DateTime.Now;
                }
                return history;
            }
        }

        // GameActivity writes the session when the game stops: read again shortly after.
        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
            lock (historyLock) historyAt = DateTime.MinValue;
        }

        public override void OnGameSelected(OnGameSelectedEventArgs args)
        {
            var game = args.NewValue?.Count == 1 ? args.NewValue[0].Id : Guid.Empty;
            if (game == Guid.Empty) { Theme.Show(Guid.Empty, null); return; }
            History().ContinueWith(t =>
            {
                var stats = t.Status == TaskStatus.RanToCompletion ? GameStats.For(game, t.Result.Sessions, t.Result.Achievements) : null;
                Application.Current?.Dispatcher.BeginInvoke((Action)(() => Theme.Show(game, stats)));
            });
        }

        public override ISettings GetSettings(bool firstRunSettings) => Settings;
        public override UserControl GetSettingsView(bool firstRunSettings) => new WrappedSettingsView();

        private static readonly ILogger logger = LogManager.GetLogger();

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            UI.Audio.ForgetOldMusic(Settings);
            if (!Settings.NotifyNewPeriod) return;
            Task.Run(() =>
            {
                try
                {
                    var now = DateTime.Now;
                    var firstDay = WrappedWindow.FirstDayOfWeek;
                    // Read only when a period was not announced yet, which is rare; shared with the game pages.
                    bool HasData(Period p)
                    {
                        var snap = History().GetAwaiter().GetResult();
                        return snap.Sessions.Any(x => p.Contains(x.StartLocal)) || snap.Achievements.Unlocks.Any(u => p.Contains(u.UnlockLocal));
                    }
                    var due = NotificationRule.Due(now, Settings, HasData, firstDay);
                    if (due == null) return;
                    var finished = Period.Containing(due.Value, now, firstDay).Previous();
                    PlayniteApi.Notifications.Add(new NotificationMessage("wrapped-ready",
                        Loc.Format("LOCWrapped_Notify_" + due.Value, Format.PeriodLabel(finished)), NotificationType.Info, () => OpenWrapped(finished)));
                    NotificationRule.Mark(now, Settings, firstDay);
                    SavePluginSettings(Settings);
                }
                catch (Exception e) { logger.Error(e, "Wrapped notification check failed"); }
            });
        }

        public static void OpenSettings()
        {
            try { API.Instance.MainView.OpenPluginSettings(PluginId); }
            catch (Exception ex) { logger.Warn(ex, "Wrapped: could not open its settings"); }
        }

        public void OpenWrapped() => OpenWrapped(null);

        public void OpenWrapped(Period? initial) => Open(() => LibrarySnapshot.Load(PlayniteApi), initial);

        /// <summary>The Wrapped of some games only: their sessions, unlocks and periods.</summary>
        /// <summary>One game: its story starts at once over the period the settings pick. Several: the picker, cut down to them.</summary>
        public void OpenGameWrapped(ICollection<Guid> games)
        {
            var set = new HashSet<Guid>(games);
            Open(() => LibrarySnapshot.Load(PlayniteApi).ForGames(set), null, set.Count == 1 ? set.First() : (Guid?)null, set.Count > 1 ? set.Count : 0);
        }

        private void Open(Func<LibrarySnapshot> load, Period? initial, Guid? focus = null, int selection = 0)
        {
            try
            {
                var app = PlayniteApi.Dialogs.GetCurrentAppWindow();
                var window = new WrappedWindow(load, Settings, initial, PlayniteApi.ApplicationInfo.Mode == ApplicationMode.Fullscreen, focus, selection);
                // Owned through Win32 only: as a WPF child, Playnite darkens its window whenever one of its own dialogs opens meanwhile, and keeps it dark after Wrapped closes.
                new System.Windows.Interop.WindowInteropHelper(window).Owner = new System.Windows.Interop.WindowInteropHelper(app).Handle;
                window.Closing += (_, __) => app.Activate();
                window.Show();
                window.Activate();
            }
            catch (Exception e)
            {
                logger.Error(e, "Wrapped failed to open");
                PlayniteApi.Dialogs.ShowErrorMessage(e.Message, "Playnite Wrapped");
            }
        }

        // Same path as docs/logo/logo-mono.svg (24×24, even-odd).
        public const string LogoGeometry = "M13.82 1.66 A10.5 10.5 0 0 1 21.87 8.41 L18.58 9.61 A7 7 0 0 0 13.22 5.11 Z M22.5 12 A10.5 10.5 0 0 1 8.41 21.87 L9.61 18.58 A7 7 0 0 0 19 12 Z M5.25 20.04 A10.5 10.5 0 0 1 10.18 1.66 L10.78 5.11 A7 7 0 0 0 7.5 17.36 Z M16.6 12 L9.7 15.98 L9.7 8.02 Z";

        // A one-colour glyph painted with the inherited text colour, so it follows the theme and the sidebar's hover / selected states like icon-font glyphs do.
        public static FrameworkElement CreateLogoIcon()
        {
            var icon = new System.Windows.Shapes.Path { Data = System.Windows.Media.Geometry.Parse(LogoGeometry), Stretch = System.Windows.Media.Stretch.Uniform };
            icon.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding
            {
                Path = new PropertyPath(System.Windows.Documents.TextElement.ForegroundProperty),
                RelativeSource = System.Windows.Data.RelativeSource.Self,
                FallbackValue = Application.Current?.TryFindResource("TextBrush")
            });
            return icon;
        }

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            yield return new SidebarItem
            {
                Title = "Wrapped",
                Type = SiderbarItemType.Button,
                Icon = CreateLogoIcon(),
                Activated = OpenWrapped
            };
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem { MenuSection = "@Wrapped", Description = "Wrapped", Action = _ => OpenWrapped() };
        }

        // Fullscreen mode has no main menu for extensions; the game menu is the fallback entry.
        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            var games = args.Games.Select(g => g.Id).ToList();
            yield return new GameMenuItem
            {
                MenuSection = "Wrapped",
                Description = games.Count == 1 ? Loc.Get("LOCWrapped_GameMenu_ThisGame") : Loc.Format("LOCWrapped_GameMenu_TheseGames", games.Count),
                Action = _ => OpenGameWrapped(games)
            };
            yield return new GameMenuItem { MenuSection = "Wrapped", Description = Loc.Get("LOCWrapped_GameMenu_Open"), Action = _ => OpenWrapped() };
        }
    }
}
