using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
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

        public WrappedPlugin(IPlayniteAPI api) : base(api)
        {
            Instance = this;
            Loc.Load(api.ApplicationSettings.Language);
        }

        public void OpenWrapped()
        {
            var report = SampleReport.Create(PlayniteApi, out var lib);
            var window = new WrappedWindow(report, lib) { Owner = PlayniteApi.Dialogs.GetCurrentAppWindow() };
            window.Show();
            window.Activate();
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
