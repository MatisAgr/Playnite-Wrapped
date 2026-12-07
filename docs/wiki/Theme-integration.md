# Theme integration

Wrapped gives desktop themes a button and a panel for the selected game, plus values and a
command to bind to, the same way SuccessStory or GameActivity do. A theme can place them
anywhere in its game views; when Wrapped is not installed, they stay empty and nothing breaks.

Everything on this page needs Wrapped 1.1.0 or later.

![Stardust prototype: Wrapped button and tab on a game's page](../screenshots/game-page-stardust.jpg)

*A prototype in Stardust 2.0: the Wrapped button in the action bar and a Wrapped tab next to
Description and Activity. The snippets are at the end of this page.*

## The building blocks

| Block | Kind | Use it for |
|---|---|---|
| `Wrapped_PluginButton` | element | A ready-made button that opens the game's Wrapped. |
| `Wrapped_PluginPanel` | element | The full card: the game's story at a glance, with its own "Play its Wrapped" button. |
| `{PluginSettings Plugin=Wrapped, Path=...}` | values | Your own layout: numbers, dates and durations of the selected game. |
| `OpenWrapped` | command | Your own button, styled like the rest of the theme. |
| `HasData` | value | Hiding a tab, a section or a button when the game has nothing to show. |

## Elements

| Element | What it shows |
|---|---|
| `Wrapped_PluginButton` | A square button with the Wrapped logo. It opens the game's own Wrapped. |
| `Wrapped_PluginPanel` | A Wrapped card in its own colours (tinted by the game) with the game's history: total time, sessions, days played, first and last session, longest and average session, longest streak, best month, favourite day, peak hour, achievements and the rarest one, play time per month, and a button that opens the game's Wrapped. |

```xml
<ContentControl x:Name="Wrapped_PluginButton" Height="40" />
<ContentControl x:Name="Wrapped_PluginPanel" Margin="0,20,0,0" />
```

- Both collapse on their own when the game has no session and no achievement.
- The button takes the height you give it and stays square. It uses the theme's default `Button` style.
- The panel is a dark card that reads the same on any theme.
- The panel and the game's Wrapped cover the period the user picks in Wrapped's settings
  (**Game page → Period covered**: all time, this year, this month or this week). The panel
  names that period in its top-right corner.

## Values

`{PluginSettings Plugin=Wrapped, Path=...}` follows the selected game. These values always
cover the game's whole history, whatever period the settings pick.

| Path | Type | Value | Example |
|---|---|---|---|
| `HasData` | bool | The game has at least one session or achievement. | `True` |
| `TotalTime` | string | Time played, formatted in the user's language; empty without a session. | `43 h` |
| `TotalHours` | double | Time played in hours, one decimal, for your own formatting. | `42.8` |
| `Sessions` | int | Number of sessions. | `34` |
| `DaysPlayed` | int | Days with at least one session. | `23` |
| `FirstPlayed` | string | Date of the first session; empty without a session. | `13 June 2026` |
| `LastPlayed` | string | Date of the last session; empty without a session. | `6 December 2026` |
| `LongestSession` | string | Longest session; empty without a session. | `4h 44` |
| `AverageSession` | string | Average session; empty without a session. | `1h 15` |
| `LongestStreak` | int | Most days played in a row. | `5` |
| `Unlocked` | int | Achievements unlocked. | `32` |
| `AchievementTotal` | int | Achievements the game has; 0 when no source knows. | `126` |

```xml
<TextBlock Text="{PluginSettings Plugin=Wrapped, Path=TotalTime}" />
<TextBlock Text="{PluginSettings Plugin=Wrapped, Path=Sessions, StringFormat='{}{0} sessions'}" />
<TextBlock>
    <Run Text="{PluginSettings Plugin=Wrapped, Path=Unlocked, Mode=OneWay}" />
    <Run Text="/" />
    <Run Text="{PluginSettings Plugin=Wrapped, Path=AchievementTotal, Mode=OneWay}" />
</TextBlock>
```

Text values are already formatted in the language the user picked for Wrapped. Labels around
them ("sessions", "longest session") are yours to write.

## Command

`OpenWrapped` opens the selected game's Wrapped. It is disabled when the game has no data, so a
button bound to it greys out on its own.

```xml
<Button Command="{PluginSettings Plugin=Wrapped, Path=OpenWrapped}"
        Content="Wrapped"
        Style="{DynamicResource YourThemeButtonStyle}" />
```

## Hiding when there is nothing to show

Bind `Visibility` to `HasData`. `FallbackValue=Collapsed` keeps the block hidden for users
without Wrapped.

```xml
<TabItem Visibility="{PluginSettings Plugin=Wrapped, Path=HasData, FallbackValue=Collapsed,
                      Converter={StaticResource BooleanToVisibilityConverter}}">
    <TabItem.Header>
        <TextBlock Style="{DynamicResource DetailsViewTabHeaderStyle}" Text="Wrapped" />
    </TabItem.Header>
    <ContentControl x:Name="Wrapped_PluginPanel" Margin="0,25,20,0" />
</TabItem>
```

## The Stardust prototype

The screenshot above is Stardust 2.0 with three additions. They are a local prototype, not part
of Stardust.

In `Views/DetailsViewGameOverview.xaml`, in the action bar, before `SystemChecker_PluginButton`:

```xml
<ContentControl x:Name="Wrapped_PluginButton"
    Height="40"
    Margin="0,0,10,10"
    VerticalAlignment="Center"
    DockPanel.Dock="Left"
    Visibility="{PluginSettings Plugin=Wrapped, Path=HasData, FallbackValue=Collapsed, Converter={StaticResource BooleanToVisibilityConverter}}" />
```

In the same file, a tab after the GameActivity one:

```xml
<!--region Wrapped-->
<TabItem Visibility="{PluginSettings Plugin=Wrapped, Path=HasData, FallbackValue=Collapsed, Converter={StaticResource BooleanToVisibilityConverter}}">
    <TabItem.Header>
        <TextBlock Style="{DynamicResource DetailsViewTabHeaderStyle}" Text="Wrapped" />
    </TabItem.Header>
    <ContentControl x:Name="Wrapped_PluginPanel" Margin="0,25,20,0" />
</TabItem>
<!--endregion-->
```

In `Views/GridViewGameOverview.xaml`, at the end of the GameActivity section:

```xml
<ContentControl x:Name="Wrapped_PluginPanel" Margin="0,20,0,0" />
```

## Where the data comes from

Sessions come from GameActivity and achievements from Playnite Achievements or SuccessStory.
Wrapped reads them in the background and keeps them for two minutes; a game that stops refreshes
them. Wrapped never writes to their data.

## Without a theme

Right-click a game (or several) → **Wrapped** → **Wrapped for this game**. This works in every
theme, the default ones included, and in fullscreen mode from the game's menu.
