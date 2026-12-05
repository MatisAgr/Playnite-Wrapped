# Translating Playnite Wrapped

Wrapped speaks the language Playnite is set to. Any text that is not translated shows in
English, so a partial translation is welcome too.

| Language | File |
|---|---|
| English (source) | `en_US.xaml` |
| Français | `fr_FR.xaml` |
| Español | `es_ES.xaml` |
| Deutsch | `de_DE.xaml` |
| Italiano | `it_IT.xaml` |
| Português (Brasil) | `pt_BR.xaml` |

All files live in [`src/PlayniteWrapped/Localization/`](../../src/PlayniteWrapped/Localization/).

## Add a language

1. Copy `en_US.xaml` and name the copy after Playnite's code for your language: `pl_PL.xaml`,
   `ru_RU.xaml`, `zh_CN.xaml`, `ja_JP.xaml`, `pt_PT.xaml`… The name must match exactly, or
   Wrapped will not find the file.
2. Translate the text between `>` and `</sys:String>`. Leave the `x:Key="…"` part as it is.
3. Make Wrapped offer it (skip this if you only send the file in an issue):
   - add the code to `Languages` in
     [`src/PlayniteWrapped/Localization/Loc.cs`](../../src/PlayniteWrapped/Localization/Loc.cs);
   - add a line to the language list of
     [`src/PlayniteWrapped/WrappedSettingsView.xaml`](../../src/PlayniteWrapped/WrappedSettingsView.xaml),
     with the language's own name: `<ComboBoxItem Tag="pl_PL" Content="Polski" />`;
   - add a row to the *Translations* table of the [README](../../README.md).

   Without the first step the file is never loaded; the tests catch it.
4. Open a pull request with the changes.

No Git? Open an issue and attach the file: it will be added for you.

## Update a language

When new texts are added in English, list what your language is missing:

```powershell
python tools/checkloc.py de_DE
```

It prints the missing lines in English, ready to paste before `</ResourceDictionary>` and
translate. `python tools/checkloc.py` alone gives the progress of every language.

## Rules

- **Keep the placeholders.** `{0}`, `{1}`, `{2}` are replaced by numbers, names or dates.
  Each one must stay in your text, in any order that reads well:
  `{0} of your play time, in {1}.` → `{1}: {0} deiner Spielzeit.` is fine.
- **Escape three characters:** write `&amp;` for &, `&lt;` for <, `&gt;` for >.
- **No leading spaces, no double spaces:** XAML removes them.
- **Keep it short.** Texts sit on full-screen slides; titles over ~40 characters may wrap.
- **Address the player the friendly way** (tu, du, tú, tu, você): the story talks to one person.
- `LOCWrapped_LaterTag` becomes a Playnite tag on the player's games: once released, changing
  it creates a second tag.

## Check before sending

```powershell
python tools/checkloc.py
```

It exits with an error when a key does not exist in English, a placeholder is missing or a
text is empty. The test suite (`dotnet test`) runs the same check, so a broken file also fails the
tests.

To see your translation in Playnite, build and install it (see *Build* in the README), then
pick your language in Playnite's settings and restart Playnite.
