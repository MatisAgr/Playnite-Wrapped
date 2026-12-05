using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace PlayniteWrapped.Tests
{
    /// <summary>Guards community translations: a missing text falls back to English, but a broken one would crash or show garbage.</summary>
    public class LocalizationTests
    {
        private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

        private static string Folder()
        {
            for (var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); d != null; d = d.Parent)
            {
                var f = Path.Combine(d.FullName, "src", "PlayniteWrapped", "Localization");
                if (Directory.Exists(f)) return f;
            }
            throw new DirectoryNotFoundException("Localization folder not found");
        }

        public static Dictionary<string, string> Read(string path) =>
            XDocument.Load(path).Root.Elements().ToDictionary(e => (string)e.Attribute(X + "Key"), e => e.Value);

        private static string Placeholders(string s) =>
            string.Join(",", Regex.Matches(s, @"\{(\d+)[^}]*\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x));

        public static IEnumerable<object[]> Languages() =>
            Directory.GetFiles(Folder(), "*.xaml").Where(f => Path.GetFileNameWithoutExtension(f) != "en_US").Select(f => new object[] { Path.GetFileName(f) });

        [Theory]
        [InlineData("de_DE", "de_DE")]
        [InlineData("fr_CA", "fr_FR")] // same language, other region
        [InlineData("pt_PT", "pt_BR")]
        [InlineData("ja_JP", "en_US")] // not translated
        [InlineData("", "en_US")]
        public void The_closest_translation_is_used(string asked, string used) =>
            Assert.Equal(used, PlayniteWrapped.Localization.Loc.Resolve(asked));

        [Fact]
        public void Numbers_are_formatted_in_wrappeds_language_not_windows()
        {
            // ToString("N0") alone uses Windows' culture: "1 001" and "0,4 %" in an English Wrapped on a French Windows.
            var src = Path.Combine(Folder(), "..");
            var bare = Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => new { f, i, l }))
                .Where(x => Regex.IsMatch(x.l, "ToString\\((\"[^\"]*\"|[^,()\"]*\\? \"[^\"]*\" : \"[^\"]*\")\\)"))
                .Select(x => Path.GetFileName(x.f) + ":" + (x.i + 1)).ToList();
            Assert.True(bare.Count == 0, "Format with Loc.Culture: " + string.Join(", ", bare));
        }

        [Fact]
        public void Every_slide_has_a_name_for_the_progress_bar()
        {
            // The progress bar's tooltip reads LOCWrapped_Part_<slide class>; a missing one shows the raw key.
            var en = Read(Path.Combine(Folder(), "en_US.xaml"));
            var missing = typeof(PlayniteWrapped.UI.Slides.SlideBase).Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(typeof(PlayniteWrapped.UI.Slides.SlideBase)) && !t.IsAbstract)
                .Select(t => "LOCWrapped_Part_" + t.Name).Where(k => !en.ContainsKey(k)).ToList();
            Assert.Empty(missing);
        }

        [Fact]
        public void Every_quiz_question_and_fun_fact_has_an_english_text()
        {
            var en = Read(Path.Combine(Folder(), "en_US.xaml"));
            var year = PlayniteWrapped.Stats.Period.Containing(PlayniteWrapped.Stats.PeriodKind.Year, new DateTime(2026, 6, 1), DayOfWeek.Monday);
            var keys = PlayniteWrapped.Stats.Quiz.Keys.SelectMany(k => new[] { "LOCWrapped_Quiz_" + k, "LOCWrapped_Quiz_" + k + "_A" })
                .Concat(PlayniteWrapped.Stats.FunFacts.For(TimeSpan.FromHours(100000), year) // long enough for every fact
                    .SelectMany(f => f.Key == "PeriodShare"
                        ? new[] { "Year", "Month", "Week" }.Select(p => "LOCWrapped_Fact_PeriodShare_" + p)
                        : new[] { "LOCWrapped_Fact_" + f.Key }));
            Assert.Empty(keys.Where(k => !en.ContainsKey(k)));
        }

        [Fact]
        public void Every_translation_file_can_be_chosen() =>
            Assert.Equal(Directory.GetFiles(Folder(), "*.xaml").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x),
                PlayniteWrapped.Localization.Loc.Languages.OrderBy(x => x));

        [Theory]
        [MemberData(nameof(Languages))]
        public void Translation_only_has_english_keys_with_the_same_placeholders(string file)
        {
            var en = Read(Path.Combine(Folder(), "en_US.xaml"));
            var lang = Read(Path.Combine(Folder(), file));
            var problems = new List<string>();
            foreach (var kv in lang)
            {
                if (!en.TryGetValue(kv.Key, out var source)) problems.Add("unknown key " + kv.Key);
                else if (Placeholders(source) != Placeholders(kv.Value)) problems.Add($"{kv.Key}: expects {{{Placeholders(source)}}}, has {{{Placeholders(kv.Value)}}}");
                if (kv.Value.Trim().Length == 0) problems.Add("empty " + kv.Key);
            }
            Assert.True(problems.Count == 0, file + ":\n" + string.Join("\n", problems));
        }
    }
}
