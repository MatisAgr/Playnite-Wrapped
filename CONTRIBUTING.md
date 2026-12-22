# Contributing to Playnite Wrapped

Thanks for helping out. The quickest contributions are new quiz questions, fun facts and
translations; the [contributor wiki](docs/wiki/Home.md) walks through each one step by step.

## Building

Playnite Wrapped is a C# plugin for Playnite: .NET Framework 4.6.2, WPF, PlayniteSDK 6.19.0
(see `src/PlayniteWrapped/PlayniteWrapped.csproj`). You need:

- A .NET SDK with `dotnet` (any recent version builds the net462 projects).
- Playnite installed, which provides `Toolbox.exe`.

```powershell
dotnet test -nologo -v q     # run the tests
.\tools\redeploy.ps1         # close Playnite, install the build, restart it
.\tools\pack.ps1             # build Release and produce dist\*.pext
```

## Code rules

- Write C# 7.3: no tuples like `(a, b)`, no `ToHashSet` (see the [wiki](docs/wiki/Home.md)).
- Don't write visible text as a literal in C#. Use `Loc.Get` or `Loc.Format`.

## Translations and text

New visible text goes into the language files with the script, using keys without the
`LOCWrapped_` prefix:

```powershell
python tools/addloc.py strings.json      # strings.json: [{fr...}, {en...}]
python tools/checkloc.py [lang]          # list missing texts for a language
```

`addloc.py` writes French and English only. For other languages, see
[Adding a language](docs/wiki/Adding-a-language.md).

## Branches and commits

- Start your branch from `dev` and open the pull request against `dev`, not `main`.
- Branch names use a prefix: `feat/`, `fix/` or `chore/`.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/)
  (`feat:`, `fix:`, `chore:`), as in the existing history.

## Before opening a pull request

- `dotnet test` passes.
- New visible text is added with `tools/addloc.py`.
- The C# 7.3 limits above still hold.

The pull request template asks for a short summary, the test results and the new strings.

## Where things are

- `src/PlayniteWrapped/Data/`: read-only readers for the other extensions' data.
- `src/PlayniteWrapped/Stats/`: pure, tested logic.
- `src/PlayniteWrapped/UI/`: the WPF window and slides.
- `tests/PlayniteWrapped.Tests/`: the xunit tests.
- `docs/wiki/`: translations, quiz questions and fun facts.
