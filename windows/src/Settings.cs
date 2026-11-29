using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace BrainKeyboard
{
    internal sealed class Settings
    {
        internal const int MaxGeminiKeys = 4;

        public string Provider { get; set; }
        public string GeminiModel { get; set; }
        public string AzureRegion { get; set; }
        public string GeminiSecret { get; set; }
        public string[] GeminiSecrets { get; set; }
        public int ActiveGeminiKeyIndex { get; set; }
        public string AzureSecret { get; set; }
        public bool NetworkEnabled { get; set; }
        public string ThemeMode { get; set; }
        public bool AlwaysOnTop { get; set; }
        public string TargetCode { get; set; }
        public string SwapTargetCode { get; set; }
        public string Tone { get; set; }
        public string FontFamily { get; set; }
        public int FontSize { get; set; }
        public bool FontBold { get; set; }
        internal string LoadError;
        internal static string FilePath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BrainKeyboard", "settings.json"); } }

        public Settings()
        {
            Provider = "Gemini";
            GeminiModel = "gemini-3.5-flash-lite";
            AzureRegion = "";
            GeminiSecret = "";
            GeminiSecrets = new string[0];
            ActiveGeminiKeyIndex = 0;
            AzureSecret = "";
            ThemeMode = "System";
            AlwaysOnTop = true;
            TargetCode = "en";
            SwapTargetCode = "my";
            Tone = "AI Prompt";
            FontFamily = "Myanmar Text";
            FontSize = 11;
            FontBold = false;
        }

        internal string[] RevealGeminiKeys()
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (GeminiSecrets != null && GeminiSecrets.Length > 0)
            {
                for (int i = 0; i < GeminiSecrets.Length && result.Count < MaxGeminiKeys; i++)
                {
                    if (string.IsNullOrEmpty(GeminiSecrets[i])) continue;
                    string plain = Reveal(GeminiSecrets[i]).Trim();
                    if (!string.IsNullOrEmpty(plain) && seen.Add(plain)) result.Add(plain);
                }
            }
            if (result.Count == 0 && !string.IsNullOrEmpty(GeminiSecret))
            {
                string plain = Reveal(GeminiSecret).Trim();
                if (!string.IsNullOrEmpty(plain)) result.Add(plain);
            }
            return result.ToArray();
        }

        internal int GeminiKeyCount()
        {
            int count = 0;
            if (GeminiSecrets != null && GeminiSecrets.Length > 0)
            {
                for (int i = 0; i < GeminiSecrets.Length && count < MaxGeminiKeys; i++)
                    if (!string.IsNullOrEmpty(GeminiSecrets[i])) count++;
            }
            if (count == 0 && !string.IsNullOrEmpty(GeminiSecret)) count = 1;
            return count;
        }

        internal void SetGeminiKeys(IEnumerable<string> plainKeys)
        {
            var encrypted = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (plainKeys != null)
            {
                foreach (string raw in plainKeys)
                {
                    if (encrypted.Count >= MaxGeminiKeys) break;
                    string trimmed = (raw ?? "").Trim();
                    if (string.IsNullOrEmpty(trimmed) || !seen.Add(trimmed)) continue;
                    encrypted.Add(Protect(trimmed));
                }
            }
            GeminiSecrets = encrypted.ToArray();
            GeminiSecret = encrypted.Count > 0 ? encrypted[0] : "";
            if (ActiveGeminiKeyIndex < 0 || ActiveGeminiKeyIndex >= encrypted.Count) ActiveGeminiKeyIndex = 0;
        }

        internal static Settings Load()
        {
            if (!File.Exists(FilePath)) return new Settings();
            try
            {
                var loaded = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                if (string.IsNullOrWhiteSpace(loaded.ThemeMode)) loaded.ThemeMode = "System";
                if (string.IsNullOrWhiteSpace(loaded.TargetCode)) loaded.TargetCode = "en";
                if (string.IsNullOrWhiteSpace(loaded.SwapTargetCode)) loaded.SwapTargetCode = "my";
                if (string.IsNullOrWhiteSpace(loaded.Tone)) loaded.Tone = "AI Prompt";
                if (string.IsNullOrWhiteSpace(loaded.FontFamily)) loaded.FontFamily = "Myanmar Text";
                if (loaded.FontSize < 9 || loaded.FontSize > 24) loaded.FontSize = 11;
                if (loaded.GeminiSecrets == null) loaded.GeminiSecrets = new string[0];
                int keyCount = loaded.GeminiKeyCount();
                if (loaded.ActiveGeminiKeyIndex < 0 || loaded.ActiveGeminiKeyIndex >= keyCount) loaded.ActiveGeminiKeyIndex = 0;
                return loaded;
            }
            catch { return new Settings { LoadError = "သိမ်းထားသော settings ဖတ်မရပါ။ ပြန်ဖြည့်ပြီး သိမ်းပါ။" }; }
        }
        internal static string Protect(string value)
        { return string.IsNullOrEmpty(value) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser)); }
        internal static string Reveal(string value)
        { return string.IsNullOrEmpty(value) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser)); }
        internal void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this), Encoding.UTF8);
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null); else File.Move(temp, FilePath);
        }
    }
}
