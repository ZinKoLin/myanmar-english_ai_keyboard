using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BrainKeyboard
{
    // Win32 interop for native DWM chrome, global hotkeys, window targeting, and reliable SendInput paste/insert.
    // No low-level keyboard hook is installed; the user's Windows keyboard layout stays untouched.
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)] internal struct KeyboardInput { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct MouseInput { public int x, y; public uint data, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] internal struct InputUnion { [FieldOffset(0)] public KeyboardInput keyboard; [FieldOffset(0)] public MouseInput mouse; }
        [StructLayout(LayoutKind.Sequential)] internal struct Input { public uint type; public InputUnion data; }
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", SetLastError = true)] internal static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr window, int cmdShow);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr window, uint cmd);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder buffer, int maxCount);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder buffer, int maxCount);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr handle);
        [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
        [DllImport("user32.dll")] internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int attrValue, int attrSize);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        internal static void ApplyControlTheme(Control control, bool dark, bool isCombo = false)
        {
            if (control == null) return;
            Action apply = () =>
            {
                if (!control.IsHandleCreated || control.IsDisposed) return;
                try { SetWindowTheme(control.Handle, dark ? (isCombo ? "DarkMode_CFD" : "DarkMode_Explorer") : "Explorer", null); }
                catch { }
            };
            if (control.IsHandleCreated) apply();
            control.HandleCreated += (s, e) => apply();
        }

        internal const int SW_RESTORE = 9;
        const int DWMWA_CLOAKED = 14;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        const int DWMWA_BORDER_COLOR = 34;
        const int DWMWA_CAPTION_COLOR = 35;
        const int DWMWA_TEXT_COLOR = 36;
        const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        static readonly HashSet<string> IgnoredWindowClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "NotifyIconOverflowWindow",
            "TopLevelWindowForOverflowXamlIsland",
            "Progman",
            "WorkerW",
            "TaskListThumbnailWnd",
            "Windows.UI.Core.CoreWindow",
            "Xaml_WindowedPopupClass",
            "tooltips_class32",
            "IME",
            "MSCTFIME UI",
            "EdgeUiInputTopWndClass",
            "MultitaskingViewFrame"
        };

        internal static void ApplyWindowChrome(IntPtr handle, bool dark, bool roundCorners, Color? borderColor, Color? captionColor = null, Color? textColor = null, bool acrylicBackdrop = true)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int darkValue = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkValue, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref darkValue, sizeof(int));
                if (roundCorners)
                {
                    int round = 2; // DWMWCP_ROUND
                    DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                }
                if (acrylicBackdrop)
                {
                    int acrylic = 3; // DWMSBT_TRANSIENTWINDOW (Windows 11 frosted acrylic glass)
                    DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref acrylic, sizeof(int));
                }
                if (borderColor.HasValue)
                {
                    Color c = borderColor.Value;
                    int colorRef = c.R | (c.G << 8) | (c.B << 16);
                    DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
                }
                if (captionColor.HasValue)
                {
                    Color c = captionColor.Value;
                    int colorRef = c.R | (c.G << 8) | (c.B << 16);
                    DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref colorRef, sizeof(int));
                }
                if (textColor.HasValue)
                {
                    Color c = textColor.Value;
                    int colorRef = c.R | (c.G << 8) | (c.B << 16);
                    DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref colorRef, sizeof(int));
                }
            }
            catch { }
        }

        internal static bool Down(Keys key) { return (GetAsyncKeyState((int)key) & 0x8000) != 0; }

        internal static uint ProcessIdOf(IntPtr window)
        {
            if (window == IntPtr.Zero) return 0;
            uint process;
            GetWindowThreadProcessId(window, out process);
            return process;
        }

        internal static bool OwnWindow(IntPtr window)
        {
            return window != IntPtr.Zero && ProcessIdOf(window) == (uint)Process.GetCurrentProcess().Id;
        }

        internal static bool SameProcess(IntPtr a, IntPtr b)
        {
            if (a == IntPtr.Zero || b == IntPtr.Zero) return false;
            uint pa = ProcessIdOf(a), pb = ProcessIdOf(b);
            return pa != 0 && pa == pb;
        }

        internal static string ClassNameOf(IntPtr window)
        {
            if (window == IntPtr.Zero) return "";
            var sb = new StringBuilder(128);
            GetClassName(window, sb, sb.Capacity);
            return sb.ToString();
        }

        internal static string TitleOf(IntPtr window)
        {
            if (window == IntPtr.Zero) return "";
            var sb = new StringBuilder(128);
            GetWindowText(window, sb, sb.Capacity);
            return sb.ToString().Trim();
        }

        internal static bool IsCloaked(IntPtr window)
        {
            try
            {
                int cloaked;
                return DwmGetWindowAttribute(window, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0;
            }
            catch { return false; }
        }

        internal static bool IsIgnoredShellClass(string className)
        {
            return !string.IsNullOrEmpty(className) && IgnoredWindowClasses.Contains(className);
        }

        internal static bool IsValidTargetWindow(IntPtr window)
        {
            if (window == IntPtr.Zero || !IsWindow(window) || !IsWindowVisible(window) || OwnWindow(window)) return false;
            if (IsCloaked(window)) return false;
            if (IsIgnoredShellClass(ClassNameOf(window))) return false;
            Rect r;
            if (GetWindowRect(window, out r) && (r.Right - r.Left < 40 || r.Bottom - r.Top < 40)) return false;
            return true;
        }

        internal static IntPtr FindExternalWindowBehind(IntPtr startWindow)
        {
            IntPtr cur = GetWindow(startWindow, 2); // GW_HWNDNEXT
            int guard = 0;
            while (cur != IntPtr.Zero && guard++ < 128)
            {
                if (IsValidTargetWindow(cur)) return cur;
                cur = GetWindow(cur, 2);
            }
            return IntPtr.Zero;
        }

        internal static Input Key(ushort vk, ushort scan, uint flags)
        { return new Input { type = 1, data = new InputUnion { keyboard = new KeyboardInput { vk = vk, scan = scan, flags = flags } } }; }

        internal static Input VirtualKey(Keys key, bool keyUp)
        {
            ushort vk = (ushort)key;
            ushort scan = (ushort)MapVirtualKey(vk, 0); // MAPVK_VK_TO_VSC
            uint flags = keyUp ? 2u : 0u;
            return Key(vk, scan, flags);
        }

        internal static Input[] UnicodeInputs(string text)
        {
            var inputs = new List<Input>();
            foreach (char c in text) { inputs.Add(Key(0, c, 4)); inputs.Add(Key(0, c, 6)); }
            return inputs.ToArray();
        }

        internal static bool Send(Input[] inputs)
        { return inputs.Length == 0 || SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length; }

        internal static bool Text(string text) { return Send(UnicodeInputs(text)); }
        internal static bool Press(Keys key) { return Send(new[] { VirtualKey(key, false), VirtualKey(key, true) }); }

        internal static async Task<bool> SendCtrlComboAsync(Keys key)
        {
            if (!Send(new[] { VirtualKey(Keys.LControlKey, false) })) return false;
            await Task.Delay(25);
            bool ok = Send(new[] { VirtualKey(key, false) });
            await Task.Delay(25);
            Send(new[] { VirtualKey(key, true) });
            await Task.Delay(25);
            Send(new[] { VirtualKey(Keys.LControlKey, true) });
            return ok;
        }
    }
}
