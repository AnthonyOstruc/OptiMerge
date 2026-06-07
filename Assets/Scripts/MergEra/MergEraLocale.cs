using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergEra
{
    /// Static locale registry. Loads Resources/Locale/Locale_{code}.json once at startup,
    /// then serves `Get(key)` lookups synchronously. Falls back to English then to the raw key.
    ///
    /// Usage:
    ///   MergEraLocale.Initialize("fr");
    ///   string label = MergEraLocale.Get("hud.score");
    ///   string moves = MergEraLocale.Format("hud.moves_format", remaining);
    public static class MergEraLocale
    {
        public const string DefaultLanguage = "en";
        public const string FallbackLanguage = "en";

        public static event Action OnLanguageChanged;

        static readonly Dictionary<string, Dictionary<string, string>> tables = new();
        static string currentLang = DefaultLanguage;
        static bool initialized;

        public static string CurrentLanguage => currentLang;
        public static bool IsLoaded(string code) => tables.ContainsKey(code);

        [Serializable] class LocaleFile { public LocaleEntry[] entries; }
        [Serializable] class LocaleEntry { public string key; public string value; }

        public static void Initialize(string language)
        {
            if (!initialized) LoadAll();
            SetLanguage(language);
        }

        public static void SetLanguage(string language)
        {
            if (string.IsNullOrEmpty(language) || !tables.ContainsKey(language))
                language = tables.ContainsKey(FallbackLanguage) ? FallbackLanguage : currentLang;
            if (currentLang == language && initialized) return;
            currentLang = language;
            OnLanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (!initialized) LoadAll();
            if (tables.TryGetValue(currentLang, out var table) && table.TryGetValue(key, out var v)) return v;
            if (tables.TryGetValue(FallbackLanguage, out var fb) && fb.TryGetValue(key, out var fv)) return fv;
            return key; // visible miss — easier to spot untranslated strings in playtests
        }

        public static string Format(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch (FormatException) { return template; }
        }

        static void LoadAll()
        {
            initialized = true;
            tables.Clear();
            var assets = Resources.LoadAll<TextAsset>("Locale");
            for (int i = 0; i < assets.Length; i++)
            {
                var asset = assets[i];
                string code = asset.name.StartsWith("Locale_") ? asset.name.Substring(7) : asset.name;
                try
                {
                    var parsed = JsonUtility.FromJson<LocaleFile>(asset.text);
                    if (parsed == null || parsed.entries == null) continue;
                    var table = new Dictionary<string, string>(parsed.entries.Length);
                    for (int j = 0; j < parsed.entries.Length; j++)
                    {
                        var e = parsed.entries[j];
                        if (!string.IsNullOrEmpty(e.key)) table[e.key] = e.value ?? string.Empty;
                    }
                    tables[code] = table;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[MergEraLocale] Failed to parse {asset.name}: {ex.Message}");
                }
            }
        }

        /// Device language → supported code mapping. Used at first launch before the player
        /// has picked a language in Settings.
        public static string DetectDeviceLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.French: return "fr";
                default: return "en";
            }
        }
    }
}
