using System;
using System.Drawing;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Timer = System.Windows.Forms.Timer;
using System.Windows.Forms;

namespace BrainKeyboard
{
    internal static class Tests
    {
        static int count;
        static void Check(bool condition, string name) { if (!condition) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
        [STAThread] static int Main()
        {
            try {
                Check(LanguageCatalog.All.Length == 114, "full 114-language catalog loaded");
                Check(LanguageCatalog.Tones[0] == "AI Prompt" && new Settings().Tone == "AI Prompt", "AI Prompt is the default tone");
                string aiPromptInst = Translator.BuildInstruction("English", "en", "ai prompt");
                Check(aiPromptInst.Contains("imperative AI prompt") && aiPromptInst.Contains("Do NOT execute"), "AI Prompt builds dedicated non-executing prompt instruction");
                Check(LanguageCatalog.Find("my").Code == "my" && LanguageCatalog.Find("ja").EnglishName == "Japanese" && LanguageCatalog.Find("fr").EnglishName == "French" && LanguageCatalog.Find("unknown").Code == "en", "language catalog lookup across all languages");
                Check(LanguageCatalog.Search("japan").Count >= 1 && LanguageCatalog.Search("မြန်မာ").Count >= 1 && LanguageCatalog.Search("shn").Count >= 1, "language catalog search by English, native name, and code");
                Check(LanguageCatalog.IsExperimental("mnw") && LanguageCatalog.IsExperimental("shn") && LanguageCatalog.IsExperimental("ksw") && LanguageCatalog.IsExperimental("kac") && !LanguageCatalog.IsExperimental("ja"), "experimental Myanmar ethnic language detection");
                Check(Marshal.SizeOf(typeof(Native.Input)) == (IntPtr.Size == 8 ? 40 : 28), "Win32 INPUT ABI size");
                var vkV = Native.VirtualKey(Keys.V, false);
                Check(vkV.data.keyboard.vk == (ushort)Keys.V && vkV.data.keyboard.scan != 0, "VirtualKey includes hardware scancode");
                Check(Native.IsIgnoredShellClass("Shell_TrayWnd") && !Native.IsIgnoredShellClass("Notepad"), "shell/taskbar windows excluded from insert targets");
                var packets = Native.UnicodeInputs("ဏ္ဍ😀");
                Check(packets.Length == 10 && packets[0].data.keyboard.flags == 4 && packets[1].data.keyboard.flags == 6, "UTF-16 down/up including surrogate pair");
                string encrypted = Settings.Protect("test-key-only");
                Check(encrypted != "test-key-only" && Settings.Reveal(encrypted) == "test-key-only", "DPAPI current-user encryption");
                Check(Theme.AvailableFonts().Length >= 1, "installed fonts discovered");
                using (var customFont = Theme.EditorFont("Segoe UI", 15, true))
                    Check(Math.Abs(customFont.Size - 15f) < 0.5f && customFont.Bold, "custom editor font size and bold style apply");
                Theme.ApplyMode("Light"); Check(!Theme.Current.Dark, "Light theme applies");
                Theme.ApplyMode("Dark"); Check(Theme.Current.Dark, "Dark theme applies");
                Theme.ApplyMode("System");
                var translator = new Translator();
                Check(translator.Parse("[{\"translations\":[{\"text\":\"မင်္ဂလာပါ\"}]}]", true) == "မင်္ဂလာပါ", "Azure parsing");
                Check(translator.Parse("{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"hidden\",\"thought\":true},{\"text\":\"Hello\"},{\"text\":\" world\"}]}}]}", false) == "Hello world", "Gemini parts and thought filtering");
                bool failed = false;
                try { translator.Parse("{\"candidates\":[{\"finishReason\":\"MAX_TOKENS\",\"content\":{\"parts\":[{\"text\":\"partial\"}]}}]}", false); } catch (InvalidOperationException) { failed = true; }
                Check(failed, "reject truncated translation");
                failed = false;
                try { translator.Parse("{}", false); } catch (InvalidOperationException) { failed = true; }
                Check(failed, "blocked or malformed response handled");
                failed = false;
                try { translator.Translate("hello", "Burmese", "my", "natural", new Settings(), CancellationToken.None).GetAwaiter().GetResult(); } catch (InvalidOperationException) { failed = true; }
                Check(failed, "network opt-in required before request");
                TestRequests();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                CapturePanels();
                TestDesktopInsert();
                Console.WriteLine("PASS: " + count + " checks"); return 0;
            } catch (Exception error) { Console.Error.WriteLine("FAIL: " + error); return 1; }
        }
        sealed class TestHandler : HttpMessageHandler
        {
            internal string Url, Body, Key, Region;
            internal System.Collections.Generic.List<string> KeysTried = new System.Collections.Generic.List<string>();
            internal Func<string, HttpStatusCode> StatusForKey;
            internal HttpStatusCode Status = HttpStatusCode.OK;
            internal bool Azure;
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Url = request.RequestUri.ToString(); Body = await request.Content.ReadAsStringAsync();
                Key = string.Join("", request.Headers.GetValues(Azure ? "Ocp-Apim-Subscription-Key" : "x-goog-api-key"));
                KeysTried.Add(Key);
                if (Azure && request.Headers.Contains("Ocp-Apim-Subscription-Region")) Region = string.Join("", request.Headers.GetValues("Ocp-Apim-Subscription-Region"));
                HttpStatusCode code = StatusForKey != null ? StatusForKey(Key) : Status;
                string body = Azure ? "[{\"translations\":[{\"text\":\"Hello\"}]}]" : "{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"Hello\"}]}}]}";
                return new HttpResponseMessage(code) { Content = new StringContent(body) };
            }
        }
        static void TestRequests()
        {
            var settings = new Settings { NetworkEnabled = true, ThemeMode = "Dark", AlwaysOnTop = true, TargetCode = "my", SwapTargetCode = "en", Tone = "Formal", FontFamily = "Segoe UI", FontSize = 14, FontBold = true, AzureSecret = Settings.Protect("fake-azure-key"), AzureRegion = "southeastasia" };
            settings.SetGeminiKeys(new[] { "fake-key-1", "fake-key-2", "fake-key-1", "fake-key-3" });
            string serialized = new JavaScriptSerializer().Serialize(settings);
            var roundTrip = new JavaScriptSerializer().Deserialize<Settings>(serialized);
            string[] revealedKeys = roundTrip.RevealGeminiKeys();
            Check(!serialized.Contains("fake-key-") && revealedKeys.Length == 3 && revealedKeys[0] == "fake-key-1" && revealedKeys[2] == "fake-key-3" && roundTrip.ThemeMode == "Dark" && roundTrip.AlwaysOnTop && roundTrip.TargetCode == "my" && roundTrip.Tone == "Formal" && roundTrip.FontFamily == "Segoe UI" && roundTrip.FontSize == 14 && roundTrip.FontBold, "multi-key and font settings serialize cleanly");
            using (var handler = new TestHandler()) using (var client = new HttpClient(handler)) {
                var translator = new Translator(client);
                Check(translator.Translate("မင်္ဂလာပါ", "English", "en", "natural", settings, CancellationToken.None).GetAwaiter().GetResult() == "Hello", "Gemini request and response");
                Check(handler.Url.EndsWith(":generateContent") && !handler.Url.Contains("fake-key-") && handler.Key == "fake-key-1", "Gemini authentication in header");
                var request = new JavaScriptSerializer().DeserializeObject(handler.Body) as System.Collections.Generic.Dictionary<string, object>;
                Check(request.ContainsKey("system_instruction") && request.ContainsKey("contents") && handler.Body.Contains("မင်္ဂလာပါ"), "source and translation instruction separated");
                Check(translator.Translate("log ထုတ်ပြီး retry လုပ်ပေး", "English", "en", "ai prompt", settings, CancellationToken.None).GetAwaiter().GetResult() == "Hello", "Gemini AI Prompt tone request");
                Check(handler.Body.Contains("imperative AI prompt") && handler.Body.Contains("Do NOT execute"), "AI Prompt instruction sent in Gemini request");

                // Test automatic one-by-one failover across multiple Gemini keys
                handler.KeysTried.Clear();
                handler.StatusForKey = k => k == "fake-key-1" ? (HttpStatusCode)429 : k == "fake-key-2" ? HttpStatusCode.Forbidden : HttpStatusCode.OK;
                Check(translator.Translate("hello", "Burmese", "my", "ai prompt", settings, CancellationToken.None).GetAwaiter().GetResult() == "Hello", "Gemini fails over one by one across keys until one succeeds");
                Check(handler.KeysTried.Count == 3 && handler.KeysTried[0] == "fake-key-1" && handler.KeysTried[1] == "fake-key-2" && handler.KeysTried[2] == "fake-key-3" && settings.ActiveGeminiKeyIndex == 2, "failover tries keys in order and sticks to working key");

                // Subsequent request starts directly on the working key (Key 3)
                handler.KeysTried.Clear();
                Check(translator.Translate("hello again", "Burmese", "my", "ai prompt", settings, CancellationToken.None).GetAwaiter().GetResult() == "Hello", "next request reuses sticky working Gemini key");
                Check(handler.KeysTried.Count == 1 && handler.KeysTried[0] == "fake-key-3", "sticky key avoids retrying failed keys");
                handler.StatusForKey = null;

                settings.Provider = "Azure"; handler.Azure = true;
                Check(translator.Translate("မင်္ဂလာပါ", "English", "en", "natural", settings, CancellationToken.None).GetAwaiter().GetResult() == "Hello", "Azure request and response");
                Check(handler.Url.Contains("api-version=3.0&to=en") && handler.Key == "fake-azure-key" && handler.Region == "southeastasia", "Azure endpoint and regional authentication");
                handler.Status = (HttpStatusCode)429;
                bool failed = false;
                try { translator.Translate("hello", "Burmese", "my", "natural", settings, CancellationToken.None).GetAwaiter().GetResult(); }
                catch (InvalidOperationException error) { failed = error.Message.Contains("429") && !error.Message.Contains("fake-"); }
                Check(failed, "provider HTTP failures omit credentials");
            }
        }
        static void CapturePanels()
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            using (var translation = new TranslationWindow(new Settings(), true, false))
            using (var picker = new LanguagePickerPopup(LanguageCatalog.Find("en"), null))
            using (var settings = new SettingsWindow(new Settings())) {
                Check(translation.TopMost, "floating translator defaults to Always on Top");
                Check(translation.Width <= 420 && translation.Height <= 345, "floating translator has compact desktop size");
                string inserted = null;
                translation.InsertRequested += text => inserted = text;
                translation.SetResultForTest("မင်္ဂလာပါ");
                translation.SetSourceForTest("Hello world");
                Check(translation.GetResultForTest() == "မင်္ဂလာပါ", "typing in source preserves existing translation");
                translation.RecordHistoryForTest("Hello", "မင်္ဂလာပါ", "my");
                translation.RecordHistoryForTest("Thank you", "ကျေးဇူးတင်ပါတယ်", "my");
                translation.StepHistoryForTest(-1);
                Check(translation.GetResultForTest() == "မင်္ဂလာပါ", "session history recalls previous translation");
                translation.StepHistoryForTest(1);
                Check(translation.GetResultForTest() == "ကျေးဇူးတင်ပါတယ်", "session history steps forward cleanly");
                translation.SetSourceForTest("Hello");
                translation.SetResultForTest("မင်္ဂလာပါ");
                Check(translation.HandleShortcut(Keys.Enter) && inserted == "မင်္ဂလာပါ" && translation.GetSourceForTest() == "" && translation.GetResultForTest() == "", "Enter inserts, clears text, and returns to original app when translation is ready");
                inserted = null;
                translation.SetResultForTest("မင်္ဂလာပါ");
                translation.SetSourceForTest("Editing more text");
                Check(!translation.HandleShortcut(Keys.Enter) && inserted == null, "Enter still inserts newline while editing source text");
                translation.SetSourceForTest("Hello");
                translation.SetResultForTest("မင်္ဂလာပါ");
                Check(translation.HandleShortcut(Keys.Shift | Keys.Enter) && inserted == "မင်္ဂလာပါ" && translation.GetSourceForTest() == "" && translation.GetResultForTest() == "", "Shift+Enter inserts and clears all text immediately");
                inserted = null;
                translation.SetSourceForTest("Hello");
                translation.SetResultForTest("မင်္ဂလာပါ");
                Check(!translation.HandleShortcut(Keys.Alt | Keys.Enter) && inserted == null, "Alt+Enter is no longer bound to insert");
                Check(translation.HandleShortcut(Keys.Control | Keys.Shift | Keys.Enter) && inserted == "မင်္ဂလာပါ" && translation.GetSourceForTest() == "" && translation.GetResultForTest() == "", "Ctrl+Shift+Enter inserts and clears all text immediately");
                Check(translation.HandleShortcut(Keys.Control | Keys.Oemplus) && Math.Abs(translation.GetEditorFontForTest().Size - 12f) < 0.5f, "Ctrl++ increases editor font size");
                Check(translation.HandleShortcut(Keys.Control | Keys.OemMinus) && Math.Abs(translation.GetEditorFontForTest().Size - 11f) < 0.5f, "Ctrl+- decreases editor font size");
                Check(translation.HandleShortcut(Keys.Control | Keys.D0) && Math.Abs(translation.GetEditorFontForTest().Size - 11f) < 0.5f, "Ctrl+0 resets editor font size");
                translation.SetSourceForTest("");
                translation.SetResultForTest("");
                Form[] windows = { translation, picker, settings };
                string[] names = { "translation", "picker", "settings" };
                for (int i = 0; i < windows.Length; i++) {
                    windows[i].Show(); Application.DoEvents();
                    using (var bitmap = new Bitmap(windows[i].Width, windows[i].Height)) {
                        windows[i].DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                        bitmap.Save(System.IO.Path.Combine(directory, "test-" + names[i] + ".png"));
                    }
                    Check(windows[i].Visible, names[i] + " surface renders"); windows[i].Close();
                }
            }
            using (var darkTrans = new TranslationWindow(new Settings { ThemeMode = "Dark" }, true, false))
            using (var darkSettings = new SettingsWindow(new Settings { ThemeMode = "Dark" })) {
                darkTrans.Show(); Application.DoEvents();
                using (var bitmap = new Bitmap(darkTrans.Width, darkTrans.Height)) {
                    darkTrans.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(System.IO.Path.Combine(directory, "test-translation-dark.png"));
                }
                Check(darkTrans.Visible && Theme.Current.Dark, "dark glass translation surface renders");
                darkTrans.Close();

                darkSettings.Show(); Application.DoEvents();
                using (var bitmap = new Bitmap(darkSettings.Width, darkSettings.Height)) {
                    darkSettings.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(System.IO.Path.Combine(directory, "test-settings-dark.png"));
                }
                Check(darkSettings.Visible && Theme.Current.Dark, "dark glass settings surface renders");
                darkSettings.Close();
            }
            Theme.ApplyMode("System");
        }
        static void TestDesktopInsert()
        {
            string failure = null;
            using (var form = new Form { Text = "Brain Translate input test", Size = new Size(450, 180), StartPosition = FormStartPosition.CenterScreen, TopMost = true })
            using (var box = new TextBox { Multiline = true, Dock = DockStyle.Fill })
            using (var timer = new Timer { Interval = 350 }) {
                form.Controls.Add(box); int stage = 0;
                form.Shown += (s, e) => { form.Activate(); Native.SetForegroundWindow(form.Handle); box.Focus(); timer.Start(); };
                timer.Tick += (s, e) => {
                    try {
                        if (stage == 0) {
                            if (Native.GetForegroundWindow() == IntPtr.Zero) {
                                Console.WriteLine("SKIP live foreground SendInput (desktop session locked/inactive)");
                                timer.Stop(); form.Close(); return;
                            }
                            if (Native.GetForegroundWindow() != form.Handle) { form.Activate(); Native.SetForegroundWindow(form.Handle); box.Focus(); Application.DoEvents(); }
                            Check(Native.GetForegroundWindow() == form.Handle, "test editor foreground");
                            Check(Native.Text("မင်္ဂလာပါ Hello 😀"), "SendInput accepted Unicode batch");
                        } else if (stage == 1) {
                            Check(box.Text == "မင်္ဂလာပါ Hello 😀", "Myanmar and emoji arrived in actual text control");
                            timer.Stop(); form.Close();
                        }
                        stage++;
                    } catch (Exception error) { failure = error.Message; timer.Stop(); form.Close(); }
                };
                Application.Run(form);
            }
            if (failure != null) throw new Exception(failure);
        }
    }
}
