using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace PlayniteWrapped.Localization
{
    public static class Loc
    {
        /// <summary>Every translation shipped in Localization/.</summary>
        public static readonly string[] Languages = { "en_US", "fr_FR", "es_ES", "de_DE", "it_IT", "pt_BR" };

        private static readonly List<ResourceDictionary> merged = new List<ResourceDictionary>();

        /// <summary>Dates and numbers follow the language Wrapped speaks, not only Windows'.</summary>
        public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentCulture;

        /// <summary>Merges English, then the language on top (missing keys fall back to English). Can run again to switch.</summary>
        /// <param name="chosen">The language picked in Wrapped's settings; empty follows Playnite.</param>
        public static void Load(string playniteLanguage, string chosen = null)
        {
            foreach (var d in merged) Application.Current.Resources.MergedDictionaries.Remove(d);
            merged.Clear();
            var lang = Resolve(string.IsNullOrEmpty(chosen) ? playniteLanguage : chosen);
            Merge("en_US");
            if (lang != "en_US") Merge(lang);
            var windows = CultureInfo.CurrentCulture;
            // Same language as Windows: keep the user's regional formats (fr-BE stays fr-BE).
            try { Culture = windows.Name.StartsWith(lang.Substring(0, 2)) ? windows : new CultureInfo(lang.Replace('_', '-')); }
            catch (CultureNotFoundException) { Culture = windows; }
        }

        /// <summary>The closest translation: the same code, else the same language (fr_CA → fr_FR), else English.</summary>
        public static string Resolve(string code)
        {
            if (string.IsNullOrEmpty(code)) return "en_US";
            if (Languages.Contains(code)) return code;
            var language = code.Split('_', '-')[0] + "_";
            return Languages.FirstOrDefault(l => l.StartsWith(language)) ?? "en_US";
        }

        private static void Merge(string lang)
        {
            try
            {
                var dict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/PlayniteWrapped;component/Localization/{lang}.xaml") };
                Application.Current.Resources.MergedDictionaries.Add(dict);
                merged.Add(dict);
            }
            catch (Exception) { /* language not translated: English stays */ }
        }

        public static string Get(string key) => Application.Current?.TryFindResource(key) as string ?? key;

        public static string Format(string key, params object[] args) => string.Format(Culture, Get(key), args);
    }
}
