# REVIEW REPORT — الجندى بطوط (ثغر)

Date: 2026-11-20 · Reviewer: Claude · Every phase has its own git commit (`git log` shows the history).

---

## 1. Project inventory (Phase 1)

| Item | Finding |
|---|---|
| UI framework | **WinForms** (most screens are custom-drawn with `TextRenderer`/GDI+) |
| Language / target | C# 14, **.NET 10 LTS** (`net10.0-windows`). Was .NET 8. See §2.3 for why it changed |
| Entry point | `Program.cs` → `TrayContext` (tray icon, timer) → `MainForm` (opened on demand) |
| Output | `Thaghr.exe` (the internal app name is **ثغر**) |
| Packages | `Microsoft.Data.Sqlite` **11.0.0** (used: all data access). Was 8.0.10 with a vulnerable native SQLite. No other packages |
| Content | **Compiled into the EXE** as C# data (`SeedData`, `DuaData`, `ProphetsData`, `NarrativeA–D`, `BattlesData`, `SeerahData`, `CompanionData`). On first run (or when `ContentVersion` changes) it is copied into a local SQLite file |
| User data | `%APPDATA%\GundiBatout\gundi.db`: settings, reading progress, favorites. Per-user and writable; nothing is written to Program Files |
| Tray/timer | `NotifyIcon` + a `System.Windows.Forms.Timer` (interval from settings, 1–240 min, default 10) |
| Notifications | Custom `ToastForm`: a borderless, no-focus-steal popup in the bottom-right corner that fades out after ~5 s. **Silent.** It does not use Windows toast APIs, so no AppUserModelID is *required* (we still set one, see §5) |

**Main files**

| File | Role |
|---|---|
| `Program.cs` | Single instance, crash logging, startup |
| `TrayContext.cs` | Tray icon, menu, reminder timer, pause 1 h |
| `MainForm.cs` | Main window: sidebar, tabs, search |
| `ContentView.cs`, `StoryGrid.cs`, `StoryReader.cs`, `ScrollCanvas.cs`, `TasbihPanel.cs` | Custom-drawn views (cards, story index, reader, tasbeeh) |
| `ToastForm.cs` | The reminder popup |
| `Settings.cs`, `SettingsForm.cs` | Settings model + window |
| `Database.cs` | SQLite access and diacritic-insensitive search |
| `Theme.cs` | **All colors**, the embedded font, the icon |
| `*Data.cs`, `Narrative*.cs`, `SeedExtra.cs` | Religious/historical content |

**Measured performance** (this PC, Windows 11, final x64 build)

| Metric | Value |
|---|---|
| Startup to visible window | **~0.6 s** (0.8 s on the first run) |
| RAM, running in tray only | **9 MB** working set, 13 MB private |
| RAM, main window open | **~56 MB** |
| CPU while idle | ~0% (only a timer tick every N minutes) |

---

## 2. Security & reliability (Phase 2)

### 2.1 Checklist

| Check | Result |
|---|---|
| SQL uses parameters | **OK.** Every query uses `$param`; no user text is ever concatenated into SQL |
| Connections/readers disposed | **OK.** `using` everywhere |
| Content read-only, user data separate & writable | **OK (different design).** Content lives *inside the EXE*, so it can't be edited or deleted. User data is in `%APPDATA%\GundiBatout` (not `%LOCALAPPDATA%\AlGendyBatout` as the brief suggested; see Decisions #2) |
| Missing/corrupt settings → defaults, no crash | **Fixed.** Missing keys already fell back to defaults. A corrupt DB file used to crash the app; now it's renamed `gundi.db.corrupt` and rebuilt. *Tested by writing random bytes into the DB.* |
| DB exists on startup / friendly error | **Fixed.** If the DB still can't be opened, the user sees a short Arabic message (no stack trace) |
| No secrets / personal paths | **OK.** None found; all paths come from `Environment.GetFolderPath` / `Application.ExecutablePath` |
| No `Process.Start`, eval, `BinaryFormatter` | **OK.** None in the codebase |
| Global exception handlers | **Fixed.** `Application.ThreadException`, `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` now write to `%APPDATA%\GundiBatout\error.log` |
| Log size limit | **Fixed.** At 1 MB the log rotates to `error.log.old` (max ~2 MB on disk) |
| Single instance | **Fixed.** A named Mutex already existed, but a 2nd launch silently did nothing. Now it signals the first copy, which **shows its window**. *Tested: same process ID.* |
| Timers & tray disposed, no ghost icon | **Fixed.** Exit and Windows shutdown/log-off now hide and dispose the tray icon and timer. (A forced kill from Task Manager can still leave a ghost until you hover it. Windows limitation.) |
| Vulnerable packages | **Fixed.** `SQLitePCLRaw.lib.e_sqlite3 2.1.6` had a **High** advisory (GHSA-2m69-gcr7-jv3q). Now on SQLite 3.53 via `Microsoft.Data.Sqlite 11.0.0`. `dotnet list package --vulnerable` reports **none** |
| Run at startup | **OK + Fixed.** Opt-in, `HKCU\...\Run` (no admin). The app now *reads* the real registry value, so the installer checkbox and the Settings checkbox always agree. The uninstaller removes it |

### 2.2 Findings table

| # | Issue | Severity | Fixed? | Where |
|---|---|---|---|---|
| 1 | Vulnerable native SQLite (e_sqlite3 2.1.6) | High | ✅ | `GundiBatout.csproj` |
| 2 | .NET 8 reached end of support (10 Nov 2026): no more security patches | High | ✅ moved to .NET 10 LTS | `GundiBatout.csproj` |
| 3 | Corrupt DB crashes app on every start | Medium | ✅ | `Database.cs` `TryInit` |
| 4 | No crash handlers; unhandled errors showed .NET dialog with stack trace | Medium | ✅ | `Program.cs` |
| 5 | 2nd launch does nothing (looks broken) | Low | ✅ | `Program.cs` |
| 6 | Tray icon/timer not disposed on Windows shutdown | Low | ✅ | `TrayContext.cs` `Cleanup` |
| 7 | `Icon.FromHandle(GetHicon())` leaked a GDI handle on each window open | Low | ✅ icon now loaded from embedded `.ico` | `Theme.cs` |
| 8 | Startup checkbox could disagree with the registry | Low | ✅ | `Settings.cs` |

### 2.3 Why .NET 10 (trade-offs)
- **Pro:** .NET 8 support ended on 10 Nov 2026; .NET 10 is LTS until Nov 2028. The SQLite security fix needs it. No code changes were needed except 3 designer attributes.
- **Con:** The build machine needs the .NET 10 SDK (already installed here). End users need **nothing**: the runtime is inside the EXE.
- Windows 10 1809+ and Windows 11 are still supported.

---

## 3. Design, colors & fonts (Phase 3)

### 3.1 Colors
The existing palette was already close to the suggested one and looked good, so I **kept it** instead of shifting every shade:

| Role | Kept | Suggested |
|---|---|---|
| Background | `#0D1626` | `#0F1A2B` |
| Cards | `#162238` | `#16243A` |
| Green | `#4C6B4E` | `#4B6B4F` |
| Gold | `#C9A961` | `#C9A961` |
| Text | `#F0ECE0` | `#F2F2F0` |

**Before:** colors were mostly in `Theme.cs`, but ~12 hard-coded values were scattered in `MainForm`, `StoryReader`, `TasbihPanel`, `SettingsForm`.
**After:** `Theme.cs` is the **only** place with color values (`OnGold`, `VerseBg`, `VerseText`, `GreenChip`, `Success`, `Navy` were added).

**Contrast (WCAG AA ≥ 4.5:1)**: computed for every text/background pair:
- Dark mode (default): all pass; lowest is gray text on cards at **6.2:1**.
- Light mode **failed before**: gold headings **2.05:1**, gray text on sidebar **4.06:1**, "✓ مقروء" ~1.9:1.
  **Now:** light-mode gold is a darker bronze `#785A1C` (**5.8:1**), gray `#586270` (**4.9:1**), success green `#346238` (**7.1:1**), and text on gold buttons is white in light mode (6.4:1).

**Button states:** all buttons are WinForms flat buttons, which already draw hover and pressed colors derived from their background, and gray out when disabled. Every button has these states.

### 3.2 Typography & RTL
- All windows and menus use `RightToLeft = Yes`; text draws with `TextFormatFlags.RightToLeft`. **OK**
- Type scale already matches the brief: title 22, reader title 24, headings 16.5, body 13–14.5, adhkar body 13 (cards) and reader 14.5 × user zoom (0.8–1.8×, buttons in the reader).
- Diacritics: checked in screenshots; not clipped. **OK**
- Long text: reader column is capped at 800 px with smooth custom scrolling. **OK**
- Quranic marks (۝ ۖ ۚ) aren't in Cairo; Windows automatically borrows them from a system font, so **no boxes**. See Decisions #4.

### 3.3 UX
| Check | Result |
|---|---|
| Tray right-click menu in Arabic | **OK**: فتح ثغر / أرني تذكيراً الآن / إيقاف الإشعارات لمدة ساعة / الإعدادات / خروج |
| Close window → tray | **OK.** The window is freed from memory, the app stays in the tray. **Added:** a one-time balloon hint explaining this |
| Multi-size icon | **Fixed.** `Assets/app.ico` has 16/24/32/48/256 px (generated by `tools/make-icon.ps1`); it's also the EXE and installer icon |
| High DPI | **OK**: `PerMonitorV2` was already set |
| Quiet notifications | **OK**: silent, ~5 s, doesn't steal focus, pause 1 h |
| Keyboard | **Improved**: Tab now reaches the sidebar sections and tab chips |

---

## 4. Bundled font (Phase 4)
- `Assets/Fonts/Cairo-Regular.ttf`, `Cairo-Bold.ttf` + `OFL.txt`. Source: the official Cairo repo (`Gue3bara/Cairo`, SIL OFL 1.1). The repo only ships a *variable* font, which old Windows text APIs handle badly, so I made proper static Regular (400) and Bold (700) files from it with `fontTools`.
- Embedded in the EXE as resources and loaded at startup into **both** GDI+ (`PrivateFontCollection`) and GDI (`AddFontMemResourceEx`). The GDI part matters: most of this app draws text with `TextRenderer`, which can't see GDI+-only fonts.
- Fallback chain: Cairo → Segoe UI → Tahoma.
- Dubai is **not** bundled (license).
- **Verified:** Cairo is *not installed* on this PC and the app still renders in Cairo (screenshots taken of both the dev build and the installed build).

---

## 5. Offline guarantee (Phase 5)
- Searched all code for `http`, `HttpClient`, `WebClient`, `WebRequest`, `Socket`, `Dns`, `www.`, `.com`: **zero results**. The only URL was in the old `build.bat` (a download hint), which has been removed.
- Fonts, icon, content and SQLite engine are all inside the EXE.

**Test results**

| Test | Result |
|---|---|
| App start, tray mode, window open | ✅ |
| All sections render (adhkar shown in screenshots) | ✅ |
| Database rebuilt from scratch with no files besides the EXE (corrupt-DB test) | ✅ content is 100% local |
| Installed build runs with no .NET and no Cairo on the PC | ✅ |
| **Not done:** run with the network cable unplugged on a clean VM | ⚠️ I couldn't disconnect this PC or use Windows Sandbox (Windows Home has no Sandbox). The code has no network code at all, so this is low risk. See §6.3 for how to do it yourself |

---

## 6. Build & installer (Phase 6)

### 6.1 Output
| File | Size |
|---|---|
| `installer/Output/AlGendyBatout_Setup_v1.0.0.exe` (x64, **share this one**) | **33.4 MB** |
| `installer/Output/AlGendyBatout_Setup_v1.0.0_x86.exe` (old 32-bit PCs) | 30.5 MB |
| `publish/x64/Thaghr.exe` (portable, no install needed) | 105 MB |
| `publish/x86/Thaghr.exe` | 99 MB |

**Changed from the brief:** I removed `EnableCompressionInSingleFile`. With it, the app used **126 MB** of RAM with the window open (the runtime gets unpacked into memory). Without it, **57 MB**. The installer compresses anyway, so the download actually got *smaller* (43.5 → 33.4 MB).

### 6.2 Installer features (`installer/AlGendyBatout.iss`, Inno Setup 6)
- Per-user install to `%LOCALAPPDATA%\Programs\AlGendyBatout`, **no admin** needed; the first dialog offers "install for all users".
- Arabic UI (+ English), app icon, version, publisher, About page (`installer/About.txt`).
- Start-menu shortcut + optional desktop shortcut, both with AppUserModelID `AmirSakr.AlGendyBatout` (the app sets the same ID so taskbar pins don't duplicate).
- Optional "تشغيل مع بدء الويندوز" checkbox.
- Closes the running app before install/uninstall.
- Uninstall: removes the files, shortcuts and startup entry, then **asks** whether to keep your settings/progress.

**Tested on this PC:** silent install → files, shortcut and registry correct → app launches and runs → uninstall removes files, shortcut and startup entry, keeps data. ✅

### 6.3 How to rebuild (one command)
```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
It cleans, publishes x64 + x86, compiles both installers, and prints the paths and sizes. Requirements (build PC only): .NET 10 SDK, Inno Setup 6 (`winget install JRSoftware.InnoSetup`).
To change the version, edit `<Version>` in `GundiBatout.csproj`.

**How to do the full offline test yourself:** copy the setup EXE to a USB stick → on another PC, turn on Airplane mode → install → open every section, the tasbeeh, search, settings, "أرني تذكيراً الآن" → uninstall.

### 6.4 SmartScreen ("Windows protected your PC")
The installer isn't code-signed, so Windows may warn people the first time. Tell users: click **More info → Run anyway**. It's safe; Windows shows this for any new unsigned app.
To remove the warning you need a code-signing certificate:
- **Microsoft Trusted Signing** (Azure): ~**$10/month**. The cheapest legitimate option today; needs identity verification.
- Classic OV certificate (Sectigo, DigiCert, …): ~**$200–400/year**, plus a hardware token.
- Even when signed, SmartScreen may warn until the app builds a download "reputation".

---

## 7. Content accuracy (Phase 7)

**Coverage:** 137 items (32 adhkar + 60 du'as + 45 reminders) and 125 stories (25 prophets, 32 battles, 36 seerah, 32 companion). **All 262 have a source (المصدر)**, so no column needed adding.

**Adhkar (all 32 checked)** against حصن المسلم and the cited collections. Wording, diacritics and sources are correct. No changes made.

**Du'as (all 60 checked).** Wording is correct. Two **source-note** issues, not changed, waiting for your OK:

| Item | Currently | Suggested | Basis |
|---|---|---|---|
| #54 دعاء دخول المنزل | «سنن أبي داود … (حسنه الألباني)» | «سنن أبي داود (5096)؛ حسّن إسناده ابن باز، وضعّفه الألباني» | Al-Albani graded it ضعيف (ضعيف أبي داود)؛ حصن المسلم cites Ibn Baz's tahsin |
| #5 المغفرة والثبات والنصر | «آل عمران: 147-148» | «آل عمران: 147» | The du'a is verse 147; 148 is Allah's answer |
| Evening: أعوذ بكلمات الله التامات | «الترمذي وأحمد» | add «صحيح مسلم (2709)» | Optional improvement; also in Muslim |

**Stories (spot check):** searched for well-known weak or fabricated narrations (spider web/doves at the cave, «الجهاد الأصغر», «ولو بالصين», burning ships, al-Gharaniq, Tha'labah…). None found. «وا معتصماه» is correctly hedged with «يُروى». The Hijra cave scene follows Sahih al-Bukhari. Items already flag weak points honestly (e.g. du'a #31 says «موقوف … مختلف في ثبوته», #45 says «دعاء مستنبط من الآية»).
⚠️ I did **not** read every word of all 125 stories (~150,000 characters); a scholar's review of the narratives is still recommended.

**Reading length (≤ 300 words ≈ 2 minutes):** battles, seerah and companion stories are all within it (max 265). **15 of the 25 prophet stories are longer** (the count includes the "lessons" section):

| Prophet | Words | | Prophet | Words |
|---|---|---|---|---|
| موسى | 746 | | سليمان | 379 |
| إبراهيم | 554 | | صالح | 350 |
| يوسف | 553 | | هود | 345 |
| نوح | 473 | | يعقوب | 339 |
| آدم | 463 | | داود | 339 |
| عيسى | 406 | | شعيب | 325 |
| لوط | 383 | | زكريا | 305 |
| | | | إسماعيل | 302 |

---

## 8. Items that need YOUR decision

1. **Long prophet stories** (table above): split them into parts (e.g. "موسى ١ / ٢ / ٣"), or keep them as single chapters? Splitting is safe (no wording change) but changes the index.
2. **Data folder name**: the brief asked for `%LOCALAPPDATA%\AlGendyBatout`; the app uses `%APPDATA%\GundiBatout`. I kept the old folder so existing users don't lose their progress/favorites. Moving it means adding a one-time migration. Say if you want it.
3. **App name**: inside the app it's **«ثغر»** (window title, tray, logo; EXE `Thaghr.exe`), while the brief calls it **«الجندى بطوط»**. The installer shows «الجندى بطوط - ثغر». Which name should users see?
4. **The ۝ verse marker** shows as an empty circle in سورة الإخلاص/المعوذتين/البقرة (Cairo has no Quran glyphs, so Windows borrows one). Options: keep it, replace it with verse numbers (﴿١﴾), or bundle a Quran font (e.g. Amiri Quran, OFL, ~1 MB) for verse boxes only.
5. **The 3 source-note fixes** in §7: approve and I'll apply them.
6. **License** for the app itself (the installer only shows an About page): free/open (e.g. MIT) or "all rights reserved"?
7. **Code signing** (§6.4): whether it's worth ~$10/month.
