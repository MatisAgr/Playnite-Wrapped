# Adding a quiz question

The quiz asks 10 questions about the player's whole history, drawn at random from about
60 *templates*. A template reads the player's data and returns one question with four
choices, or nothing when the data cannot make a good question.

## How a question is shown

| Text | Translation key | Placeholders |
|---|---|---|
| The question | `LOCWrapped_Quiz_<Key>` | `args` |
| The explanation, after the answer | `LOCWrapped_Quiz_<Key>_A` | `explain` |
| The four choices | — | each choice |

Wrapped shows every value according to its type, in the player's language:

| Value | Shows as |
|---|---|
| `Guid` (a game id) | the game's name, with its cover |
| `QuizHours` | `12 h`, `1.5 h` |
| `QuizMonth` | `March 2025` |
| `QuizDays` | `45 days`, `3 months`, `2 years` |
| `QuizPercent` (0..1) | `42 %` |
| `QuizHour` (0..23) | `9:00 PM` |
| `TimeSpan` | `45 min`, `2h 15` |
| `DateTime` | `3 March 2025` |
| `DayOfWeek` | `Saturday` |
| `int` | `1,234` |
| `string` | as is (a genre, a platform…); a `LOCWrapped_…` key is translated |

## 1. Write the template

Templates live in the `Templates` dictionary of
[`src/PlayniteWrapped/Stats/Quiz.cs`](../../src/PlayniteWrapped/Stats/Quiz.cs). Each one is
`(d, r) => question`, where `d` is the player's data (`QuizData`) and `r` the random
generator to use for any random pick.

`QuizData` gives you, for visible games only:

| Field | What |
|---|---|
| `Sessions` | every session, oldest first (`GameId`, `StartLocal`, `Seconds`) |
| `Sec`, `Count`, `First` | per game: seconds played, sessions, first session |
| `Top` | games by play time, most played first |
| `ByDay`, `ByMonth`, `ByYear` | seconds per game in each day, month, year |
| `Unlocks`, `Totals` | achievements unlocked, achievement count per game |
| `Backlog`, `LibraryCount` | games never played, games in the library |
| `Lib.Find(id)` | a game's details: name, genres, platforms, release year… |

Most questions fit one of the helpers at the bottom of `Quiz.cs`:

| Helper | Question |
|---|---|
| `Pick4(key, games, score, d, r, explain)` | "Which of these 4 games has the highest *score*?" |
| `TopWhere(key, filter, d, r)` | "Which game did you play most *in these sessions*?" |
| `TopShare(key, d, names, fallback, r)` | "Which *genre / platform / developer* did you play most?" |
| `Num(key, value, r)` | "How many…?" with 3 plausible wrong numbers |
| `Q(key, correct, pool, r, …)` | anything else: the answer and a pool of wrong ones |

A real one, "Which of these games have you launched most often?":

```csharp
["OftenLaunched"] = (d, r) => Pick4("OftenLaunched", d.Top.Take(15).Where(g => d.Count.ContainsKey(g)),
    g => d.Count[g], d, r, g => new object[] { g, d.Count[g] }),
```

`Pick4` takes four games with different scores, the highest is the answer, and
`explain` gives the placeholders of the explanation (the game, then its count). The second
value is also shown under each choice once the player has answered.

With `Q`, pass what the question needs:

```csharp
return Q("MyKey", answer, wrongChoices, r,
    args: new object[] { /* {0}, {1}… of the question */ },
    explain: new object[] { /* {0}, {1}… of the explanation */ },
    game: gameId,               // optional: the game whose artwork dresses the question
    note: choice => value);     // optional: a value shown under each choice after answering
```

`Q` returns `null` when it cannot find 3 different wrong choices.

## 2. The rules

- **Return `null` rather than a weak question.** Too little data (a new player, no
  achievements, fewer than 4 games), a tie, an answer that is not clearly true: `null`. The
  quiz then draws another template.
- **Four choices that read differently.** Two choices that both show `12 h` or `2 years` make
  the question unfair. Round values the way they are shown (`QuizHours` rounds to 0.1 h under
  10 h, to the hour above; `QuizDays` reads whole years, then months) before comparing them.
- **Plausible wrong answers.** Draw them from the player's own data (their other games, their
  other months) so the answer is not obvious.
- **Use `r`, never `new Random()`,** so the tests can replay a question.
- **The player's whole history**, not the period of the story: the quiz is the same from any
  Wrapped.
- **Talk to the player** ("you"), in a friendly tone, and keep the question on two lines.

## 3. Add the texts

Two texts per question, in
[`fr_FR.xaml`](../../src/PlayniteWrapped/Localization/fr_FR.xaml) and
[`en_US.xaml`](../../src/PlayniteWrapped/Localization/en_US.xaml), or through the tool:

```json
[{"Quiz_MyKey": "Quel jeu as-tu lancé le plus souvent ?",
  "Quiz_MyKey_A": "{0}, avec {1} sessions."},
 {"Quiz_MyKey": "Which game have you launched most often?",
  "Quiz_MyKey_A": "{0}, with {1} sessions."}]
```

```powershell
python tools/addloc.py strings.json
```

The explanation follows "Correct!" or "Nope." and gives the answer with the fact
behind it.

## 4. Test it

[`tests/PlayniteWrapped.Tests/QuizTests.cs`](../../tests/PlayniteWrapped.Tests/QuizTests.cs)
already builds every template on a rich fake history (`Rich`): your question must build
there with four different choices. If it needs data `Rich` lacks, add that data to it.

Add one test that checks the answer is right:

```csharp
[Fact]
public void My_key_answer_is_the_most_launched_of_the_four()
{
    var data = Rich(out _);
    var q = Quiz.Make("MyKey", data, new Random(1));
    var expected = q.Choices.Cast<Guid>().OrderByDescending(g => data.Count[g]).First();
    Assert.Equal(expected, q.Choices[q.Answer]);
}
```

And one for the case where it must return `null`, if there is one. Then:

```powershell
dotnet test -nologo -v q
```

To try it in Playnite, press `Q` on Wrapped's home screen.
