using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using Playnite.SDK;
using Playnite.SDK.Plugins;
using PlayniteWrapped.Localization;
using PlayniteWrapped.UI;

namespace PlayniteWrapped
{
    public class WrappedPlugin : GenericPlugin
    {
        public static readonly Guid PluginId = Guid.Parse("0b7ea4b2-c613-48ea-bb16-097ab51a69ba");
        public static WrappedPlugin Instance { get; private set; }

        public override Guid Id => PluginId;
        public WrappedSettings Settings { get; }

        public WrappedPlugin(IPlayniteAPI api) : base(api)
        {
            Instance = this;
            Loc.Load(api.ApplicationSettings.Language);
            Settings = LoadPluginSettings<WrappedSettings>() ?? new WrappedSettings();
            Settings.Plugin = this;
            Properties = new GenericPluginProperties { HasSettings = true };
        }

        public override ISettings GetSettings(bool firstRunSettings) => Settings;
        public override UserControl GetSettingsView(bool firstRunSettings) => new WrappedSettingsView();

        private static readonly ILogger logger = LogManager.GetLogger();

        public void OpenWrapped()
        {
            try
            {
                var window = new WrappedWindow(() => LibrarySnapshot.Load(PlayniteApi), Settings) { Owner = PlayniteApi.Dialogs.GetCurrentAppWindow() };
                window.Show();
                window.Activate();
            }
            catch (Exception e)
            {
                logger.Error(e, "Wrapped failed to open");
                PlayniteApi.Dialogs.ShowErrorMessage(e.Message, "Playnite Wrapped");
            }
        }

        private string IconPath => Path.Combine(Path.GetDirectoryName(GetType().Assembly.Location), "icon.png");

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            yield return new SidebarItem
            {
                Title = "Wrapped",
                Type = SiderbarItemType.Button,
                Icon = IconPath,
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
