# Third-party source

`LegacySqlNado.cs` is [SQLNado](https://github.com/smourier/SQLNado) by Simon Mourier (MIT), which Wrapped uses to read
PlayniteAchievements' SQLite database. It is an unmodified copy of
[`Amalgamation/LegacySqlNado.cs`](https://github.com/smourier/SQLNado/blob/10aea6cb351370f7dbb516b7c18d4c856e61f721/Amalgamation/LegacySqlNado.cs),
compiled into the plugin.

No SQLite binary is needed here: SQLNado loads the one in Playnite's folder, else Windows' own `winsqlite3.dll`, as the tests do.
