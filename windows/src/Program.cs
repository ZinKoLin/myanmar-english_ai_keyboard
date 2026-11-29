using System;
using System.Threading;
using System.Windows.Forms;

namespace BrainKeyboard
{
    internal static class Program
    {
        [STAThread] static void Main(string[] args)
        {
            bool first;
            using (var mutex = new Mutex(true, "Local\\BrainKeyboard.Windows", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Brain Translate ကို system tray ထဲတွင် ဖွင့်ထားပြီးဖြစ်ပါသည်။\nCtrl+Alt+T (ဖွင့်/ဖျောက်) • Ctrl+Alt+Q (ရွေးထားသောစာ ဘာသာပြန်)", "Brain Translate", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TranslationWindow(Settings.Load(), Array.IndexOf(args, "--smoke-test") >= 0, true));
            }
        }
    }
}
