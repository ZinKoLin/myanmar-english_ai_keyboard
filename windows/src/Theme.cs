using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BrainKeyboard
{
    internal enum GlassIcon { None, Gear, Swap, Close, Minimize, Prev, Next, Pin }

    internal sealed class Palette
    {
        internal bool Dark;
        internal Color Canvas, CanvasTop, CanvasBottom, GlowPrimary, GlowSecondary;
        internal Color Surface, SurfaceGlass, SurfaceHover, SurfacePressed, SurfaceSubtle;
        internal Color InputBackground, Border, BorderStrong, SpecularTop;
        internal Color TextPrimary, TextSecondary, TextMuted;
        internal Color Accent, AccentTop, AccentHover, AccentForeground, AccentSoft;
    }

    internal static class Theme
    {
        internal static Palette Current { get; private set; }
        static Icon appIcon;

        static Theme()
        {
            ApplyMode("System");
        }

        internal static Icon AppIcon
        {
            get
            {
                if (appIcon == null)
                {
                    try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
                    if (appIcon == null) appIcon = CreateBadgeIcon("BK", true);
                }
                return appIcon;
            }
        }

        internal static bool SystemUsesDarkTheme()
        {
            try
            {
                object value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                if (value is int) return (int)value == 0;
            }
            catch { }
            return false;
        }

        internal static Color SystemAccent(bool dark)
        {
            try
            {
                object value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null);
                if (value is int)
                {
                    uint abgr = unchecked((uint)(int)value);
                    int r = (int)(abgr & 0xFF);
                    int g = (int)((abgr >> 8) & 0xFF);
                    int b = (int)((abgr >> 16) & 0xFF);
                    Color raw = Color.FromArgb(255, r, g, b);
                    double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
                    if (dark && lum < 0.48) return Blend(raw, Color.White, 0.35f);
                    if (!dark && lum > 0.62) return Blend(raw, Color.Black, 0.28f);
                    return raw;
                }
            }
            catch { }
            return dark ? Color.FromArgb(96, 205, 255) : Color.FromArgb(14, 118, 214);
        }

        internal static Color Blend(Color a, Color b, float amount)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        internal static void ApplyMode(string mode)
        {
            bool dark = string.Equals(mode, "Dark", StringComparison.OrdinalIgnoreCase) ||
                        (!string.Equals(mode, "Light", StringComparison.OrdinalIgnoreCase) && SystemUsesDarkTheme());
            Color accent = SystemAccent(dark);
            double accentLum = (0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B) / 255.0;
            if (dark)
            {
                Current = new Palette
                {
                    Dark = true,
                    Canvas = Color.FromArgb(17, 22, 34),
                    CanvasTop = Color.FromArgb(15, 20, 32),
                    CanvasBottom = Color.FromArgb(23, 30, 45),
                    GlowPrimary = Color.FromArgb(44, accent.R, accent.G, accent.B),
                    GlowSecondary = Color.FromArgb(28, 120, 175, 255),
                    Surface = Color.FromArgb(29, 37, 54),
                    SurfaceGlass = Color.FromArgb(184, 34, 44, 64),
                    SurfaceHover = Color.FromArgb(210, 46, 58, 82),
                    SurfacePressed = Color.FromArgb(196, 26, 34, 50),
                    SurfaceSubtle = Color.FromArgb(155, 24, 32, 47),
                    InputBackground = Color.FromArgb(24, 31, 46),
                    Border = Color.FromArgb(88, 148, 178, 222),
                    BorderStrong = Color.FromArgb(128, 178, 206, 246),
                    SpecularTop = Color.FromArgb(76, 255, 255, 255),
                    TextPrimary = Color.FromArgb(244, 248, 255),
                    TextSecondary = Color.FromArgb(184, 198, 220),
                    TextMuted = Color.FromArgb(132, 149, 176),
                    Accent = accent,
                    AccentTop = Blend(accent, Color.White, 0.22f),
                    AccentHover = Blend(accent, Color.White, 0.12f),
                    AccentForeground = accentLum > 0.55 ? Color.FromArgb(14, 18, 26) : Color.White,
                    AccentSoft = Blend(Color.FromArgb(30, 39, 57), accent, 0.28f)
                };
            }
            else
            {
                Current = new Palette
                {
                    Dark = false,
                    Canvas = Color.FromArgb(234, 241, 250),
                    CanvasTop = Color.FromArgb(229, 238, 249),
                    CanvasBottom = Color.FromArgb(242, 246, 252),
                    GlowPrimary = Color.FromArgb(34, accent.R, accent.G, accent.B),
                    GlowSecondary = Color.FromArgb(42, 155, 205, 255),
                    Surface = Color.FromArgb(247, 250, 254),
                    SurfaceGlass = Color.FromArgb(216, 255, 255, 255),
                    SurfaceHover = Color.FromArgb(242, 255, 255, 255),
                    SurfacePressed = Color.FromArgb(202, 232, 240, 250),
                    SurfaceSubtle = Color.FromArgb(176, 244, 248, 254),
                    InputBackground = Color.FromArgb(250, 252, 255),
                    Border = Color.FromArgb(148, 174, 196, 220),
                    BorderStrong = Color.FromArgb(196, 146, 174, 206),
                    SpecularTop = Color.FromArgb(240, 255, 255, 255),
                    TextPrimary = Color.FromArgb(20, 28, 42),
                    TextSecondary = Color.FromArgb(74, 88, 110),
                    TextMuted = Color.FromArgb(112, 128, 150),
                    Accent = accent,
                    AccentTop = Blend(accent, Color.White, 0.18f),
                    AccentHover = Blend(accent, Color.Black, 0.08f),
                    AccentForeground = accentLum > 0.62 ? Color.FromArgb(18, 24, 34) : Color.White,
                    AccentSoft = Blend(Color.White, accent, 0.15f)
                };
            }
        }

        internal static Font UiFont(float size, FontStyle style = FontStyle.Regular)
        { return new Font("Segoe UI", size, style, GraphicsUnit.Point); }

        internal static Font MyanmarFont(float size, FontStyle style = FontStyle.Regular)
        { return new Font("Myanmar Text", size, style, GraphicsUnit.Point); }

        internal static Font EditorFont(string family, float size, bool bold)
        {
            float clamped = Math.Max(9f, Math.Min(24f, size));
            FontStyle style = bold ? FontStyle.Bold : FontStyle.Regular;
            string name = string.IsNullOrWhiteSpace(family) ? "Myanmar Text" : family.Trim();
            try { return new Font(name, clamped, style, GraphicsUnit.Point); }
            catch
            {
                try { return new Font(name, clamped, FontStyle.Regular, GraphicsUnit.Point); }
                catch { return new Font("Myanmar Text", clamped, FontStyle.Regular, GraphicsUnit.Point); }
            }
        }

        internal static string[] AvailableFonts()
        {
            var preferred = new[] { "Myanmar Text", "Pyidaungsu", "Padauk", "Noto Sans Myanmar", "Segoe UI", "Calibri", "Consolas", "Tahoma", "Arial", "Verdana" };
            var installed = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordered = new System.Collections.Generic.List<string>();
            try
            {
                using (var fc = new InstalledFontCollection())
                {
                    foreach (var fam in fc.Families)
                        if (!string.IsNullOrWhiteSpace(fam.Name)) installed.Add(fam.Name);
                }
            }
            catch { }
            var added = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in preferred)
                if (installed.Contains(name) && added.Add(name)) ordered.Add(name);
            var rest = new System.Collections.Generic.List<string>();
            foreach (string name in installed)
                if (added.Add(name)) rest.Add(name);
            rest.Sort(StringComparer.OrdinalIgnoreCase);
            ordered.AddRange(rest);
            if (ordered.Count == 0) ordered.Add("Myanmar Text");
            return ordered.ToArray();
        }

        internal static void PaintGlassBackdrop(Graphics g, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var p = Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var grad = new LinearGradientBrush(bounds, p.CanvasTop, p.CanvasBottom, LinearGradientMode.ForwardDiagonal))
                g.FillRectangle(grad, bounds);
            PaintRadialMist(g, new RectangleF(-bounds.Width * 0.25f, -bounds.Height * 0.35f, bounds.Width * 0.9f, bounds.Height * 0.9f), p.GlowPrimary);
            PaintRadialMist(g, new RectangleF(bounds.Width * 0.40f, bounds.Height * 0.45f, bounds.Width * 0.85f, bounds.Height * 0.85f), p.GlowSecondary);
        }

        internal static void DrawWindowGlassRim(Graphics g, Rectangle bounds)
        {
            if (bounds.Width <= 4 || bounds.Height <= 4) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = Current;
            using (var inner = RoundedRect(new RectangleF(1.2f, 1.2f, bounds.Width - 2.6f, bounds.Height - 2.6f), 8f))
            using (var spec = new Pen(Color.FromArgb(p.Dark ? 42 : 165, 255, 255, 255), 1f))
                g.DrawPath(spec, inner);
            using (var outer = RoundedRect(new RectangleF(0.5f, 0.5f, bounds.Width - 1.5f, bounds.Height - 1.5f), 8.5f))
            using (var border = new Pen(p.BorderStrong, 1f))
                g.DrawPath(border, outer);
        }

        static void PaintRadialMist(Graphics g, RectangleF area, Color centerColor)
        {
            if (area.Width <= 1 || area.Height <= 1) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(area);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = centerColor;
                    pgb.SurroundColors = new[] { Color.FromArgb(0, centerColor.R, centerColor.G, centerColor.B) };
                    g.FillPath(pgb, path);
                }
            }
        }

        internal static void StyleForm(Form form, bool roundCorners = true)
        {
            var p = Current;
            form.BackColor = p.Canvas;
            form.ForeColor = p.TextPrimary;
            form.Font = UiFont(9.5f);
            form.Icon = AppIcon;
            Color solidBorder = Blend(p.Canvas, p.Accent, p.Dark ? 0.30f : 0.22f);
            if (form.IsHandleCreated)
                Native.ApplyWindowChrome(form.Handle, p.Dark, roundCorners, solidBorder, p.CanvasTop, p.TextPrimary, true);
            form.HandleCreated += (s, e) =>
            {
                var pal = Current;
                Color b = Blend(pal.Canvas, pal.Accent, pal.Dark ? 0.30f : 0.22f);
                Native.ApplyWindowChrome(form.Handle, pal.Dark, roundCorners, b, pal.CanvasTop, pal.TextPrimary, true);
            };
        }

        internal static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0.5f) { path.AddRectangle(bounds); return path; }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static void FillRounded(Graphics g, RectangleF bounds, float radius, Color fill, Color? border = null)
        {
            using (var path = RoundedRect(bounds, radius))
            {
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (border.HasValue)
                    using (var pen = new Pen(border.Value, 1f)) g.DrawPath(pen, path);
            }
        }

        internal static void DrawGlassSurface(Graphics g, RectangleF bounds, float radius, Color topFill, Color bottomFill, Color border, Color specular)
        {
            if (bounds.Width <= 2 || bounds.Height <= 2) return;
            using (var path = RoundedRect(bounds, radius))
            {
                using (var grad = new LinearGradientBrush(bounds, topFill, bottomFill, LinearGradientMode.Vertical))
                    g.FillPath(grad, path);
                using (var pen = new Pen(border, 1f))
                    g.DrawPath(pen, path);
            }
            var inner = new RectangleF(bounds.X + 1.2f, bounds.Y + 1.2f, bounds.Width - 2.4f, Math.Max(4f, bounds.Height * 0.42f));
            using (var clip = RoundedRect(new RectangleF(bounds.X + 1f, bounds.Y + 1f, bounds.Width - 2f, bounds.Height - 2f), Math.Max(1f, radius - 1f)))
            using (var rim = new Pen(specular, 1f))
            {
                var state = g.Save();
                g.SetClip(clip);
                g.DrawLine(rim, inner.X + radius * 0.4f, inner.Y, inner.Right - radius * 0.4f, inner.Y);
                g.Restore(state);
            }
        }

        internal static Icon CreateBadgeIcon(string text, bool active)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.Transparent);
                var p = Current;
                Color bg = active ? p.Accent : (p.Dark ? Color.FromArgb(66, 66, 66) : Color.FromArgb(236, 236, 236));
                Color fg = active ? p.AccentForeground : (p.Dark ? Color.White : Color.FromArgb(30, 30, 30));
                Color border = active ? p.Accent : (p.Dark ? Color.FromArgb(108, 108, 108) : Color.FromArgb(168, 168, 168));
                FillRounded(g, new RectangleF(1.5f, 3.5f, 29f, 25f), 6f, bg, border);
                using (var font = new Font("Segoe UI", text.Length > 2 ? 9.5f : 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(fg))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(text, font, brush, new RectangleF(0f, 3.5f, 32f, 25f), sf);
                IntPtr hIcon = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(hIcon).Clone(); }
                finally { Native.DestroyIcon(hIcon); }
            }
        }

        internal static Button CreateButton(string text, Action click, bool primary = false, int minWidth = 88)
        {
            var button = new FluentButton(primary) { Text = text, MinimumSize = new Size(minWidth, 34), Height = 34, AutoSize = true, Padding = new Padding(14, 0, 14, 0), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
            button.Click += (s, e) => click();
            return button;
        }

        internal static Panel WrapInput(Control inner, bool multiline = false)
        {
            var p = Current;
            var host = new BorderedPanel { BackColor = Color.Transparent, Padding = multiline ? new Padding(10, 8, 10, 8) : new Padding(8, 5, 8, 5) };
            inner.BackColor = p.InputBackground;
            inner.ForeColor = p.TextPrimary;
            if (inner is TextBox) ((TextBox)inner).BorderStyle = BorderStyle.None;
            Native.ApplyControlTheme(inner, p.Dark, false);
            inner.Dock = DockStyle.Fill;
            inner.Enter += (s, e) => { host.FocusedChild = true; host.Invalidate(); };
            inner.Leave += (s, e) => { host.FocusedChild = false; host.Invalidate(); };
            host.Controls.Add(inner);
            return host;
        }

        internal static ComboBox CreateComboBox(string[] items, int selectedIndex, int width)
        {
            var p = Current;
            var combo = new GlassComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                FlatStyle = FlatStyle.Flat,
                BackColor = p.InputBackground,
                ForeColor = p.TextPrimary,
                ItemHeight = 22,
                Width = width,
                Font = MyanmarFont(9.5f)
            };
            Native.ApplyControlTheme(combo, p.Dark, true);
            combo.Items.AddRange(items);
            if (selectedIndex >= 0 && selectedIndex < items.Length) combo.SelectedIndex = selectedIndex;
            combo.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var pal = Current;
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                bool editing = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
                Color bg = editing ? pal.InputBackground : (selected ? pal.AccentSoft : pal.Surface);
                Color fg = pal.TextPrimary;
                using (var brush = new SolidBrush(bg)) e.Graphics.FillRectangle(brush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), combo.Font,
                    new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height),
                    fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            return combo;
        }

        // Wraps a ComboBox inside a rounded glass pill frame that cleanly masks Win32's square border & arrow chrome.
        internal static Panel WrapComboBox(ComboBox combo)
        {
            var host = new BorderedPanel { BackColor = Color.Transparent, Padding = new Padding(4, 2, 4, 2) };
            combo.Dock = DockStyle.Fill;
            combo.Margin = Padding.Empty;
            combo.Enter += (s, e) => { host.FocusedChild = true; host.Invalidate(); };
            combo.Leave += (s, e) => { host.FocusedChild = false; host.Invalidate(); };
            host.Controls.Add(combo);
            return host;
        }

        internal static ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip { ShowImageMargin = false, Padding = new Padding(4) };
            menu.Renderer = new FluentMenuRenderer();
            menu.Font = MyanmarFont(9.5f);
            menu.BackColor = Current.Surface;
            menu.ForeColor = Current.TextPrimary;
            return menu;
        }
    }

    internal sealed class PlaceholderTextBox : TextBox
    {
        string placeholder = "";
        internal string Placeholder
        {
            get { return placeholder; }
            set { placeholder = value ?? ""; Invalidate(); }
        }

        internal void SyncAutoScrollbars()
        {
            if (!Multiline || !IsHandleCreated) return;
            try
            {
                int textHeight = TextRenderer.MeasureText(Text + " ", Font, new Size(Math.Max(40, ClientSize.Width - 6), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
                ScrollBars desired = (TextLength > 0 && textHeight > ClientSize.Height - 4) ? ScrollBars.Vertical : ScrollBars.None;
                if (ScrollBars != desired) ScrollBars = desired;
            }
            catch { }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            SyncAutoScrollbars();
            if (TextLength == 0) Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            SyncAutoScrollbars();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F && TextLength == 0 && !string.IsNullOrEmpty(placeholder)) // WM_PAINT
            {
                using (var g = Graphics.FromHwnd(Handle))
                {
                    var p = Theme.Current;
                    var rect = new Rectangle(2, 1, Math.Max(10, ClientSize.Width - 4), Math.Max(10, ClientSize.Height - 2));
                    using (var pf = Theme.MyanmarFont(9f))
                        TextRenderer.DrawText(g, placeholder, pf, rect, p.TextMuted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    internal sealed class GlassLayoutPanel : TableLayoutPanel
    {
        internal GlassLayoutPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.Transparent; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.PaintGlassBackdrop(e.Graphics, ClientRectangle);
        }
    }

    internal sealed class GlassComboBox : ComboBox
    {
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F || m.Msg == 0x0317) // WM_PAINT & WM_PRINTCLIENT
            {
                using (var g = Graphics.FromHwnd(Handle))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var p = Theme.Current;
                    // Seamlessly mask Win32's inner square frame + white arrow chrome with our glass input fill
                    using (var penBg = new Pen(p.InputBackground, 3f))
                        g.DrawRectangle(penBg, 0, 0, Width - 1, Height - 1);
                    var arrowRect = new Rectangle(Width - 22, 1, 21, Height - 2);
                    using (var ab = new SolidBrush(p.InputBackground)) g.FillRectangle(ab, arrowRect);
                    int cx = Width - 11, cy = Height / 2;
                    using (var cpen = new Pen(p.TextSecondary, 1.4f))
                    {
                        cpen.StartCap = LineCap.Round; cpen.EndCap = LineCap.Round;
                        g.DrawLine(cpen, cx - 3.5f, cy - 1.5f, cx, cy + 2f);
                        g.DrawLine(cpen, cx, cy + 2f, cx + 3.5f, cy - 1.5f);
                    }
                }
            }
        }
    }

    internal sealed class BorderedPanel : Panel
    {
        internal bool FocusedChild;
        internal BorderedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var p = Theme.Current;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color topFill = Theme.Blend(p.InputBackground, Color.White, p.Dark ? 0.04f : 0.35f);
            Theme.DrawGlassSurface(e.Graphics, rect, 10f, topFill, p.InputBackground, FocusedChild ? p.Accent : p.Border, p.SpecularTop);
            if (FocusedChild)
            {
                using (var glow = new Pen(Color.FromArgb(90, p.Accent.R, p.Accent.G, p.Accent.B), 2f))
                using (var path = Theme.RoundedRect(new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f), 9f))
                    e.Graphics.DrawPath(glow, path);
            }
        }
    }

    internal sealed class CardPanel : Panel
    {
        internal CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(16);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var p = Theme.Current;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color topFill = Color.FromArgb(Math.Min(255, p.SurfaceGlass.A + 16), p.SurfaceGlass.R, p.SurfaceGlass.G, p.SurfaceGlass.B);
            Theme.DrawGlassSurface(e.Graphics, rect, 12f, topFill, p.SurfaceGlass, p.Border, p.SpecularTop);
        }
    }

    internal sealed class FluentButton : Button
    {
        bool primary;
        bool hover, pressed;
        internal GlassIcon IconKind;
        internal bool ShowDropdownArrow;
        internal bool Primary { get { return primary; } set { if (primary != value) { primary = value; Font = Theme.MyanmarFont(9.5f, primary ? FontStyle.Bold : FontStyle.Regular); Invalidate(); } } }
        internal FluentButton(bool primary)
        {
            this.primary = primary;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = Theme.MyanmarFont(9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = Theme.Current;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color topFill, bottomFill, border, specular, fg;
            if (!Enabled)
            {
                topFill = p.SurfaceSubtle; bottomFill = p.SurfaceSubtle; border = p.Border; specular = Color.Transparent; fg = p.TextMuted;
            }
            else if (primary)
            {
                Color baseAccent = pressed ? Theme.Blend(p.Accent, Color.Black, 0.14f) : hover ? p.AccentHover : p.Accent;
                topFill = Theme.Blend(baseAccent, Color.White, 0.20f);
                bottomFill = baseAccent;
                border = Theme.Blend(baseAccent, Color.White, 0.25f);
                specular = Color.FromArgb(135, 255, 255, 255);
                fg = p.AccentForeground;
            }
            else
            {
                Color glass = pressed ? p.SurfacePressed : hover ? p.SurfaceHover : p.SurfaceGlass;
                topFill = Color.FromArgb(Math.Min(255, glass.A + 20), glass.R, glass.G, glass.B);
                bottomFill = glass;
                border = hover ? p.BorderStrong : p.Border;
                specular = p.SpecularTop;
                fg = p.TextPrimary;
            }
            Theme.DrawGlassSurface(g, rect, 8f, topFill, bottomFill, border, specular);

            if (IconKind != GlassIcon.None && string.IsNullOrEmpty(Text))
            {
                DrawVectorIcon(g, IconKind, ClientRectangle, fg);
                return;
            }

            Rectangle textBounds = ShowDropdownArrow
                ? new Rectangle(8, 0, Math.Max(10, Width - 24), Height)
                : ClientRectangle;
            TextFormatFlags flags = ShowDropdownArrow
                ? (TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix)
                : (TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Text, Font, textBounds, fg, flags);

            if (ShowDropdownArrow)
            {
                float cx = Width - 11f, cy = Height / 2f;
                using (var pen = new Pen(primary ? fg : p.TextSecondary, 1.4f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - 3.2f, cy - 1.2f, cx, cy + 2f);
                    g.DrawLine(pen, cx, cy + 2f, cx + 3.2f, cy - 1.2f);
                }
            }
        }

        static void DrawVectorIcon(Graphics g, GlassIcon kind, Rectangle bounds, Color color)
        {
            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            using (var pen = new Pen(color, 1.45f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (kind == GlassIcon.Gear)
                {
                    g.DrawEllipse(pen, cx - 2.8f, cy - 2.8f, 5.6f, 5.6f);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        g.DrawLine(pen, cx + (float)Math.Cos(a) * 4.4f, cy + (float)Math.Sin(a) * 4.4f, cx + (float)Math.Cos(a) * 6.5f, cy + (float)Math.Sin(a) * 6.5f);
                    }
                }
                else if (kind == GlassIcon.Swap)
                {
                    g.DrawLine(pen, cx - 5f, cy - 2.5f, cx + 5f, cy - 2.5f);
                    g.DrawLine(pen, cx + 2.5f, cy - 5f, cx + 5f, cy - 2.5f);
                    g.DrawLine(pen, cx + 2.5f, cy, cx + 5f, cy - 2.5f);
                    g.DrawLine(pen, cx + 5f, cy + 2.5f, cx - 5f, cy + 2.5f);
                    g.DrawLine(pen, cx - 2.5f, cy, cx - 5f, cy + 2.5f);
                    g.DrawLine(pen, cx - 2.5f, cy + 5f, cx - 5f, cy + 2.5f);
                }
                else if (kind == GlassIcon.Close)
                {
                    g.DrawLine(pen, cx - 3.5f, cy - 3.5f, cx + 3.5f, cy + 3.5f);
                    g.DrawLine(pen, cx + 3.5f, cy - 3.5f, cx - 3.5f, cy + 3.5f);
                }
                else if (kind == GlassIcon.Minimize)
                {
                    g.DrawLine(pen, cx - 4f, cy, cx + 4f, cy);
                }
                else if (kind == GlassIcon.Prev)
                {
                    g.DrawLine(pen, cx + 2f, cy - 4f, cx - 2.2f, cy);
                    g.DrawLine(pen, cx - 2.2f, cy, cx + 2f, cy + 4f);
                }
                else if (kind == GlassIcon.Next)
                {
                    g.DrawLine(pen, cx - 2f, cy - 4f, cx + 2.2f, cy);
                    g.DrawLine(pen, cx + 2.2f, cy, cx - 2f, cy + 4f);
                }
            }
        }
    }

    internal sealed class FluentMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var b = new SolidBrush(Theme.Current.Surface)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Theme.Current.BorderStrong)) e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Theme.FillRounded(e.Graphics, new RectangleF(4, 1, e.Item.Width - 8, e.Item.Height - 2), 6f, Theme.Current.AccentSoft);
            }
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Current.TextPrimary : Theme.Current.TextMuted;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(Theme.Current.Border)) e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
        }
    }
}
