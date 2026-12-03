using System;
using System.Windows;

namespace PlayniteWrapped.Localization
{
    public static class Loc
    {
        /// <summary>Merges English, then the Playnite language on top (missing keys fall back to English).</summary>
        public static void Load(string playniteLanguage)
        {
            Merge("en_US");
            if (!string.IsNullOrEmpty(playniteLanguage) && playniteLanguage != "en_US") Merge(playniteLanguage);
        }

        private static void Merge(string lang)
        {
            try
            {
                var dict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/PlayniteWrapped;component/Localization/{lang}.xaml") };
                Application.Current.Resources.MergedDictionaries.Add(dict);
            }
            catch (Exception) { /* language not translated: English stays */ }
        }

        public static string Get(string key) => Application.Current?.TryFindResource(key) as string ?? key;

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);
    }
}
