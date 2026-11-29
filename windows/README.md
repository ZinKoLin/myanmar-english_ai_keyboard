# Brain Translate — Windows Floating Translator

Windows 10/11 အတွက် ကျစ်လျစ်ပြီး အမြဲအပေါ်ဆုံးမှာ တင်သုံးနိုင်သော (Always-on-Top) **Floating AI Translator** ဖြစ်ပါသည်။ ကွန်ပြူတာ၏ မူလ keyboard layout (Windows Myanmar, Pyidaungsu, KeyMagic, English စသည်) ကို လုံးဝ မထိခိုက်ဘဲ မိမိရိုက်ထားသော သို့မဟုတ် ရွေးထားသော စာကို Gemini / Azure ဖြင့် ချက်ချင်းဘာသာပြန်ပေးပါသည်။

## စတင်သုံးရန်

1. **MSI Installer (အကြံပြု):** `BrainTranslate-Windows.msi` ကို double-click နှိပ်၍ တိုက်ရိုက် install လုပ်ပါ (Administrator ခွင့် မလိုပါ၊ Start Menu နှင့် Desktop shortcut အလိုအလျောက် ထည့်ပေးပြီး Windows Settings → Apps မှ ပြန်ဖြုတ်နိုင်ပါသည်)။
   *(သို့မဟုတ် Portable ZIP ကို ဖြည်၍ `BrainKeyboard.exe` ကို တိုက်ရိုက်ဖွင့်သုံးနိုင်ပါသည်၊ `BrainKeyboard.exe.config` ကို EXE နှင့် အတူထားပါ၊ .NET Framework 4.8 လိုအပ်ပါသည်)။*
2. **Settings** တွင် Gemini သို့မဟုတ် Azure ကို ရွေး၍ ကိုယ်ပိုင် API key ဖြည့်ပြီး **Online ဘာသာပြန်ခွင့်ပေးမည်** ကို ဖွင့်၍ သိမ်းပါ။
3. မည်သည့် app (Chrome, Telegram, Messenger, Word, VS Code စသည်) တွင်မဆို:
   - **Ctrl+Alt+T** နှိပ်၍ Floating Translator ကို ချက်ချင်းဖွင့်/ဖျောက်နိုင်ပါသည်။ မိမိ PC keyboard ဖြင့် မြန်မာ/English တိုက်ရိုက်ရိုက်ပြီး **Ctrl+Enter** ဖြင့် ဘာသာပြန်၍ **Shift+Enter** (သို့မဟုတ် `ထည့်ရန်`) ဖြင့် မူလ app ထဲ ပြန်ထည့်နိုင်ပါသည်။ ထည့်ပြီးသည်နှင့် မူရင်းစာနှင့် ဘာသာပြန်အဖြေအားလုံးကို ချက်ချင်းရှင်းပေးပါသည်။
   - **Ctrl+Alt+Q** ဖြင့် အခြား app ထဲတွင် highlight ရွေးထားသောစာကို ချက်ချင်းကူးယူပြီး ဘာသာပြန်ပေးပါသည်။
4. `X` နှိပ်ပိတ်လျှင် System Tray ထဲတွင် ဆက်နေမည်ဖြစ်ပြီး shortcuts များ အချိန်မရွေး အလုပ်လုပ်နေပါမည်။ လုံးဝပိတ်ရန် System Tray menu မှ **ပိတ်ရန် (Exit)** ကို နှိပ်ပါ။

## Keyboard Shortcuts

| Shortcut | လုပ်ဆောင်ချက် |
| --- | --- |
| `Ctrl+Alt+T` | Floating Translator ဖွင့် / ဖျောက်ရန် |
| `Ctrl+Alt+Q` | အခြား app ထဲ ရွေးထားသောစာကို ချက်ချင်းဘာသာပြန်ရန် |
| `Ctrl+Enter` *(Translator ထဲ)* | ဘာသာပြန်ရန် |
| `Enter` *(ဘာသာပြန်ပြီးချိန်)* / `Shift+Enter` | ဘာသာပြန်အဖြေကို မူလ app ထဲ ထည့်ပြီး စာအားလုံးရှင်း၍ cursor ကို မူလ app သို့ အလိုအလျောက်ပြန်ပို့ရန် |
| `Ctrl++` / `Ctrl+-` / `Ctrl+0` *(Translator ထဲ)* | Font အရွယ်အစား ကြီး / သေး / မူလအတိုင်း ပြန်ချိန်ရန် |
| `Esc` *(Translator ထဲ)* | ဘာသာပြန်နေမှု ရပ်ရန် သို့မဟုတ် tray ထဲ ဖျောက်ရန် |

## အဓိက Features များ

- **Keyboard Hook မပါပါ** — Windows ၏ မူလ keyboard layout သို့မဟုတ် KeyMagic/Keyman တို့နှင့် လုံးဝ မတိုက်ခိုက်ပါ။
- **Always on Top (Pin)** — Chat/Browser ပေါ်တွင် ဘေးချင်းယှဉ်၍ တင်ထားသုံးနိုင်ပြီး ခလုတ်တစ်ချက်ဖြင့် Pin ဖွင့်/ပိတ်နိုင်ပါသည်။
- **114 Languages + Searchable Picker + 1-Click Swap (`⇄`)** — Android version နှင့် တူညီသော ဘာသာစကား **၁၁၄ မျိုး** (မြန်မာ၊ English၊ Thai၊ Chinese Simplified/Traditional၊ Japanese၊ Korean၊ French၊ German၊ Spanish၊ Arabic၊ Russian၊ Hindi စသည် ၁၁၀ မျိုး + မွန်၊ ရှမ်း၊ စကောကရင်၊ ကချင်) အားလုံးကို ရှာဖွေရွေးချယ်နိုင်ပြီး `⇄` ဖြင့် နောက်ဆုံးသုံးဘာသာစကား ၂ ခုကို ခလုတ်တစ်ချက်ဖြင့် အမြန်လဲနိုင်ပါသည်။ Tone: Natural / Formal / Casual / **AI Prompt** (AI assistant များထံ command/prompt ပေးရန် တိကျပြတ်သားသော imperative ပုံစံ၊ Gemini)။
- **Font Style & Size စိတ်ကြိုက်ချိန်ညှိခြင်း** — Settings ထဲတွင် ကွန်ပြူတာထဲ install လုပ်ထားသော မည်သည့် font မဆို (Myanmar Text, Pyidaungsu, Padauk, Segoe UI စသည်)၊ Font size (`9 pt` – `24 pt`) နှင့် **Bold** style ကို live preview ကြည့်၍ စိတ်ကြိုက်ပြောင်းနိုင်ပြီး Translator ထဲတွင်လည်း `Ctrl++` / `Ctrl+-` / `Ctrl+0` ဖြင့် အမြန်ချိန်နိုင်ပါသည်။
- **Glassmorphism (Frosted Glass) Design & Windows Theme Sync** — Windows 11 Acrylic backdrop၊ translucent glass opacity၊ specular highlight glass cards/buttons နှင့် Windows Light/Dark theme + Accent color ကို အလိုအလျောက် ချိန်ညှိပေးပြီး Settings တွင် `System / Light / Dark` ပြောင်းနိုင်ပါသည်။
- **Multi-Key Gemini Rotation (Key 1–4)** — Android app ကဲ့သို့ Gemini API key ၄ ခုအထိ ထည့်ထားနိုင်ပြီး တစ်ခုက quota/rate-limit (`429`) သို့မဟုတ် auth error (`401`/`403`/invalid key) ဖြစ်လျှင် နောက် Key သို့ တစ်ခုချင်း အလိုအလျောက် ပြောင်းစမ်းပေးပါသည်။ Floating window ရှိ `Gemini K1/4` indicator ကို နှိပ်၍လည်း ကိုယ်တိုင် တစ်ခုချင်း ပြောင်းသုံးနိုင်ပါသည်။
- **Privacy** — ဘာသာပြန်ခလုတ် နှိပ်သည့်အခါ (သို့မဟုတ် `Ctrl+Alt+Q` နှိပ်သည့်အခါ) မှသာ စာကို ရွေးထားသော provider ထံ ပို့ပါသည်။ API key များကို Windows DPAPI `CurrentUser` ဖြင့် encrypt လုပ်၍ `%LOCALAPPDATA%\BrainKeyboard\settings.json` တွင် သိမ်းပါသည်။

## Source မှ build / test

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1 -Test
```

Windows built-in `.NET Framework 4.8` compiler ကို အသုံးပြုသောကြောင့် SDK/NuGet download မလိုပါ။ Output သည် `windows\dist\BrainKeyboard.exe` နှင့် `windows\dist\BrainKeyboard-Windows.zip` ဖြစ်ပါသည်။
