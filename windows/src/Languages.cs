using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrainKeyboard
{
    internal sealed class LanguageOption
    {
        internal readonly string Code;
        internal readonly string EnglishName;
        internal readonly string NativeName;
        internal readonly bool Experimental;
        internal readonly bool Pinned;

        internal LanguageOption(string code, string englishName, string nativeName, bool experimental, bool pinned)
        {
            Code = code;
            EnglishName = englishName;
            NativeName = nativeName;
            Experimental = experimental;
            Pinned = pinned;
        }

        internal string ShortLabel
        {
            get
            {
                if (Code == "my") return "မြန်မာ";
                if (Code == "mnw") return "မွန် (Mon)";
                if (Code == "shn") return "ရှမ်း (Shan)";
                if (Code == "ksw") return "ကရင် (Karen)";
                if (Code == "kac") return "ကချင် (Kachin)";
                return EnglishName;
            }
        }

        internal string ListLabel
        {
            get
            {
                string label = string.IsNullOrEmpty(NativeName) || string.Equals(NativeName, EnglishName, StringComparison.OrdinalIgnoreCase)
                    ? EnglishName
                    : EnglishName + " — " + NativeName;
                if (Experimental) label += " (AI)";
                return label;
            }
        }

        internal bool Matches(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return true;
            string q = query.Trim();
            return EnglishName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || NativeName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || Code.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || ShortLabel.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    // Complete 114-language catalog matching Android SupportedLanguages (110 Gemini text languages + 4 experimental Myanmar ethnic languages).
    internal static class LanguageCatalog
    {
        internal static readonly string[] Tones = { "AI Prompt", "Natural", "Formal", "Casual" };
        internal static readonly LanguageOption[] All;

        static readonly HashSet<string> ExperimentalCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "mnw", "shn", "ksw", "kac" };

        static readonly string[] PinnedOrder =
        { "my", "en", "th", "zh-Hans", "zh-Hant", "ja", "ko", "mnw", "shn", "ksw", "kac", "vi", "ms", "id", "hi", "fr", "de", "es", "ru", "ar" };

        static readonly string[][] RawEntries = new[]
        {
            new[] { "af", "Afrikaans" },
            new[] { "sq", "Albanian" },
            new[] { "am", "Amharic" },
            new[] { "ar", "Arabic" },
            new[] { "hy", "Armenian" },
            new[] { "as", "Assamese" },
            new[] { "az", "Azerbaijani" },
            new[] { "eu", "Basque" },
            new[] { "be", "Belarusian" },
            new[] { "bn", "Bengali" },
            new[] { "bs", "Bosnian" },
            new[] { "bg", "Bulgarian" },
            new[] { "ca", "Catalan" },
            new[] { "ceb", "Cebuano" },
            new[] { "zh-Hans", "Chinese (Simplified)" },
            new[] { "zh-Hant", "Chinese (Traditional)" },
            new[] { "co", "Corsican" },
            new[] { "hr", "Croatian" },
            new[] { "cs", "Czech" },
            new[] { "da", "Danish" },
            new[] { "dv", "Dhivehi" },
            new[] { "nl", "Dutch" },
            new[] { "en", "English" },
            new[] { "eo", "Esperanto" },
            new[] { "et", "Estonian" },
            new[] { "fil", "Filipino (Tagalog)" },
            new[] { "fi", "Finnish" },
            new[] { "fr", "French" },
            new[] { "fy", "Frisian" },
            new[] { "gl", "Galician" },
            new[] { "ka", "Georgian" },
            new[] { "de", "German" },
            new[] { "el", "Greek" },
            new[] { "gu", "Gujarati" },
            new[] { "ht", "Haitian Creole" },
            new[] { "ha", "Hausa" },
            new[] { "haw", "Hawaiian" },
            new[] { "he", "Hebrew" },
            new[] { "hi", "Hindi" },
            new[] { "hmn", "Hmong" },
            new[] { "hu", "Hungarian" },
            new[] { "is", "Icelandic" },
            new[] { "ig", "Igbo" },
            new[] { "id", "Indonesian" },
            new[] { "ga", "Irish" },
            new[] { "it", "Italian" },
            new[] { "ja", "Japanese" },
            new[] { "jv", "Javanese" },
            new[] { "kn", "Kannada" },
            new[] { "kk", "Kazakh" },
            new[] { "km", "Khmer" },
            new[] { "ko", "Korean" },
            new[] { "kri", "Krio" },
            new[] { "ku", "Kurdish" },
            new[] { "ky", "Kyrgyz" },
            new[] { "lo", "Lao" },
            new[] { "la", "Latin" },
            new[] { "lv", "Latvian" },
            new[] { "lt", "Lithuanian" },
            new[] { "lb", "Luxembourgish" },
            new[] { "mk", "Macedonian" },
            new[] { "mg", "Malagasy" },
            new[] { "ms", "Malay" },
            new[] { "ml", "Malayalam" },
            new[] { "mt", "Maltese" },
            new[] { "mi", "Maori" },
            new[] { "mr", "Marathi" },
            new[] { "mni-Mtei", "Meiteilon (Manipuri)" },
            new[] { "mn", "Mongolian" },
            new[] { "my", "Myanmar (Burmese)" },
            new[] { "mnw", "Mon" },
            new[] { "shn", "Shan" },
            new[] { "ksw", "S'gaw Karen" },
            new[] { "kac", "Kachin (Jinghpaw)" },
            new[] { "ne", "Nepali" },
            new[] { "no", "Norwegian" },
            new[] { "ny", "Nyanja (Chichewa)" },
            new[] { "or", "Odia (Oriya)" },
            new[] { "ps", "Pashto" },
            new[] { "fa", "Persian" },
            new[] { "pl", "Polish" },
            new[] { "pt", "Portuguese" },
            new[] { "pa", "Punjabi" },
            new[] { "ro", "Romanian" },
            new[] { "ru", "Russian" },
            new[] { "sm", "Samoan" },
            new[] { "gd", "Scots Gaelic" },
            new[] { "sr", "Serbian" },
            new[] { "st", "Sesotho" },
            new[] { "sn", "Shona" },
            new[] { "sd", "Sindhi" },
            new[] { "si", "Sinhala (Sinhalese)" },
            new[] { "sk", "Slovak" },
            new[] { "sl", "Slovenian" },
            new[] { "so", "Somali" },
            new[] { "es", "Spanish" },
            new[] { "su", "Sundanese" },
            new[] { "sw", "Swahili" },
            new[] { "sv", "Swedish" },
            new[] { "tg", "Tajik" },
            new[] { "ta", "Tamil" },
            new[] { "te", "Telugu" },
            new[] { "th", "Thai" },
            new[] { "tr", "Turkish" },
            new[] { "uk", "Ukrainian" },
            new[] { "ur", "Urdu" },
            new[] { "ug", "Uyghur" },
            new[] { "uz", "Uzbek" },
            new[] { "vi", "Vietnamese" },
            new[] { "cy", "Welsh" },
            new[] { "xh", "Xhosa" },
            new[] { "yi", "Yiddish" },
            new[] { "yo", "Yoruba" },
            new[] { "zu", "Zulu" }
        };

        static LanguageCatalog()
        {
            var pinnedSet = new HashSet<string>(PinnedOrder, StringComparer.OrdinalIgnoreCase);
            var byCode = new Dictionary<string, LanguageOption>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in RawEntries)
            {
                string code = pair[0], eng = pair[1];
                byCode[code] = new LanguageOption(code, eng, ResolveNativeName(code, eng), ExperimentalCodes.Contains(code), pinnedSet.Contains(code));
            }
            var ordered = new List<LanguageOption>(RawEntries.Length);
            foreach (string code in PinnedOrder)
                if (byCode.ContainsKey(code)) ordered.Add(byCode[code]);
            foreach (var pair in RawEntries)
                if (!pinnedSet.Contains(pair[0])) ordered.Add(byCode[pair[0]]);
            All = ordered.ToArray();
        }

        static string ResolveNativeName(string code, string fallback)
        {
            if (code == "my") return "မြန်မာ";
            if (code == "mnw") return "ဘာသာမန် (မွန်)";
            if (code == "shn") return "လိၵ်ႈတႆး (ရှမ်း)";
            if (code == "ksw") return "စကောကရင်";
            if (code == "kac") return "Jinghpaw (ကချင်)";
            if (code == "zh-Hans") return "简体中文";
            if (code == "zh-Hant") return "繁體中文";
            try
            {
                var culture = CultureInfo.GetCultureInfo(code);
                if (!string.IsNullOrWhiteSpace(culture.NativeName)) return culture.NativeName;
            }
            catch { }
            return fallback;
        }

        internal static bool IsExperimental(string code) { return !string.IsNullOrEmpty(code) && ExperimentalCodes.Contains(code); }

        internal static LanguageOption Find(string code)
        {
            if (!string.IsNullOrWhiteSpace(code))
                for (int i = 0; i < All.Length; i++)
                    if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase)) return All[i];
            return Find("en") ?? All[0];
        }

        internal static List<LanguageOption> Search(string query)
        {
            var list = new List<LanguageOption>();
            for (int i = 0; i < All.Length; i++)
                if (All[i].Matches(query)) list.Add(All[i]);
            return list;
        }
    }
}
