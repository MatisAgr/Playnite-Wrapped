using System.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace PlayniteWrapped.Data
{
    public static class GameInfoMapper
    {
        private static readonly System.Guid SteamLibrary = new System.Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab");

        public static GameInfo From(Game g, IPlayniteAPI api) => new GameInfo
        {
            Id = g.Id,
            Name = g.Name,
            CoverPath = string.IsNullOrEmpty(g.CoverImage) ? null : api.Database.GetFullFilePath(g.CoverImage),
            BackgroundPath = string.IsNullOrEmpty(g.BackgroundImage) ? null : api.Database.GetFullFilePath(g.BackgroundImage),
            Genres = g.Genres?.Select(x => x.Name).ToList() ?? new System.Collections.Generic.List<string>(),
            Tags = g.Tags?.Select(x => x.Name).ToList() ?? new System.Collections.Generic.List<string>(),
            Platforms = g.Platforms?.Select(x => x.Name).ToList() ?? new System.Collections.Generic.List<string>(),
            Source = g.Source?.Name,
            SteamAppId = g.PluginId == SteamLibrary ? g.GameId : null,
            AddedLocal = g.Added?.ToLocalTime(),
            Hidden = g.Hidden,
            IsEmulated = g.GameActions?.Any(a => a.Type == GameActionType.Emulator) == true,
            Playtime = System.TimeSpan.FromSeconds(g.Playtime),
            ReleaseYear = g.ReleaseDate?.Year,
            Developers = g.Developers?.Select(x => x.Name).ToList() ?? new System.Collections.Generic.List<string>(),
            Publishers = g.Publishers?.Select(x => x.Name).ToList() ?? new System.Collections.Generic.List<string>(),
            Score = g.CriticScore ?? g.CommunityScore
        };
    }
}
