# Theme integration

Wrapped gives desktop themes a button and a panel for the selected game, plus values to
bind to, the same way SuccessStory or GameActivity do. A theme can place them anywhere in
its game views; when Wrapped is not installed, they stay empty and nothing breaks.

## Elements

| Element | What it shows |
|---|---|
| `Wrapped_PluginButton` | A square button with the Wrapped logo. It opens the game's own Wrapped. |
| `Wrapped_PluginPanel` | A Wrapped card in its own colours (tinted by the game) with the game's whole history: total time, sessions, days played, first and last session, longest and average session, longest streak, best month, favourite day, peak hour, achievements and the rarest one, play time per month, and a button that opens the game's Wrapped. |

The panel covers the period picked in Wrapped's settings (all time, this year, this month or this week).
Both collapse when the game has no session and no achievement. The button uses the theme's
default `Button` style; the panel is a dark card that reads the same on any theme.

```xml
<ContentControl x:Name="Wrapped_PluginButton" Height="40" />
<ContentControl x:Name="Wrapped_PluginPanel" Margin="0,20,0,0" />
```

The button takes the height you give it and stays square.

## Values

`{PluginSettings Plugin=Wrapped, Path=...}` follows the selected game:

| Path | Type | Value |
|---|---|---|
| `HasData` | bool | The game has at least one session or achievement. |
| `TotalTime` | string | Time played, formatted ("32 h"); empty without a session. |
| `Sessions` | int | Number of sessions. |
| `Unlocked` | int | Achievements unlocked. |

Hide a tab or a button when there is nothing to show:

```xml
<TabItem Visibility="{PluginSettings Plugin=Wrapped, Path=HasData, FallbackValue=Collapsed,
                      Converter={StaticResource BooleanToVisibilityConverter}}">
    <TabItem.Header>
        <TextBlock Style="{DynamicResource DetailsViewTabHeaderStyle}" Text="Wrapped" />
    </TabItem.Header>
    <ContentControl x:Name="Wrapped_PluginPanel" Margin="0,25,20,0" />
</TabItem>
```

`FallbackValue=Collapsed` keeps the tab hidden for users without Wrapped.

## Where the data comes from

Sessions come from GameActivity and achievements from Playnite Achievements or
SuccessStory. Wrapped reads them in the background and keeps them for two minutes; a game
that stops refreshes them.

## Without a theme

Right-click a game (or several) → **Wrapped** → **Wrapped for this game**. This works in
every theme, the default ones included, and in fullscreen mode from the game's menu.
