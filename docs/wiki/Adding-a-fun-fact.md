# Adding a fun fact

Fun facts turn the play time of the period into everyday comparisons, on the *Total time*
slide: "That's 12 movies back to back", "Enough to fly to the Moon 3 times". The player
clicks to see the next one.

A fun fact is a unit with a duration: Wrapped divides the play time by it. Only facts that
reach **2 or more** are shown, so every text can be plural.

## 1. Add the unit

In [`src/PlayniteWrapped/Stats/FunFacts.cs`](../../src/PlayniteWrapped/Stats/FunFacts.cs), add
one line to `Counts`: a key and how many **hours** one unit lasts.

```csharp
U("Concerts", 2.5),          // a stadium show, encore included
```

Say where the duration comes from in a comment when it is not obvious.

## 2. Add the texts

The key becomes `LOCWrapped_Fact_<Key>`. `{0}` is the count, already rounded and formatted
for the player's language. Add it to
[`fr_FR.xaml`](../../src/PlayniteWrapped/Localization/fr_FR.xaml) and
[`en_US.xaml`](../../src/PlayniteWrapped/Localization/en_US.xaml), just before
`</ResourceDictionary>`:

```xml
<sys:String x:Key="LOCWrapped_Fact_Concerts">Enough for {0} stadium concerts, encores included.</sys:String>
```

Or put both texts in a JSON file and let the tool write them:

```json
[{"Fact_Concerts": "De quoi assister à {0} concerts au stade, rappels compris."},
 {"Fact_Concerts": "Enough for {0} stadium concerts, encores included."}]
```

```powershell
python tools/addloc.py strings.json
```

Other languages show the English text until someone translates it.

## 3. Test it

Add a test in
[`tests/PlayniteWrapped.Tests/FunFactsTests.cs`](../../tests/PlayniteWrapped.Tests/FunFactsTests.cs):

```csharp
[Fact]
public void Concerts_last_two_and_a_half_hours()
{
    var f = FunFacts.For(TimeSpan.FromHours(10), Year2026).Single(x => x.Key == "Concerts");
    Assert.Equal(4, f.Value);
}
```

Then run `dotnet test -nologo -v q`. A fact without an English text fails the tests.

## What makes a good fun fact

- **Something everyone pictures**: a film, a train journey, a night's sleep. Not a number
  the player has to look up.
- **A unit that fits play times**: from minutes (a song) to days (the Trans-Siberian). A unit of
  500 hours would almost never reach 2.
- **True**: an approximate but honest duration, with its source in a comment.
- **Short**: one line on a full-screen slide.
