# Contributing to Playnite Wrapped

Three things are easy to add without knowing the whole plugin:

| I want to… | Page | Needs C#? |
|---|---|---|
| Translate Wrapped, fix a translation or add a language | [Adding a language](Adding-a-language.md) | No |
| Add a question to the quiz | [Adding a quiz question](Adding-a-quiz-question.md) | Yes, a few lines |
| Add a fun fact ("That's 12 movies back to back") | [Adding a fun fact](Adding-a-fun-fact.md) | One line |

No Git? Open an issue with your text or your translated file: it will be added for you.

## Before you start

- Install the [.NET SDK](https://dotnet.microsoft.com/download) (any recent version builds
  the .NET Framework 4.6.2 plugin) and Python 3 for the translation tools.
- The code is C# 7.3: no tuples like `(a, b)`, no `ToHashSet`.
- Every text on screen comes from the translation files: never write a sentence in C#.
- The French text is the original; English is the reference every other language is
  checked against. A text missing in a language shows in English.

## Check your change

```powershell
dotnet test -nologo -v q
```

The tests check, among other things, that every quiz question builds four different
choices, that every question and fun fact has an English text, and that translations keep
their placeholders.

To see it in Playnite, build and install the plugin (see *Build* in the
[README](../../README.md)), then restart Playnite.

## Send it

Open a pull request against the `dev` branch. Say what you added and, for a quiz question,
paste a screenshot of it if you can.

Theme authors: [Theme integration](Theme-integration.md) lists the button, the panel, the values and the command Wrapped gives themes.
