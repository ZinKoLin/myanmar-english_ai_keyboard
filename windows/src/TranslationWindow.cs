using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace BrainKeyboard
{
    // Compact native Windows Always-on-Top Floating Translator with System Tray & Global Hotkeys.
    // Works alongside whatever keyboard layout the user already uses on Windows.
    internal sealed class TranslationWindow : Form
    {
        sealed class HistoryEntry
        {
            internal string Source, Result, TargetCode, Tone;
        }

        readonly Settings settings;
        readonly bool smoke;
        readonly bool hostMode;
        readonly PlaceholderTextBox source = new PlaceholderTextBox(), result = new PlaceholderTextBox();
        readonly Label status = new Label(), metaLabel = new Label(), titleLabel = new Label();
        readonly FluentButton langBtn, toneBtn, pinBtn, translateBtn, insertBtn, copyBtn, clearBtn, swapBtn, settingsBtn, prevBtn, nextBtn, minBtn, closeBtn;
        readonly ContextMenuStrip toneMenu;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip trayMenu;
        readonly ToolStripMenuItem menuTopMost;
        readonly Timer foregroundTracker = new Timer { Interval = 100 };
        readonly System.Collections.Generic.List<HistoryEntry> history = new System.Collections.Generic.List<HistoryEntry>();
        int historyIndex = -1;
        bool restoringHistory;
        string currentTone;
        LanguageOption currentTarget;
        LanguagePickerPopup languagePicker;
        Font ownedEditorFont;
        CancellationTokenSource pending;
        IntPtr lastExternalWindow;
        bool translationReadyForEnter;
        bool inserting;
        bool exiting;
        internal event Action<string> InsertRequested;

        internal TranslationWindow(Settings settings, bool smoke = false, bool hostMode = false)
        {
            this.settings = settings;
            this.smoke = smoke;
            this.hostMode = hostMode;
            Theme.ApplyMode(settings.ThemeMode);
            currentTarget = LanguageCatalog.Find(settings.TargetCode);
            currentTone = Array.IndexOf(LanguageCatalog.Tones, settings.Tone) >= 0 ? settings.Tone : LanguageCatalog.Tones[0];

            Text = "Brain Translate";
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(412, 344);
            MinimumSize = new Size(364, 280);
            TopMost = settings.AlwaysOnTop;
            Opacity = 0.94;
            KeyPreview = true;
            Theme.StyleForm(this, true);
            PositionFloating();

            var p = Theme.Current;
            var root = new GlassLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 10), ColumnCount = 1, RowCount = 6 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));   // Frameless glass drag titlebar
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));   // Compact top toolbar
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));    // Source box
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));   // Action strip
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));    // Result box
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));   // Bottom bar

            // 0. Frameless Frosted Glass Titlebar (draggable)
            var titleBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 4), BackColor = Color.Transparent };
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var iconBox = new PictureBox { Size = new Size(16, 16), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent, Margin = new Padding(1, 4, 4, 0), Image = Theme.AppIcon.ToBitmap() };
            titleLabel.Text = "Brain Translate";
            titleLabel.Dock = DockStyle.Fill;
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Font = Theme.UiFont(9f, FontStyle.Bold);
            titleLabel.ForeColor = p.TextPrimary;
            titleLabel.BackColor = Color.Transparent;

            var winControls = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
            minBtn = CompactButton("", () => { if (hostMode) Hide(); else WindowState = FormWindowState.Minimized; }, 26, 22, false);
            minBtn.IconKind = GlassIcon.Minimize;
            minBtn.Margin = new Padding(0, 1, 4, 0);
            closeBtn = CompactButton("", () => { if (hostMode) Hide(); else Close(); }, 26, 22, false);
            closeBtn.IconKind = GlassIcon.Close;
            closeBtn.Margin = new Padding(0, 1, 0, 0);
            winControls.Controls.AddRange(new Control[] { minBtn, closeBtn });

            MouseEventHandler startDrag = (s, e) => { if (e.Button == MouseButtons.Left) BeginWindowDrag(); };
            titleBar.MouseDown += startDrag;
            titleLabel.MouseDown += startDrag;
            iconBox.MouseDown += startDrag;

            titleBar.Controls.Add(iconBox, 0, 0);
            titleBar.Controls.Add(titleLabel, 1, 0);
            titleBar.Controls.Add(winControls, 2, 0);
            root.Controls.Add(titleBar, 0, 0);

            // 1. Compact Top Toolbar (100% unified glass pills with vector icons)
            var topBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 4), BackColor = Color.Transparent };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var leftTools = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty, BackColor = Color.Transparent };
            langBtn = CompactButton(currentTarget.ShortLabel, OpenLanguagePicker, 114, 28, false);
            langBtn.ShowDropdownArrow = true;
            langBtn.Margin = new Padding(0, 1, 4, 0);

            swapBtn = CompactButton("", SwapTargetLanguage, 30, 28, false);
            swapBtn.IconKind = GlassIcon.Swap;
            swapBtn.Margin = new Padding(0, 1, 6, 0);

            toneMenu = Theme.CreateContextMenu();
            foreach (string t in LanguageCatalog.Tones)
            {
                string choice = t;
                toneMenu.Items.Add(new ToolStripMenuItem(choice, null, (s, e) => SelectTone(choice)) { Checked = string.Equals(choice, currentTone, StringComparison.OrdinalIgnoreCase) });
            }
            toneBtn = CompactButton(currentTone, () => toneMenu.Show(toneBtn, new Point(0, toneBtn.Height + 3)), 104, 28, false);
            toneBtn.Font = Theme.UiFont(8.8f);
            toneBtn.ShowDropdownArrow = true;
            toneBtn.Margin = new Padding(0, 1, 0, 0);
            leftTools.Controls.AddRange(new Control[] { langBtn, swapBtn, toneBtn });

            var rightTools = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
            pinBtn = CompactButton("Pin", TogglePin, 42, 28, settings.AlwaysOnTop);
            pinBtn.Font = Theme.UiFont(8.5f, settings.AlwaysOnTop ? FontStyle.Bold : FontStyle.Regular);
            pinBtn.Margin = new Padding(4, 1, 4, 0);

            settingsBtn = CompactButton("", OpenSettingsDialog, 30, 28, false);
            settingsBtn.IconKind = GlassIcon.Gear;
            settingsBtn.Margin = new Padding(0, 1, 0, 0);
            rightTools.Controls.AddRange(new Control[] { pinBtn, settingsBtn });

            topBar.Controls.Add(leftTools, 0, 0);
            topBar.Controls.Add(rightTools, 1, 0);
            root.Controls.Add(topBar, 0, 1);

            // 2. Source Editor (clean placeholder + auto-hide scrollbar when short)
            foreach (var box in new[] { source, result })
            {
                box.Multiline = true;
                box.AcceptsReturn = true;
                box.ScrollBars = ScrollBars.None;
            }
            source.Placeholder = "မူရင်းစာ ရိုက်ထည့်ပါ…  (Ctrl+Enter ဘာသာပြန်)";
            result.Placeholder = "ဘာသာပြန်အဖြေ ဤနေရာတွင် ပေါ်လာမည်  (Enter / Shift+Enter ထည့်ရန်)";
            ApplyEditorFont();
            source.AccessibleName = "မူရင်းစာ";
            result.AccessibleName = "ဘာသာပြန်အဖြေ";

            var sourceWrap = Theme.WrapInput(source, true);
            sourceWrap.Padding = new Padding(10, 7, 10, 7);
            sourceWrap.Dock = DockStyle.Fill;
            sourceWrap.Margin = Padding.Empty;
            root.Controls.Add(sourceWrap, 0, 2);

            // 3. Compact Action Strip
            var midBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 4, 0, 4), BackColor = Color.Transparent };
            midBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            midBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            metaLabel.Dock = DockStyle.Fill;
            metaLabel.TextAlign = ContentAlignment.MiddleLeft;
            metaLabel.ForeColor = p.TextMuted;
            metaLabel.Font = Theme.MyanmarFont(8.2f);
            metaLabel.AutoEllipsis = true;
            metaLabel.BackColor = Color.Transparent;
            metaLabel.Click += (s, e) => CycleGeminiKey();

            var midActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
            prevBtn = CompactButton("", () => NavigateHistory(-1), 26, 28, false);
            prevBtn.IconKind = GlassIcon.Prev;
            prevBtn.Margin = new Padding(0, 1, 3, 0);
            prevBtn.Enabled = false;

            nextBtn = CompactButton("", () => NavigateHistory(1), 26, 28, false);
            nextBtn.IconKind = GlassIcon.Next;
            nextBtn.Margin = new Padding(0, 1, 5, 0);
            nextBtn.Enabled = false;

            clearBtn = CompactButton("ရှင်း", ClearAll, 48, 28, false);
            clearBtn.Margin = new Padding(0, 1, 5, 0);

            translateBtn = CompactButton("ဘာသာပြန်", OnTranslateOrStopClick, 92, 28, true);
            translateBtn.Margin = new Padding(0, 1, 0, 0);
            midActions.Controls.AddRange(new Control[] { prevBtn, nextBtn, clearBtn, translateBtn });

            midBar.Controls.Add(metaLabel, 0, 0);
            midBar.Controls.Add(midActions, 1, 0);
            root.Controls.Add(midBar, 0, 3);

            // 4. Result Editor
            var resultWrap = Theme.WrapInput(result, true);
            resultWrap.Padding = new Padding(10, 7, 10, 7);
            resultWrap.Dock = DockStyle.Fill;
            resultWrap.Margin = Padding.Empty;
            root.Controls.Add(resultWrap, 0, 4);

            // 5. Compact Bottom Bar
            var bottomBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
            bottomBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottomBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.ForeColor = p.TextSecondary;
            status.Font = Theme.MyanmarFont(8.2f);
            status.AutoEllipsis = true;
            status.BackColor = Color.Transparent;

            var bottomActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
            copyBtn = CompactButton("Copy", CopyResult, 54, 28, false);
            copyBtn.Font = Theme.UiFont(8.5f);
            copyBtn.Margin = new Padding(4, 2, 5, 0);

            insertBtn = CompactButton("ထည့်ရန်", RequestInsert, 76, 28, false);
            insertBtn.Margin = new Padding(0, 2, 0, 0);
            bottomActions.Controls.AddRange(new Control[] { copyBtn, insertBtn });

            bottomBar.Controls.Add(status, 0, 0);
            bottomBar.Controls.Add(bottomActions, 1, 0);
            root.Controls.Add(bottomBar, 0, 5);
            Controls.Add(root);

            root.Paint += (s, e) => Theme.DrawWindowGlassRim(e.Graphics, root.ClientRectangle);

            var tip = new ToolTip { InitialDelay = 350 };
            tip.SetToolTip(langBtn, "ဘာသာစကား ၁၁၄ မျိုး ရွေးရန် (Searchable)");
            tip.SetToolTip(swapBtn, "ဘာသာစကား အမြန်လဲရန် (Swap)");
            tip.SetToolTip(pinBtn, "အမြဲအပေါ်ဆုံးမှာ ထားရန် (Always on Top)");
            tip.SetToolTip(settingsBtn, "Settings");
            tip.SetToolTip(prevBtn, "ယခင် ဘာသာပြန်ချက် (Previous)");
            tip.SetToolTip(nextBtn, "နောက် ဘာသာပြန်ချက် (Next)");
            tip.SetToolTip(metaLabel, "Gemini API key များ တစ်ခုချင်းပြောင်းရန် နှိပ်ပါ");
            tip.SetToolTip(translateBtn, "ဘာသာပြန်ရန် (Ctrl+Enter)");
            tip.SetToolTip(insertBtn, "မူလ app ထဲ စာထည့်ရန် (Shift+Enter)");
            tip.SetToolTip(clearBtn, "စာရှင်းရန်");

            // System Tray setup when running as host
            if (hostMode)
            {
                trayMenu = Theme.CreateContextMenu();
                trayMenu.Items.Add("Floating Translator ဖွင့် / ဖျောက် (Ctrl+Alt+T)", null, (s, e) => ToggleFloatingWindow());
                trayMenu.Items.Add("ရွေးထားသောစာ ဘာသာပြန်ရန် (Ctrl+Alt+Q)", null, (s, e) => TranslateSelectionFromForeground());
                trayMenu.Items.Add(new ToolStripSeparator());
                menuTopMost = new ToolStripMenuItem("အမြဲအပေါ်ဆုံးမှာ ထားမည် (Always on Top)", null, (s, e) => TogglePin()) { Checked = settings.AlwaysOnTop };
                trayMenu.Items.Add(menuTopMost);
                trayMenu.Items.Add("Settings…", null, (s, e) => OpenSettingsDialog());
                trayMenu.Items.Add(new ToolStripSeparator());
                trayMenu.Items.Add("ပိတ်ရန် (Exit)", null, (s, e) => { exiting = true; Close(); });

                tray = new NotifyIcon { Icon = Theme.AppIcon, Text = "Brain Translate • Ctrl+Alt+T", ContextMenuStrip = trayMenu, Visible = !smoke };
                tray.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) ToggleFloatingWindow(); };

                foregroundTracker.Tick += (s, e) =>
                {
                    IntPtr fg = Native.GetForegroundWindow();
                    if (Native.IsValidTargetWindow(fg)) lastExternalWindow = fg;
                };
            }

            UpdateMeta();
            SetStatus("Ctrl+Alt+T ဖွင့်/ဖျောက် • Ctrl+Alt+Q ရွေးစာ");

            source.TextChanged += (s, e) =>
            {
                if (restoringHistory) return;
                translationReadyForEnter = false;
                if (pending != null) pending.Cancel();
                // Keep the existing translation visible while editing source text; only Clear or a new translation replaces it.
                UpdateMeta();
            };

            Shown += (s, e) =>
            {
                Native.ApplyWindowChrome(Handle, Theme.Current.Dark, true, Theme.Current.BorderStrong);
                if (smoke)
                {
                    var t = new Timer { Interval = 450 };
                    t.Tick += (a, b) => { t.Dispose(); exiting = true; Close(); };
                    t.Start();
                    return;
                }
                if (hostMode)
                {
                    foregroundTracker.Start();
                    string warn = "";
                    if (!Native.RegisterHotKey(Handle, 1, 0x4003, (uint)Keys.T)) warn += "Ctrl+Alt+T ";
                    if (!Native.RegisterHotKey(Handle, 2, 0x4003, (uint)Keys.Q)) warn += "Ctrl+Alt+Q ";
                    if (warn.Length > 0) SetStatus(warn.Trim() + " shortcut မရပါ");
                }
                source.Focus();
            };

            FormClosing += (s, e) =>
            {
                if (hostMode && !exiting && !smoke && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                    return;
                }
                if (pending != null) pending.Cancel();
            };

            FormClosed += (s, e) =>
            {
                foregroundTracker.Dispose();
                if (hostMode)
                {
                    Native.UnregisterHotKey(Handle, 1);
                    Native.UnregisterHotKey(Handle, 2);
                }
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
                if (trayMenu != null) trayMenu.Dispose();
                if (toneMenu != null) toneMenu.Dispose();
                if (languagePicker != null && !languagePicker.IsDisposed) languagePicker.Dispose();
                if (ownedEditorFont != null) { ownedEditorFont.Dispose(); ownedEditorFont = null; }
                tip.Dispose();
            };
        }

        static FluentButton CompactButton(string text, Action click, int width, int height, bool primary)
        {
            var btn = (FluentButton)Theme.CreateButton(text, click, primary, width);
            btn.AutoSize = false;
            btn.MinimumSize = new Size(width, height);
            btn.Size = new Size(width, height);
            btn.Padding = new Padding(4, 0, 4, 0);
            btn.Font = Theme.MyanmarFont(8.8f, primary ? FontStyle.Bold : FontStyle.Regular);
            return btn;
        }

        void PositionFloating()
        {
            var area = Screen.PrimaryScreen.WorkingArea;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        void BeginWindowDrag()
        {
            Native.ReleaseCapture();
            Native.SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN + HTCAPTION
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084) // WM_NCHITTEST: allow smooth edge/corner resizing on frameless glass window
            {
                Point pt = PointToClient(new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF)));
                const int grip = 6;
                bool left = pt.X < grip, right = pt.X >= Width - grip, top = pt.Y < grip, bottom = pt.Y >= Height - grip;
                if (top && left) { m.Result = (IntPtr)13; return; }
                if (top && right) { m.Result = (IntPtr)14; return; }
                if (bottom && left) { m.Result = (IntPtr)16; return; }
                if (bottom && right) { m.Result = (IntPtr)17; return; }
                if (left) { m.Result = (IntPtr)10; return; }
                if (right) { m.Result = (IntPtr)11; return; }
                if (top) { m.Result = (IntPtr)12; return; }
                if (bottom) { m.Result = (IntPtr)15; return; }
            }
            if (m.Msg == 0x0006) // WM_ACTIVATE: capture exact window deactivated right before us
            {
                int activeState = m.WParam.ToInt32() & 0xFFFF;
                if (activeState != 0 && Native.IsValidTargetWindow(m.LParam))
                    lastExternalWindow = m.LParam;
            }
            else if (hostMode && m.Msg == 0x312) // WM_HOTKEY
            {
                int id = m.WParam.ToInt32();
                if (id == 1) ToggleFloatingWindow();
                else if (id == 2) TranslateSelectionFromForeground();
            }
            base.WndProc(ref m);
        }

        void ToggleFloatingWindow()
        {
            if (Visible && Native.GetForegroundWindow() == Handle)
            {
                Hide();
                return;
            }
            IntPtr fg = Native.GetForegroundWindow();
            if (Native.IsValidTargetWindow(fg)) lastExternalWindow = fg;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Native.ApplyWindowChrome(Handle, Theme.Current.Dark, true, Theme.Current.BorderStrong);
            Activate();
            source.Focus();
            source.SelectionStart = source.TextLength;
            source.SelectionLength = 0;
        }

        async void TranslateSelectionFromForeground()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (Native.IsValidTargetWindow(fg)) lastExternalWindow = fg;
            if (fg == IntPtr.Zero || Native.OwnWindow(fg))
            {
                ToggleFloatingWindow();
                return;
            }

            // Wait for user to release Alt/Ctrl/Shift from Ctrl+Alt+Q before sending clean Ctrl+C.
            for (int waited = 0; waited < 500; waited += 25)
            {
                if (!Native.Down(Keys.Menu) && !Native.Down(Keys.ControlKey) && !Native.Down(Keys.ShiftKey)) break;
                await System.Threading.Tasks.Task.Delay(25);
            }
            if (IsDisposed) return;

            string previousClip = null;
            bool hadText = false;
            try { if (Clipboard.ContainsText()) { previousClip = Clipboard.GetText(); hadText = true; } } catch { }
            try { Clipboard.Clear(); } catch { }

            await Native.SendCtrlComboAsync(Keys.C);
            await System.Threading.Tasks.Task.Delay(120);
            if (IsDisposed) return;

            string selected = "";
            try { if (Clipboard.ContainsText()) selected = Clipboard.GetText(); } catch { }
            if (hadText && previousClip != null) { try { Clipboard.SetText(previousClip); } catch { } }

            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Native.ApplyWindowChrome(Handle, Theme.Current.Dark, true, Theme.Current.BorderStrong);
            Activate();

            if (!string.IsNullOrWhiteSpace(selected))
            {
                source.Text = selected.Trim();
                Translate();
            }
            else
            {
                source.Focus();
                SetStatus("ရွေးထားသောစာ မတွေ့ပါ • တိုက်ရိုက်ရိုက်ထည့်နိုင်ပါသည်");
            }
        }

        void TogglePin()
        {
            settings.AlwaysOnTop = !settings.AlwaysOnTop;
            TopMost = settings.AlwaysOnTop;
            pinBtn.Primary = settings.AlwaysOnTop;
            pinBtn.Font = Theme.UiFont(8.5f, settings.AlwaysOnTop ? FontStyle.Bold : FontStyle.Regular);
            if (menuTopMost != null) menuTopMost.Checked = settings.AlwaysOnTop;
            TrySaveQuiet();
        }

        void OpenLanguagePicker()
        {
            if (languagePicker != null && !languagePicker.IsDisposed)
            {
                languagePicker.Close();
                languagePicker = null;
                return;
            }
            var screenPt = langBtn.PointToScreen(new Point(0, langBtn.Height + 4));
            var area = Screen.FromControl(this).WorkingArea;
            var picker = new LanguagePickerPopup(currentTarget, selected =>
            {
                SelectTargetLanguage(selected);
                source.Focus();
            });
            int x = Math.Max(area.Left + 8, Math.Min(screenPt.X, area.Right - picker.Width - 8));
            int y = screenPt.Y + picker.Height <= area.Bottom - 8 ? screenPt.Y : Math.Max(area.Top + 8, screenPt.Y - langBtn.Height - picker.Height - 8);
            picker.Location = new Point(x, y);
            picker.TopMost = true;
            languagePicker = picker;
            picker.FormClosed += (s, e) => { if (languagePicker == picker) languagePicker = null; };
            picker.Show(this);
            picker.Activate();
        }

        void SelectTone(string nextTone)
        {
            if (string.IsNullOrWhiteSpace(nextTone)) return;
            if (pending != null) pending.Cancel();
            currentTone = nextTone;
            toneBtn.Text = currentTone;
            foreach (ToolStripItem item in toneMenu.Items)
            {
                var mi = item as ToolStripMenuItem;
                if (mi != null) mi.Checked = string.Equals(mi.Text, currentTone, StringComparison.OrdinalIgnoreCase);
            }
            if (!restoringHistory)
            {
                settings.Tone = currentTone;
                TrySaveQuiet();
            }
        }

        void SelectTargetLanguage(LanguageOption next)
        {
            if (next == null) return;
            if (pending != null) pending.Cancel();
            if (!string.Equals(currentTarget.Code, next.Code, StringComparison.OrdinalIgnoreCase))
            {
                settings.SwapTargetCode = currentTarget.Code;
                settings.TargetCode = next.Code;
                currentTarget = next;
                langBtn.Text = currentTarget.ShortLabel;
                TrySaveQuiet();
            }
            UpdateMeta();
        }

        void ClearAll()
        {
            if (pending != null) pending.Cancel();
            source.Clear();
            result.Clear();
            UpdateMeta();
            source.Focus();
        }

        void RecordHistory(string src, string res, string code, string toneName)
        {
            if (string.IsNullOrWhiteSpace(src) || string.IsNullOrWhiteSpace(res)) return;
            if (history.Count > 0)
            {
                var last = history[history.Count - 1];
                if (last.Source == src && last.Result == res && last.TargetCode == code)
                {
                    historyIndex = history.Count - 1;
                    UpdateHistoryButtons();
                    return;
                }
            }
            history.Add(new HistoryEntry { Source = src, Result = res, TargetCode = code, Tone = toneName });
            if (history.Count > 30) history.RemoveAt(0);
            historyIndex = history.Count - 1;
            UpdateHistoryButtons();
        }

        void NavigateHistory(int delta)
        {
            if (history.Count == 0) return;
            int next = Math.Max(0, Math.Min(history.Count - 1, historyIndex + delta));
            historyIndex = next;
            var entry = history[historyIndex];
            restoringHistory = true;
            try
            {
                if (pending != null) pending.Cancel();
                source.Text = entry.Source;
                result.Text = entry.Result;
                var lang = LanguageCatalog.Find(entry.TargetCode);
                if (lang != null)
                {
                    currentTarget = lang;
                    langBtn.Text = currentTarget.ShortLabel;
                }
                if (Array.IndexOf(LanguageCatalog.Tones, entry.Tone) >= 0) SelectTone(entry.Tone);
            }
            finally { restoringHistory = false; }
            UpdateMeta();
            UpdateHistoryButtons();
            SetStatus("မှတ်တမ်း " + (historyIndex + 1) + " / " + history.Count);
        }

        void UpdateHistoryButtons()
        {
            prevBtn.Enabled = history.Count > 0 && historyIndex > 0;
            nextBtn.Enabled = history.Count > 0 && historyIndex < history.Count - 1;
        }

        internal void SetSourceForTest(string text) { source.Text = text; }
        internal string GetSourceForTest() { return source.Text; }
        internal string GetResultForTest() { return result.Text; }
        internal void RecordHistoryForTest(string src, string res, string code) { RecordHistory(src, res, code, "AI Prompt"); }
        internal void StepHistoryForTest(int delta) { NavigateHistory(delta); }

        void SwapTargetLanguage()
        {
            string current = currentTarget.Code;
            string other = string.IsNullOrWhiteSpace(settings.SwapTargetCode) || string.Equals(settings.SwapTargetCode, current, StringComparison.OrdinalIgnoreCase)
                ? (current == "en" ? "my" : "en")
                : settings.SwapTargetCode;
            SelectTargetLanguage(LanguageCatalog.Find(other));
        }

        void CopyResult()
        {
            if (result.Text.Length == 0) return;
            try { Clipboard.SetText(result.Text); SetStatus("ကူးယူပြီးပါပြီ"); }
            catch { SetStatus("Clipboard မအားပါ"); }
        }

        internal void SetResultForTest(string text) { result.Text = text; translationReadyForEnter = !string.IsNullOrEmpty(text); }

        internal bool HandleShortcut(Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Enter)) { Translate(); return true; }
            if (keyData == Keys.Enter && translationReadyForEnter && result.TextLength > 0 && pending == null)
            {
                RequestInsert();
                return true;
            }
            if (keyData == (Keys.Shift | Keys.Enter) || keyData == (Keys.Control | Keys.Shift | Keys.Enter))
            {
                RequestInsert();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Oemplus) || keyData == (Keys.Control | Keys.Add))
            {
                AdjustFontSize(1);
                return true;
            }
            if (keyData == (Keys.Control | Keys.OemMinus) || keyData == (Keys.Control | Keys.Subtract))
            {
                AdjustFontSize(-1);
                return true;
            }
            if (keyData == (Keys.Control | Keys.D0) || keyData == (Keys.Control | Keys.NumPad0))
            {
                SetFontSize(11);
                return true;
            }
            if (keyData == Keys.Escape)
            {
                if (pending != null) pending.Cancel();
                else if (hostMode) Hide();
                else Close();
                return true;
            }
            return false;
        }

        void ApplyEditorFont()
        {
            var nextFont = Theme.EditorFont(settings.FontFamily, settings.FontSize, settings.FontBold);
            if (ownedEditorFont != null && ownedEditorFont.Equals(nextFont))
            {
                nextFont.Dispose();
                return;
            }
            var previous = ownedEditorFont;
            ownedEditorFont = nextFont;
            source.Font = nextFont;
            result.Font = nextFont;
            if (previous != null) previous.Dispose();
        }

        void AdjustFontSize(int delta) { SetFontSize(settings.FontSize + delta); }

        void SetFontSize(int size)
        {
            int clamped = Math.Max(9, Math.Min(24, size));
            settings.FontSize = clamped;
            ApplyEditorFont();
            TrySaveQuiet();
            SetStatus("Font: " + settings.FontFamily + " " + clamped + "pt" + (settings.FontBold ? " Bold" : ""));
        }

        internal Font GetEditorFontForTest() { return source.Font; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (HandleShortcut(keyData)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void ClearInsertedText()
        {
            translationReadyForEnter = false;
            source.Clear();
            result.Clear();
            UpdateMeta();
        }

        async void RequestInsert()
        {
            if (inserting) return;
            if (result.Text.Length == 0)
            {
                SetStatus("ထည့်မည့် ဘာသာပြန်အဖြေ မရှိသေးပါ");
                return;
            }
            if (InsertRequested != null)
            {
                string emitted = result.Text;
                ClearInsertedText();
                InsertRequested(emitted);
                return;
            }

            IntPtr destination = lastExternalWindow;
            if (!Native.IsValidTargetWindow(destination))
                destination = Native.FindExternalWindowBehind(Handle);
            if (!Native.IsValidTargetWindow(destination))
            {
                SetStatus("မူလ app ကို အရင်နှိပ်ပြီး Ctrl+Alt+T ဖွင့်ပါ");
                return;
            }

            inserting = true;
            string payload = result.Text;
            try
            {
                // Wait for physical Enter/Shift/Ctrl/Alt to be released so the target app receives a clean paste and keeps cursor focus.
                for (int waited = 0; waited < 700; waited += 25)
                {
                    bool keysDown = Native.Down(Keys.Return)
                                 || Native.Down(Keys.Menu) || Native.Down(Keys.LMenu) || Native.Down(Keys.RMenu)
                                 || Native.Down(Keys.ControlKey) || Native.Down(Keys.LControlKey) || Native.Down(Keys.RControlKey)
                                 || Native.Down(Keys.ShiftKey) || Native.Down(Keys.LShiftKey) || Native.Down(Keys.RShiftKey);
                    if (!keysDown) break;
                    await System.Threading.Tasks.Task.Delay(25);
                }
                if (IsDisposed) return;

                if (Native.IsIconic(destination)) Native.ShowWindow(destination, Native.SW_RESTORE);
                Native.BringWindowToTop(destination);
                if (!Native.SetForegroundWindow(destination))
                {
                    SetStatus("မူလ app သို့ ပြောင်းမရပါ • Copy သုံးပါ");
                    return;
                }

                await System.Threading.Tasks.Task.Delay(140);
                if (IsDisposed) return;

                IntPtr activeNow = Native.GetForegroundWindow();
                if (activeNow == IntPtr.Zero || Native.OwnWindow(activeNow) || (activeNow != destination && !Native.SameProcess(activeNow, destination)))
                {
                    Activate();
                    SetStatus("မူလ app သို့ focus မရောက်ပါ • Copy သုံးပါ");
                    return;
                }

                // Prefer clean staged Ctrl+V paste (with clipboard restore) so multiline text & modern browser/Electron apps work reliably.
                string previousClip = null;
                bool hadClipText = false;
                bool clipboardReady = false;
                try
                {
                    if (Clipboard.ContainsText()) { previousClip = Clipboard.GetText(); hadClipText = true; }
                    Clipboard.SetText(payload);
                    clipboardReady = true;
                }
                catch { clipboardReady = false; }

                bool inserted = false;
                if (clipboardReady)
                {
                    inserted = await Native.SendCtrlComboAsync(Keys.V);
                    if (inserted)
                    {
                        ClearInsertedText();
                        SetStatus("မူလ app ထဲ ထည့်ပြီးပါပြီ");
                        if (Native.GetForegroundWindow() != destination) Native.SetForegroundWindow(destination);
                        if (hadClipText && previousClip != null)
                        {
                            await System.Threading.Tasks.Task.Delay(450);
                            if (!IsDisposed) { try { Clipboard.SetText(previousClip); } catch { } }
                        }
                        return;
                    }
                    if (hadClipText && previousClip != null) { try { Clipboard.SetText(previousClip); } catch { } }
                }

                if (Native.Text(payload))
                {
                    ClearInsertedText();
                    SetStatus("မူလ app ထဲ ထည့်ပြီးပါပြီ");
                    if (Native.GetForegroundWindow() != destination) Native.SetForegroundWindow(destination);
                }
                else
                {
                    Activate();
                    SetStatus("Admin app ဖြစ်နိုင်၍ တိုက်ရိုက်ထည့်မရပါ • Copy သုံးပါ");
                }
            }
            finally
            {
                inserting = false;
            }
        }

        void OpenSettingsDialog()
        {
            TopMost = false;
            using (var dlg = new SettingsWindow(settings, ApplySettingsChanges))
                dlg.ShowDialog(this);
            TopMost = settings.AlwaysOnTop;
            pinBtn.Primary = settings.AlwaysOnTop;
            if (menuTopMost != null) menuTopMost.Checked = settings.AlwaysOnTop;
            UpdateMeta();
        }

        void ApplySettingsChanges()
        {
            Theme.ApplyMode(settings.ThemeMode);
            Theme.StyleForm(this, true);
            ApplyEditorFont();
            var p = Theme.Current;
            source.BackColor = p.InputBackground; source.ForeColor = p.TextPrimary;
            result.BackColor = p.InputBackground; result.ForeColor = p.TextPrimary;
            Native.ApplyControlTheme(source, p.Dark, false);
            Native.ApplyControlTheme(result, p.Dark, false);
            titleLabel.ForeColor = p.TextPrimary;
            metaLabel.ForeColor = p.TextMuted;
            status.ForeColor = p.TextSecondary;
            toneMenu.BackColor = p.Surface; toneMenu.ForeColor = p.TextPrimary;
            TopMost = settings.AlwaysOnTop;
            pinBtn.Primary = settings.AlwaysOnTop;
            if (menuTopMost != null) menuTopMost.Checked = settings.AlwaysOnTop;
            if (trayMenu != null)
            {
                trayMenu.BackColor = p.Surface;
                trayMenu.ForeColor = p.TextPrimary;
            }
            UpdateMeta();
            Invalidate(true);
        }

        void CycleGeminiKey()
        {
            if (settings.Provider != "Gemini") return;
            int count = settings.GeminiKeyCount();
            if (count <= 1) return;
            settings.ActiveGeminiKeyIndex = (settings.ActiveGeminiKeyIndex + 1) % count;
            TrySaveQuiet();
            UpdateMeta();
            SetStatus("Gemini API Key " + (settings.ActiveGeminiKeyIndex + 1) + " / " + count + " သို့ ပြောင်းပြီးပါပြီ");
        }

        void UpdateMeta()
        {
            int keyCount = settings.GeminiKeyCount();
            bool multiGemini = settings.Provider == "Gemini" && keyCount > 1;
            metaLabel.Cursor = multiGemini ? Cursors.Hand : Cursors.Default;
            string providerText = !settings.NetworkEnabled
                ? "Offline (⚙ မှ ဖွင့်ပါ)"
                : multiGemini
                    ? "Gemini K" + (settings.ActiveGeminiKeyIndex + 1) + "/" + keyCount
                    : settings.Provider;
            string targetName = currentTarget.ShortLabel;
            metaLabel.Text = source.Text.Length > 0
                ? (multiGemini ? "K" + (settings.ActiveGeminiKeyIndex + 1) + "/" + keyCount + " • " : "→ " + targetName + " • ") + source.Text.Length.ToString("N0") + " chars"
                : "→ " + targetName + " • " + providerText;
        }

        void TrySaveQuiet()
        {
            if (smoke || !hostMode) return;
            try { settings.Save(); } catch { }
        }

        internal void SetStatus(string text) { status.Text = text; }

        void OnTranslateOrStopClick()
        {
            if (pending != null) { pending.Cancel(); return; }
            Translate();
        }

        async void Translate()
        {
            if (pending != null) return;
            var cancellation = new CancellationTokenSource();
            pending = cancellation;
            translateBtn.Text = "ရပ်ရန်";
            translateBtn.Primary = false;
            SetStatus("ဘာသာပြန်နေပါသည်…");
            try
            {
                string inputSnapshot = source.Text;
                string codeSnapshot = currentTarget.Code;
                string toneSnapshot = currentTone;
                int beforeKey = settings.ActiveGeminiKeyIndex;
                var translator = new Translator();
                string translated = await translator.Translate(inputSnapshot, currentTarget.EnglishName, codeSnapshot, toneSnapshot.ToLowerInvariant(), settings, cancellation.Token);
                if (!IsDisposed && !cancellation.IsCancellationRequested)
                {
                    result.Text = translated;
                    translationReadyForEnter = true;
                    RecordHistory(inputSnapshot, translated, codeSnapshot, toneSnapshot);
                    if (translator.LastUsedKeyIndex >= 0 && translator.LastUsedKeyIndex != beforeKey) TrySaveQuiet();
                    UpdateMeta();
                    string keyNote = (settings.Provider == "Gemini" && settings.GeminiKeyCount() > 1 && translator.LastUsedKeyIndex >= 0)
                        ? " (Key " + (translator.LastUsedKeyIndex + 1) + ")"
                        : "";
                    SetStatus("ပြီးပါပြီ" + keyNote + " • Enter နှိပ်၍ ထည့်ရန်");
                }
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) SetStatus("ရပ်လိုက်ပါပြီ သို့မဟုတ် အချိန်ကျော်သွားပါသည်");
            }
            catch (Exception error)
            {
                if (!IsDisposed) SetStatus(error is InvalidOperationException ? error.Message : "ချိတ်ဆက်မရပါ • အင်တာနက်စစ်ပါ");
            }
            finally
            {
                pending = null;
                cancellation.Dispose();
                if (!IsDisposed)
                {
                    translateBtn.Text = "ဘာသာပြန်";
                    translateBtn.Primary = true;
                }
            }
        }
    }

    internal sealed class SettingsWindow : Form
    {
        internal SettingsWindow(Settings settings, Action onSaved = null)
        {
            Text = "Brain Translate • Settings";
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(560, 710);
            Opacity = 0.96;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            Theme.StyleForm(this, true);

            var p = Theme.Current;
            var root = new GlassLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 12), ColumnCount = 1, RowCount = 5 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));  // Frameless glass titlebar
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 366)); // Provider & keys card
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 200)); // Appearance & font card
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Shortcut & privacy note
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));  // Footer buttons

            // 0. Frameless Glass Titlebar (matching Floating Translator)
            var titleBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 6), BackColor = Color.Transparent };
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var iconBox = new PictureBox { Size = new Size(16, 16), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent, Margin = new Padding(1, 4, 4, 0), Image = Theme.AppIcon.ToBitmap() };
            var titleLbl = new Label { Text = "Brain Translate • Settings", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = Theme.UiFont(9.2f, FontStyle.Bold), ForeColor = p.TextPrimary, BackColor = Color.Transparent };
            var closeX = new FluentButton(false) { Text = "", IconKind = GlassIcon.Close, AutoSize = false, MinimumSize = new Size(26, 22), Size = new Size(26, 22), Margin = new Padding(0, 1, 0, 0), Cursor = Cursors.Hand };
            closeX.Click += (s, e) => Close();
            MouseEventHandler drag = (s, e) => { if (e.Button == MouseButtons.Left) { Native.ReleaseCapture(); Native.SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero); } };
            titleBar.MouseDown += drag; titleLbl.MouseDown += drag; iconBox.MouseDown += drag;
            titleBar.Controls.Add(iconBox, 0, 0); titleBar.Controls.Add(titleLbl, 1, 0); titleBar.Controls.Add(closeX, 2, 0);
            root.Controls.Add(titleBar, 0, 0);

            // Section 1: Translation Provider Card (4 Gemini API keys + Active key + Azure)
            var providerCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(14, 10, 14, 10) };
            var pg = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 10, BackColor = Color.Transparent };
            pg.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134));
            pg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pg.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            for (int i = 0; i < 8; i++) pg.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            pg.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

            var sec1Title = new Label { Text = "ဘာသာပြန် ချိတ်ဆက်မှု (Gemini Key 1–4 / Azure)", Dock = DockStyle.Fill, Font = Theme.MyanmarFont(9.5f, FontStyle.Bold), ForeColor = p.TextPrimary, BackColor = Color.Transparent };
            pg.Controls.Add(sec1Title, 0, 0); pg.SetColumnSpan(sec1Title, 2);

            var provider = Theme.CreateComboBox(new[] { "Gemini", "Azure" }, settings.Provider == "Azure" ? 1 : 0, 170);
            provider.ItemHeight = 18;
            var providerWrap = Theme.WrapComboBox(provider); providerWrap.Width = 176; providerWrap.Dock = DockStyle.Left;
            var model = new TextBox { Text = settings.GeminiModel, Font = Theme.UiFont(9.2f) };
            var geminiBoxes = new TextBox[Settings.MaxGeminiKeys];
            for (int i = 0; i < geminiBoxes.Length; i++)
                geminiBoxes[i] = new TextBox { UseSystemPasswordChar = true, Font = Theme.UiFont(9.2f) };
            var activeKeyBox = Theme.CreateComboBox(new[] { "Key 1", "Key 2", "Key 3", "Key 4" }, Math.Max(0, Math.Min(Settings.MaxGeminiKeys - 1, settings.ActiveGeminiKeyIndex)), 110);
            activeKeyBox.ItemHeight = 18;
            var activeKeyWrap = Theme.WrapComboBox(activeKeyBox); activeKeyWrap.Width = 118; activeKeyWrap.Dock = DockStyle.Left;
            var azure = new TextBox { UseSystemPasswordChar = true, Font = Theme.UiFont(9.2f) };
            var region = new TextBox { Text = settings.AzureRegion, Font = Theme.UiFont(9.2f) };

            string warning = settings.LoadError;
            try
            {
                string[] existingKeys = settings.RevealGeminiKeys();
                for (int i = 0; i < existingKeys.Length && i < geminiBoxes.Length; i++)
                    geminiBoxes[i].Text = existingKeys[i];
                azure.Text = Settings.Reveal(settings.AzureSecret);
            }
            catch { warning = "API key ဖတ်မရပါ။ ပြန်ထည့်ပြီး သိမ်းပါ။"; }

            AddFieldRow(pg, 1, "Provider", providerWrap, false);
            AddFieldRow(pg, 2, "Gemini model", CompactWrap(model), true);
            for (int i = 0; i < geminiBoxes.Length; i++)
                AddFieldRow(pg, 3 + i, "Gemini API key " + (i + 1), CompactWrap(geminiBoxes[i]), true);
            AddFieldRow(pg, 7, "Active Gemini key", activeKeyWrap, false);
            AddFieldRow(pg, 8, "Azure key / region", BuildAzurePairRow(azure, region), true);

            var network = new CheckBox { Text = "Online ဘာသာပြန်ခွင့်ပေးမည် (Key error ဖြစ်လျှင် နောက် Key သို့ အလိုအလျောက်ပြောင်းမည်)", Checked = settings.NetworkEnabled, Dock = DockStyle.Fill, Font = Theme.MyanmarFont(8.8f), ForeColor = p.TextPrimary, BackColor = Color.Transparent };
            pg.Controls.Add(network, 0, 9); pg.SetColumnSpan(network, 2);
            providerCard.Controls.Add(pg);
            root.Controls.Add(providerCard, 0, 1);

            // Section 2: Floating Window Appearance & Font Customization
            var desktopCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(14, 10, 14, 10) };
            var dg = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, BackColor = Color.Transparent };
            dg.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134));
            dg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            dg.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

            var sec2Title = new Label { Text = "Floating Translator အသွင်အပြင်နှင့် Font", Dock = DockStyle.Fill, Font = Theme.MyanmarFont(9.5f, FontStyle.Bold), ForeColor = p.TextPrimary, BackColor = Color.Transparent };
            dg.Controls.Add(sec2Title, 0, 0); dg.SetColumnSpan(sec2Title, 2);

            string[] themeChoices = { "System", "Light", "Dark" };
            int themeIdx = Array.IndexOf(themeChoices, settings.ThemeMode);
            if (themeIdx < 0) themeIdx = 0;
            var themeBox = Theme.CreateComboBox(new[] { "Windows အတိုင်း (System)", "Light", "Dark" }, themeIdx, 210);
            themeBox.ItemHeight = 18;
            var themeWrap = Theme.WrapComboBox(themeBox); themeWrap.Width = 216; themeWrap.Dock = DockStyle.Left;
            AddFieldRow(dg, 1, "Theme", themeWrap, false);

            // Font family + size + bold row
            string[] fontFamilies = Theme.AvailableFonts();
            int fontIdx = Array.FindIndex(fontFamilies, f => string.Equals(f, settings.FontFamily, StringComparison.OrdinalIgnoreCase));
            if (fontIdx < 0) fontIdx = 0;
            var fontFamilyBox = Theme.CreateComboBox(fontFamilies, fontIdx, 190);
            fontFamilyBox.Font = Theme.UiFont(9f);
            fontFamilyBox.ItemHeight = 18;
            var fontFamilyWrap = Theme.WrapComboBox(fontFamilyBox);
            fontFamilyWrap.Dock = DockStyle.Fill;

            var sizeItems = new string[16];
            for (int i = 0; i < sizeItems.Length; i++) sizeItems[i] = (9 + i) + " pt";
            int sizeIdx = Math.Max(0, Math.Min(sizeItems.Length - 1, settings.FontSize - 9));
            var fontSizeBox = Theme.CreateComboBox(sizeItems, sizeIdx, 74);
            fontSizeBox.Font = Theme.UiFont(9f);
            fontSizeBox.ItemHeight = 18;
            var fontSizeWrap = Theme.WrapComboBox(fontSizeBox);
            fontSizeWrap.Dock = DockStyle.Fill;

            var fontBoldBox = new CheckBox { Text = "Bold", Checked = settings.FontBold, Dock = DockStyle.Fill, Font = Theme.UiFont(9f, FontStyle.Bold), ForeColor = p.TextPrimary, BackColor = Color.Transparent, Margin = new Padding(6, 0, 0, 0) };

            var fontRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 2, 0, 2), BackColor = Color.Transparent };
            fontRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            fontRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            fontRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            fontRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            fontFamilyWrap.Margin = new Padding(0, 0, 6, 0);
            fontSizeWrap.Margin = new Padding(0, 0, 4, 0);
            fontRow.Controls.Add(fontFamilyWrap, 0, 0);
            fontRow.Controls.Add(fontSizeWrap, 1, 0);
            fontRow.Controls.Add(fontBoldBox, 2, 0);
            AddFieldRow(dg, 2, "Font / Size", fontRow, true);

            // Live font preview
            var previewLabel = new Label
            {
                Text = "မင်္ဂလာပါ • Hello AI Prompt 123",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = p.TextPrimary,
                BackColor = p.InputBackground,
                AutoEllipsis = true
            };
            var previewWrap = new BorderedPanel { Dock = DockStyle.Fill, Padding = new Padding(8, 2, 8, 2), Margin = new Padding(0, 3, 0, 3), BackColor = Color.Transparent };
            previewWrap.Controls.Add(previewLabel);
            Font ownedPreviewFont = null;
            Action updatePreview = () =>
            {
                string fam = fontFamilyBox.SelectedItem != null ? fontFamilyBox.SelectedItem.ToString() : "Myanmar Text";
                int sz = 9 + Math.Max(0, fontSizeBox.SelectedIndex);
                var nextFont = Theme.EditorFont(fam, sz, fontBoldBox.Checked);
                if (ownedPreviewFont != null && ownedPreviewFont.Equals(nextFont)) { nextFont.Dispose(); return; }
                var prevFont = ownedPreviewFont;
                ownedPreviewFont = nextFont;
                previewLabel.Font = ownedPreviewFont;
                if (prevFont != null) prevFont.Dispose();
            };
            FormClosed += (s, e) => { if (ownedPreviewFont != null) { ownedPreviewFont.Dispose(); ownedPreviewFont = null; } };
            fontFamilyBox.SelectedIndexChanged += (s, e) => updatePreview();
            fontSizeBox.SelectedIndexChanged += (s, e) => updatePreview();
            fontBoldBox.CheckedChanged += (s, e) => updatePreview();
            updatePreview();
            AddFieldRow(dg, 3, "Preview", previewWrap, true);

            var alwaysOnTop = new CheckBox { Text = "အမြဲအပေါ်ဆုံးမှာ ထားမည် (Always on Top / Pin)", Checked = settings.AlwaysOnTop, Dock = DockStyle.Fill, Font = Theme.MyanmarFont(9f), ForeColor = p.TextPrimary, BackColor = Color.Transparent };
            dg.Controls.Add(alwaysOnTop, 0, 4); dg.SetColumnSpan(alwaysOnTop, 2);
            desktopCard.Controls.Add(dg);
            root.Controls.Add(desktopCard, 0, 2);

            // Privacy & Shortcut Note (clean 2-line layout with no orphan wrapping)
            var note = new Label
            {
                Text = warning ?? "Ctrl+Alt+T ဖွင့်/ဖျောက် • Ctrl+Alt+Q ရွေးစာ • Ctrl+Enter ဘာသာပြန် • Shift+Enter ထည့် • Ctrl+/- Font\nAPI key များကို DPAPI ဖြင့် encrypt လုပ်သိမ်းပါသည်။ Key ၂–၄ ခုထည့်ထားပါက တစ်ခုချင်း ပြောင်းသုံးနိုင်ပါသည်။",
                Dock = DockStyle.Fill,
                ForeColor = warning != null ? p.Accent : p.TextSecondary,
                Font = Theme.MyanmarFont(8.2f),
                BackColor = Color.Transparent
            };
            root.Controls.Add(note, 0, 3);

            // Footer Buttons
            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
            var save = Theme.CreateButton("သိမ်းရန်", () =>
            {
                if (string.IsNullOrWhiteSpace(model.Text)) { note.Text = "Gemini model အမည် ဖြည့်ပါ။"; return; }
                try
                {
                    var next = new Settings
                    {
                        Provider = provider.Text,
                        GeminiModel = model.Text.Trim(),
                        AzureRegion = region.Text.Trim(),
                        AzureSecret = Settings.Protect(azure.Text.Trim()),
                        NetworkEnabled = network.Checked,
                        ThemeMode = themeChoices[Math.Max(0, themeBox.SelectedIndex)],
                        AlwaysOnTop = alwaysOnTop.Checked,
                        TargetCode = settings.TargetCode,
                        SwapTargetCode = settings.SwapTargetCode,
                        Tone = settings.Tone,
                        ActiveGeminiKeyIndex = Math.Max(0, activeKeyBox.SelectedIndex),
                        FontFamily = fontFamilyBox.SelectedItem != null ? fontFamilyBox.SelectedItem.ToString() : "Myanmar Text",
                        FontSize = 9 + Math.Max(0, fontSizeBox.SelectedIndex),
                        FontBold = fontBoldBox.Checked
                    };
                    var plainGemini = new string[geminiBoxes.Length];
                    for (int i = 0; i < geminiBoxes.Length; i++) plainGemini[i] = geminiBoxes[i].Text;
                    next.SetGeminiKeys(plainGemini);
                    next.Save();
                    settings.Provider = next.Provider;
                    settings.GeminiModel = next.GeminiModel;
                    settings.AzureRegion = next.AzureRegion;
                    settings.GeminiSecret = next.GeminiSecret;
                    settings.GeminiSecrets = next.GeminiSecrets;
                    settings.ActiveGeminiKeyIndex = next.ActiveGeminiKeyIndex;
                    settings.AzureSecret = next.AzureSecret;
                    settings.NetworkEnabled = next.NetworkEnabled;
                    settings.ThemeMode = next.ThemeMode;
                    settings.AlwaysOnTop = next.AlwaysOnTop;
                    settings.FontFamily = next.FontFamily;
                    settings.FontSize = next.FontSize;
                    settings.FontBold = next.FontBold;
                    settings.LoadError = null;
                    if (onSaved != null) onSaved();
                    Close();
                }
                catch { note.Text = "Settings သိမ်းမရပါ။ ဖိုင်ရေးခွင့်ကို စစ်ပါ။"; }
            }, true, 104);
            save.Margin = new Padding(0);
            var cancel = Theme.CreateButton("မလုပ်တော့ပါ", Close, false, 100);
            cancel.Margin = new Padding(0, 0, 8, 0);
            footer.Controls.Add(save);
            footer.Controls.Add(cancel);
            root.Controls.Add(footer, 0, 4);
            Controls.Add(root);

            root.Paint += (s, e) => Theme.DrawWindowGlassRim(e.Graphics, root.ClientRectangle);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        static Panel CompactWrap(Control inner)
        {
            var host = Theme.WrapInput(inner, false);
            host.Padding = new Padding(8, 3, 8, 3);
            return host;
        }

        static Control BuildAzurePairRow(TextBox azureKey, TextBox azureRegion)
        {
            var pair = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            pair.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var kWrap = CompactWrap(azureKey); kWrap.Dock = DockStyle.Fill; kWrap.Margin = new Padding(0, 0, 6, 0);
            var rWrap = CompactWrap(azureRegion); rWrap.Dock = DockStyle.Fill; rWrap.Margin = Padding.Empty;
            pair.Controls.Add(kWrap, 0, 0);
            pair.Controls.Add(rWrap, 1, 0);
            return pair;
        }

        static void AddFieldRow(TableLayoutPanel table, int row, string labelText, Control control, bool fill)
        {
            var lbl = new Label { Text = labelText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Current.TextSecondary, Font = Theme.UiFont(9f), BackColor = Color.Transparent };
            if (fill) { control.Dock = DockStyle.Fill; control.Margin = new Padding(0, 3, 0, 3); }
            else control.Margin = new Padding(0, 4, 0, 4);
            table.Controls.Add(lbl, 0, row);
            table.Controls.Add(control, 1, row);
        }
    }

    // Compact native searchable popup for choosing any of the 114 supported languages.
    internal sealed class LanguagePickerPopup : Form
    {
        readonly PlaceholderTextBox searchBox = new PlaceholderTextBox();
        readonly ListBox listBox = new ListBox();
        readonly Label countLabel = new Label();
        readonly Action<LanguageOption> onSelect;
        readonly LanguageOption initial;
        System.Collections.Generic.List<LanguageOption> filtered = new System.Collections.Generic.List<LanguageOption>();
        bool closed;

        internal LanguagePickerPopup(LanguageOption current, Action<LanguageOption> onSelect)
        {
            this.initial = current;
            this.onSelect = onSelect;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(318, 336);
            Opacity = 0.96;
            KeyPreview = true;
            Theme.StyleForm(this, true);

            var p = Theme.Current;
            var root = new GlassLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            searchBox.Font = Theme.MyanmarFont(9.5f);
            searchBox.Placeholder = "ဘာသာစကား ရှာရန်… (e.g. Japanese, th, my)";
            searchBox.AccessibleName = "ဘာသာစကား ရှာရန်";
            var searchWrap = Theme.WrapInput(searchBox, false);
            searchWrap.Dock = DockStyle.Fill;
            searchWrap.Margin = new Padding(0, 0, 0, 4);
            root.Controls.Add(searchWrap, 0, 0);

            countLabel.Dock = DockStyle.Fill;
            countLabel.ForeColor = p.TextMuted;
            countLabel.Font = Theme.UiFont(8f);
            countLabel.TextAlign = ContentAlignment.MiddleLeft;
            countLabel.BackColor = Color.Transparent;
            root.Controls.Add(countLabel, 0, 1);

            listBox.Dock = DockStyle.Fill;
            listBox.BorderStyle = BorderStyle.None;
            listBox.BackColor = p.InputBackground;
            listBox.ForeColor = p.TextPrimary;
            Native.ApplyControlTheme(listBox, p.Dark, false);
            listBox.DrawMode = DrawMode.OwnerDrawFixed;
            listBox.ItemHeight = 28;
            listBox.IntegralHeight = false;
            listBox.Font = Theme.MyanmarFont(9.2f);
            listBox.DrawItem += OnDrawItem;
            listBox.MouseMove += (s, e) =>
            {
                int idx = listBox.IndexFromPoint(e.Location);
                if (idx >= 0 && idx != listBox.SelectedIndex) listBox.SelectedIndex = idx;
            };
            listBox.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && listBox.IndexFromPoint(e.Location) >= 0) CommitSelection();
            };
            var listWrap = new BorderedPanel { Dock = DockStyle.Fill, Padding = new Padding(4, 4, 4, 4), Margin = Padding.Empty };
            listWrap.Controls.Add(listBox);
            root.Controls.Add(listWrap, 0, 2);
            Controls.Add(root);

            searchBox.TextChanged += (s, e) => RefreshList();
            Deactivate += (s, e) => SafeClose();
            Shown += (s, e) =>
            {
                Native.ApplyWindowChrome(Handle, Theme.Current.Dark, true, Theme.Current.BorderStrong);
                searchBox.Focus();
            };
            root.Paint += (s, e) => Theme.DrawWindowGlassRim(e.Graphics, root.ClientRectangle);
            RefreshList();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { SafeClose(); return true; }
            if (keyData == Keys.Enter) { CommitSelection(); return true; }
            if (keyData == Keys.Down)
            {
                if (listBox.Items.Count > 0) listBox.SelectedIndex = Math.Min(listBox.Items.Count - 1, listBox.SelectedIndex + 1);
                return true;
            }
            if (keyData == Keys.Up)
            {
                if (listBox.Items.Count > 0) listBox.SelectedIndex = Math.Max(0, listBox.SelectedIndex - 1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void RefreshList()
        {
            filtered = LanguageCatalog.Search(searchBox.Text);
            listBox.BeginUpdate();
            listBox.Items.Clear();
            int selected = 0;
            for (int i = 0; i < filtered.Count; i++)
            {
                listBox.Items.Add(filtered[i]);
                if (initial != null && string.Equals(filtered[i].Code, initial.Code, StringComparison.OrdinalIgnoreCase))
                    selected = i;
            }
            if (listBox.Items.Count > 0) listBox.SelectedIndex = string.IsNullOrWhiteSpace(searchBox.Text) ? selected : 0;
            listBox.EndUpdate();
            countLabel.Text = string.IsNullOrWhiteSpace(searchBox.Text)
                ? "All " + filtered.Count + " languages (type to search)"
                : filtered.Count + " matching languages";
        }

        void OnDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= filtered.Count) return;
            var item = filtered[e.Index];
            var p = Theme.Current;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool isCurrent = initial != null && string.Equals(item.Code, initial.Code, StringComparison.OrdinalIgnoreCase);

            using (var bg = new SolidBrush(p.InputBackground)) e.Graphics.FillRectangle(bg, e.Bounds);
            if (selected)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Theme.FillRounded(e.Graphics, new RectangleF(e.Bounds.X + 2, e.Bounds.Y + 1, e.Bounds.Width - 4, e.Bounds.Height - 2), 6f, p.AccentSoft, p.Border);
            }
            var textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 68, e.Bounds.Height);
            var codeRect = new Rectangle(e.Bounds.Right - 62, e.Bounds.Y, 56, e.Bounds.Height);
            using (var font = Theme.MyanmarFont(9f, isCurrent ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, item.ListLabel, font, textRect, isCurrent ? p.Accent : p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (var cf = Theme.UiFont(7.8f))
                TextRenderer.DrawText(e.Graphics, item.Code, cf, codeRect, p.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        void CommitSelection()
        {
            if (listBox.SelectedIndex >= 0 && listBox.SelectedIndex < filtered.Count)
            {
                var chosen = filtered[listBox.SelectedIndex];
                SafeClose();
                if (onSelect != null) onSelect(chosen);
            }
        }

        void SafeClose()
        {
            if (closed) return;
            closed = true;
            Close();
        }
    }
}
