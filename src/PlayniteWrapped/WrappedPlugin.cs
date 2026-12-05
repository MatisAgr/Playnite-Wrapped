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
                    var snap = LibrarySnapshot.Load(PlayniteApi);
                    bool HasData(Period p) => snap.Sessions.Any(x => p.Contains(x.StartLocal)) || snap.Achievements.Unlocks.Any(u => p.Contains(u.UnlockLocal));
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

        public void OpenWrapped() => OpenWrapped(null);

        public void OpenWrapped(Period? initial)
        {
            try
            {
                var app = PlayniteApi.Dialogs.GetCurrentAppWindow();
                var window = new WrappedWindow(() => LibrarySnapshot.Load(PlayniteApi), Settings, initial, PlayniteApi.ApplicationInfo.Mode == ApplicationMode.Fullscreen);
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
            yield return new GameMenuItem { Description = "Wrapped", Action = _ => OpenWrapped() };
        }
    }
}
