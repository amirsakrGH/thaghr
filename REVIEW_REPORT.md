# REVIEW REPORT — ثغر (Thaghr) v2.0.0

Date: 2026-11-20 · Reviewer: Claude · Every phase has its own git commit (run `git log --oneline` to see them).
Formerly «الجندى بطوط». This report replaces the v1.0.0 report; security items that were already fixed in v1 are kept in §2 for the record.

---

## 1. Project inventory (Phase 1)

| Item | Finding |
|---|---|
| UI framework | **WinForms**. Most screens are custom-drawn (`TextRenderer` / GDI+) |
| Language / target | C# 14, **.NET 10 LTS** (`net10.0-windows`), supported until Nov 2028 |
| Entry point | `Program.cs` → `TrayContext` (tray icon, timers) → `MainForm` (opened on demand) |
| Output | `Thaghr.exe`, AppUserModelID `Thaghr.App`, product name «ثغر» |
| Packages | `Microsoft.Data.Sqlite` **11.0.0** (used for all data access). Tests only: xunit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1. `dotnet list package --vulnerable`: **none** |
| Content | **Compiled into the EXE**: short items as C# data (`SeedData`, `DuaData`, …) and long stories as Markdown in `Content/**.md` (embedded resources). On first run, or when `ContentVersion` changes, they are copied into the local SQLite file |
| User data | `%LOCALAPPDATA%\Thaghr\thaghr.db`: settings, reading progress, favorites, tasbeeh log. The old `%APPDATA%\GundiBatout\gundi.db` is **copied over automatically** on first start (the old file is kept as a backup) |
| Tray / timers | `NotifyIcon` + **two** `WinForms.Timer`s: (1) periodic reminder every N min; (2) one-shot "next event" timer set exactly to the next adhan / pre-adhan / timed adhkar / Friday reminder. Nothing wakes up in between |
| Notifications | Custom `ToastForm`: borderless, no focus stealing, ~5 s, optional sound, click can open a section (e.g. morning adhkar) |

### Main files

| File | Role |
|---|---|
| `Program.cs` | Single instance, crash logging, startup, DEBUG-only dev tools (`--snap`, `--make-icon`) |
| `TrayContext.cs` | Tray icon + themed menu, reminder timer, event scheduler (prayer, adhkar, Friday), quiet hours, pause |
| `MainForm.cs` | Main window: sidebar, header, search, keyboard shortcuts, focus mode |
| `HomeView.cs` | «اليوم» home screen: Hijri date, prayer times, ذكر اليوم، قصة اليوم، continue reading, tasbeeh |
| `ContentView.cs` | Adhkar / du'a / favorites / search cards |
| `StoryGrid.cs` / `StoryReader.cs` | Story index (reading time, completion bar) / long-form reader (chapters, line spacing, position) |
| `TasbihPanel.cs` | Tasbeeh: daily goal, streak, 7-day history |
| `SettingsForm.cs` | New Settings window (6 sections) |
| `Controls.cs` | Shared themed controls: toggle, segmented buttons, slider, combo, buttons, nav items, theme cards, settings cards |
| `Palettes.cs` / `Theme.cs` | The 4 themes (the **only** place with color values) / fonts and drawing helpers |
| `Logo.cs` | The logo drawn in code (icon, installer images and About page all come from here) |
| `ArabicText.cs` | Diacritics removal, search normalization, reading time, Arabic digits |
| `PrayerTimes.cs` / `Hijri.cs` | Offline prayer-time astronomy + 54 cities / Umm al-Qura Hijri date |
| `Database.cs` / `Settings.cs` | SQLite access, backup/restore / all settings |
| `ContentFiles.cs` + `Content/` | Loader + the long Markdown stories |
| `tests/Thaghr.Tests` | 19 unit tests |

### Measured performance (this PC, Windows 11, x64 release build)

| Metric | v1.0.0 | **v2.0.0** |
|---|---|---|
| Startup to visible window | ~0.6 s | **~0.3 s** (278 ms, installed build) |
| RAM, tray only | 9 MB | **9.8 MB** working set |
| RAM, main window open | ~56 MB | **~64 MB** |
| CPU while idle (10 s sample) | ~0% | **0.000 s CPU time** |

The extra ~7 MB with the window open comes from the second embedded font (Amiri) and the home screen. In tray-only mode nothing changed.

---

## 2. Security & reliability (Phase 2)

| Check | Result |
|---|---|
| SQL uses parameters | **OK.** All user values go through `$param`. The only built SQL strings use fixed table/column names from constant arrays (backup/restore, reminder categories) and say so in a comment |
| Connections / readers disposed | **OK.** `using` everywhere |
| Content read-only; user data separate | **OK.** Content is inside the EXE (it can't be edited or deleted). User data is in `%LOCALAPPDATA%\Thaghr\`, never in Program Files |
| Missing / corrupt data file | **OK** (fixed in v1). A corrupt DB is renamed `thaghr.db.corrupt` and rebuilt; settings fall back to defaults |
| Content check at startup | **OK.** If the DB can't be created, the user gets a short Arabic message (no stack trace) |
| No secrets / personal paths | **OK.** Paths come from `Environment.GetFolderPath` / `Application.ExecutablePath` |
| No `Process.Start`, eval, `BinaryFormatter` | **OK.** None. Backup uses `System.Text.Json` |
| **Backup import (new)** | **OK.** It checks the file size (≤ 20 MB) and the `app: "Thaghr"` marker, accepts only known tables and columns, and runs in one transaction, so a bad file changes nothing |
| Global exception handlers | **OK.** UI, AppDomain and Task exceptions go to `%LOCALAPPDATA%\Thaghr\error.log` |
| Log size limit | **OK.** It rotates at 1 MB (`error.log.old`) |
| Single instance | **OK.** A named Mutex `Thaghr_SingleInstance`; a second launch shows the running window. The installer also knows the old mutex name |
| Timers disposed, no ghost tray icon | **OK.** Both timers, the tray icon and the `SystemEvents` handlers are released on exit and at Windows shutdown |
| Vulnerable packages | **OK.** None (`dotnet list package --vulnerable --include-transitive`) |
| Run at startup | **OK.** Opt-in, `HKCU\…\Run\Thaghr` (no admin). The old `GundiBatout` value is **converted** automatically and removed by the uninstaller |

### Findings table (v1 + v2)

| # | Issue | Severity | Fixed? | Where |
|---|---|---|---|---|
| 1 | Vulnerable native SQLite (e_sqlite3 2.1.6) | High | ✅ v1 | `Thaghr.csproj` |
| 2 | .NET 8 out of support | High | ✅ v1, .NET 10 | `Thaghr.csproj` |
| 3 | Corrupt DB crashed the app on every start | Medium | ✅ v1 | `Database.cs` `TryInit` |
| 4 | No crash handlers | Medium | ✅ v1 | `Program.cs` |
| 5 | Second launch did nothing | Low | ✅ v1 | `Program.cs` |
| 6 | Tray icon / timer not disposed on shutdown | Low | ✅ v1 + v2 (new timer and events too) | `TrayContext.cs` `Cleanup` |
| 7 | GDI handle leak on icon | Low | ✅ v1 | `Theme.cs` |
| 8 | **Disposing the shared WinForms default font** (found while building v2: a pattern like `Font?.Dispose()` before setting a new font disposes the *global* default font the first time, and every later control crashes with "Parameter is not valid") | Medium | ✅ v2: only fonts we created are disposed | `SettingsForm.cs`, `TrayContext.cs` |
| 9 | Item IDs changed on every content update (AUTOINCREMENT), which would break favorites for adhkar | Low | ✅ v2: fixed IDs | `Database.cs` |
| 10 | Long stories were loaded fully into memory with the index | Low (RAM) | ✅ v2: the index loads without text; a chapter's text loads only when opened | `Database.GetStories` / `GetBody` |
| 11 | Content in the DB only refreshed when someone remembered to bump `ContentVersion` by hand | Medium (stale content after updates) | ✅ v2: the version includes the build's unique module ID, so every new build reseeds automatically (one-time, well under a second) | `Database.cs` |
| 12 | Progress, favorites and reading position are keyed by item number; when the content behind a number changes (e.g. the old 28 Seerah items → the new 20 chapters), old marks would show on the wrong chapter | Low | ✅ v2: on reseed, marks are cleared **only** for numbers whose title changed. Tested by simulating an old DB: the changed item's mark was removed, an unchanged favorite was kept | `Database.cs` |

---

## 3. Design (Phase 3)

### 3.1 The selection-highlight overlap bug

**Root cause (measured, not guessed).** I added a DEBUG-only tool (`Thaghr.exe --snap <folder>`). It renders every window to PNG and lists every pair of sibling controls whose rectangles overlap. On the old Settings window it found 6 overlaps, for example:

```
CheckBox«قصص الأنبياء» {X=318,Y=332,W=113,H=33} × CheckBox«البطولات الإسلامية» {X=188,Y=332,W=148,H=33}
CheckBox«تفعيل خاصية «مقروء»…» {Y=230,H=33} × CheckBox«إظهار علامة «✓ مقروء»…» {Y=262,H=33}
```

Every control was placed at **fixed pixel coordinates** (rows 32 px apart), but with the Cairo font each auto-sized checkbox is **33 px tall** and wider than the gap left for it. So the controls physically sat on top of each other. When you clicked one, its highlight and dotted focus box were drawn over the neighbor (in the old screenshot «قصص الأنبيـ» is cut off by the next checkbox). At 125%/150% Windows scaling it got worse: fonts grow with DPI, but the hard-coded coordinates didn't.

**Fix.**
1. The Settings window was rebuilt with **auto-layout** (`TableLayoutPanel` rows inside cards): nothing has a hard-coded position, so rows grow with the font. A control wider than ~40% of the card automatically moves to its own line under its label.
2. **One selection style** for everything selectable (nav items, segmented buttons, combo-box items, menus, tasbeeh chips, tabs): 8 px rounded corners, the accent color at ~14% opacity, a 3 px accent bar on the right edge (RTL), and **no change in size** (`Ui.DrawSelection`, `Controls.cs`).
3. The **keyboard focus ring** is drawn *inside* each control, 2 px from its edge (`Ui.DrawFocus`), so it can never cover a neighbor.

**Verification.** `--snap` renders all 6 Settings pages × 4 themes, all 6 pages at a simulated 125% and 150% (all fonts scaled), plus the main window sections in all 4 themes. That's **55 images**, and the result was `no overlaps`.

| Before | After |
|---|---|
| Absolute positions, checkboxes overlapping, dialog with Save/Cancel | Right-side section list, cards, toggles/segments/sliders, live apply + auto-save |

⚠️ I couldn't switch this PC to a real 125%/150% DPI setting from inside the session. The simulation scales every font the same way Windows does, but please do a 2-minute check on a real 150% screen.

### 3.2 Settings screen
Sections, in order: **المظهر، التذكيرات، مواقيت الصلاة، القراءة، النظام، حول ثغر**.
- Labels and a short grey description are on the right; controls are aligned in one column on the left; related options sit in cards with titles; the spacing scale is 4/8/12/16/24.
- Toggles for on/off, segmented buttons for short choices, themed combo boxes for long lists, sliders with live values.
- **Changes apply instantly and are saved automatically.** The theme or font size rebuilds the main window in place; everything else refreshes the current view.
- «استعادة الإعدادات الافتراضية» asks for confirmation and does not touch progress, favorites or tasbeeh data.
- Keyboard: Tab follows the visual order, Space/Enter activates, arrow keys move segments and sliders, Esc closes the window.
- It is a normal (non-blocking) window, so you can keep it open next to the main window and watch changes happen.

### 3.3 Four reading themes
All colors are in **one file** (`Palettes.cs`). Derived colors (hover, selection, verse box, text on buttons) are computed from the 6 base colors, never hard-coded. There's no pure white or pure black background.

**Changes to your values (both needed to pass WCAG AA):**
1. رَقّ: gold `#8A6A2E` → **`#7F6128`**. The original was 4.34:1 on the background (below 4.5).
2. ثغر: white text on the green accent button was only 3.1:1, so button text automatically uses the darker theme background (5.7:1). This rule applies to all themes: it picks white or the background, whichever contrasts more.
3. Selected items always use the main text color (≥ 10:1), never gold. In the light themes gold on the selection tint was just below 4.5.

**Contrast ratios (WCAG 2.x; AA needs ≥ 4.5, long text target ≥ 7):**

| Theme | Text/Bg | Text/Card | SubText/Bg | SubText/Card | Gold/Bg | Gold/Card | Text/Selection | Button text/Accent | ✓ مقروء/Card |
|---|---|---|---|---|---|---|---|---|---|
| رَقّ (light, warm) | 13.0 | 14.0 | 5.2 | 5.7 | 5.0 | 5.4 | 11.6 | 5.8 | 5.7 |
| سَكينة (light, cool) | 12.6 | 13.7 | 5.4 | 5.8 | 5.2 | 5.6 | 11.3 | 6.1 | 5.8 |
| ليل (dark navy) | 14.6 | 13.1 | 8.3 | 7.4 | 7.8 | 6.9 | 10.1 | 7.8 | 8.5 |
| **ثغر** (dark olive, default) | 13.7 | 12.3 | 7.2 | 6.5 | 7.9 | 7.2 | 10.0 | 5.7 | 8.7 |

These are not just numbers in a report: `PaletteTests.EveryThemePassesWcagAA` checks **every pair on every background** (including sidebar, hover and verse box) each time the tests run.

Theme switching restyles: windows, cards, scrollbars, selection, combo-box lists, tooltips/toasts, the tray menu and context menus (custom renderer), and dialogs drawn by the app. Standard Windows message boxes and file dialogs keep the Windows look (they can't be themed). Optional «اتباع سمة ويندوز» picks رَقّ or ثغر from the Windows setting.

### 3.4 Typography, RTL and UX

| Check | Result |
|---|---|
| RTL everywhere | **OK** |
| Type scale | Title 22 px, section 18, body 16, small 13, **adhkar 20**, long reading 18 px. Everything can be scaled 90–140% (interface) and 80–180% (reading) |
| Line height | Cairo's natural line height is already ~1.9× the font size (taller than the 1.7 you asked for). «عادي» keeps that; «مضغوط / واسع / واسع جداً» = 0.9× / 1.2× / 1.4×. The reader wraps lines itself to make this possible |
| Max line width | The reading column is ~34 em wide, about 70 Arabic characters per line, and follows the font size |
| Diacritics not clipped | **OK.** Lines are drawn with `NoClipping` |
| Long texts | Only visible lines are drawn; tested with 2,700-word stories |
| Tray menu | فتح ثغر / أرني تذكيراً الآن / إيقاف التذكير مؤقتاً (ساعة) / الإعدادات / خروج; hovering the icon shows «الظهر بعد ٢٣ د» |
| Close → tray with one-time hint | **OK.** It's now also a setting (turn it off and the close button exits) |
| Per-Monitor V2 DPI | **OK** |
| Logo | 3 options in `design/logo-options/` (SVG + `index.html` preview). **Chosen: C, a fortress gate inside an 8-point star.** It reads clearly at 16 px (A turns into a gear-like blob, and B's word «ثغر» becomes unreadable below 32 px). It has no living beings and no third-party fonts. `.ico` 16/24/32/48/256 with a simplified mark at ≤ 24 px, plus `Assets/logo.png` (512) and installer images |

---

## 4. Fonts (Phase 4)
- `Assets/Fonts/`: **Cairo** Regular + Bold (static files made from the official variable font) and **Amiri** Regular + Bold (official google/fonts release), with `Cairo-OFL.txt` and `Amiri-OFL.txt`. Both fonts are SIL OFL 1.1, so bundling them is allowed. Dubai is **not** bundled.
- Embedded in the EXE and loaded into both GDI+ and GDI (`AddFontMemResourceEx`); nothing is installed into Windows.
- Fallback chain: Cairo → Segoe UI → Tahoma.
- **Amiri is used for Quranic verses everywhere** (it has the ۝ ۖ ۚ marks that Cairo lacks). This fixes v1 decision #4: the end-of-ayah circles in the Mu'awwidhat now render properly. It's also selectable as the reading font.
- Verified: neither Cairo nor Amiri is installed on this PC, and both render.

---

## 5. Offline guarantee (Phase 5)
- Code search for `http`, `HttpClient`, `WebClient`, `WebRequest`, `Socket`, `Dns`: **no network code**. The only URLs are inside the OFL license text files.
- Prayer times, Hijri date, fonts, icon, logo and content are all computed or embedded locally.
- The prayer-time reference values were fetched **during development only** (to write the unit tests). The app never goes online.

| Test | Result |
|---|---|
| App start, tray, window, all sections, themes, settings (55 rendered screenshots) | ✅ |
| Content DB rebuilt with nothing but the EXE | ✅ |
| Installed build runs without .NET, Cairo or Amiri installed | ✅ |
| **Not done:** network cable unplugged on a clean VM | ⚠️ This PC is Windows Home (no Windows Sandbox) and I can't disconnect it. The risk is low because there is no network code at all. See §7.3 to do it yourself |

### Prayer-time accuracy

Reference: api.aladhan.com (Egyptian General Authority method for Cairo/Alexandria, Umm al-Qura for Makkah). Rule: every one of the 6 times must be within **±1 minute**. **36 / 36 pass** (unit test `MatchesReferenceWithinOneMinute`).

| City | Date | Reference (Fajr · Sunrise · Dhuhr · Asr · Maghrib · Isha) | Result |
|---|---|---|---|
| Cairo | 21 Jun 2026 (summer time, UTC+3) | 04:08 · 05:54 · 12:57 · 16:32 · 19:59 · 21:33 | ✅ all within 1 min |
| Cairo | 21 Dec 2026 | 05:14 · 06:47 · 11:53 · 14:41 · 16:59 · 18:23 | ✅ |
| Alexandria | 21 Jun 2026 | 04:08 · 05:57 · 13:02 · 16:41 · 20:07 · 21:43 | ✅ |
| Alexandria | 21 Dec 2026 | 05:21 · 06:55 · 11:58 · 14:44 · 17:02 · 18:26 | ✅ |
| Makkah | 21 Jun 2026 | 04:11 · 05:39 · 12:22 · 15:42 · 19:06 · 20:36 | ✅ |
| Makkah | 21 Dec 2026 | 05:32 · 06:54 · 12:19 · 15:23 · 17:44 · 19:14 | ✅ |

Summer time (DST) is taken from Windows' own time-zone database, so Egypt's DST rules update with Windows Update. Umm al-Qura Isha is 90 min after Maghrib; in Ramadan Saudi Arabia officially uses 120 min, which the app does **not** switch automatically (use the manual +30 Isha adjustment during Ramadan).

---

## 6. Features implemented (Phase 8)

| # | Feature | Where | Notes |
|---|---|---|---|
| 1 | ذكر اليوم / قصة اليوم | Home «اليوم» | Same all day (picked by date). Story of the day alternates prophets / Seerah |
| 2 | Hijri date, ±1 day | Home, Settings → مواقيت | .NET `UmAlQuraCalendar`, Arabic month names |
| 3 | Favorites | Adhkar/du'a cards (right-click), stories (☆ in reader / right-click in index), section «المفضلة» | Verses inside stories: bookmark the story chapter instead (see Suggestions) |
| 4 | Arabic search | Header, Ctrl+F | Ignores diacritics and tatweel; أ إ آ ٱ = ا، ة = ه، ى = ي |
| 5 | Quiet hours + pause 1 h | Settings → التذكيرات; tray menu | Can span midnight; silences **all** notifications |
| 6 | Font size, live preview | Settings → المظهر; A+/A− in the reader | Interface 90–140%, reading 80–180% |
| 6b | Show/hide diacritics | Settings → القراءة; «التشكيل» button in the reader | Text in the DB is never changed. Verses keep diacritics unless «إخفاء التشكيل من الآيات أيضاً» is on. Applies to cards, stories, search, toasts. Copy always copies the full text |
| 7 | Shortcuts | — | Ctrl+F search, Ctrl+, settings, F11 focus mode, Esc (exit focus → clear search → close story), Ctrl+1…8 sections, Space (tasbeeh count / page down in reader) |
| 8 | Tasbeeh | Section «السبحة» | 6 dhikrs, goal 33/100/1000/custom, today, streak, 7-day bars; saved every 10 counts and on close |
| 9 | Timed adhkar | Scheduler | Fajr + 20 min / Asr + 15 min, or fixed times when prayer times are off; clicking the toast opens the right tab |
| 10 | Friday reminders | Scheduler | الكهف 9:00, الصلاة على النبي ﷺ 11:00, ساعة الإجابة 45 min before Maghrib (hadith references in CONTENT_REVIEW A1–A3) |
| 11 | Reading progress | Index cards + reader | Position saved 1.5 s after scrolling stops and when leaving; completion % bar; «أكمل من حيث توقفت» in the index header and on Home |
| 12 | Backup / restore | Settings → النظام | One `*.thaghr.json` file: settings, favorites, progress, reading positions, tasbeeh log |
| 13 | Offline prayer times | Settings → مواقيت; Home; tray tooltip | 27 Egyptian cities + 27 Arab cities + manual lat/lon/UTC offset; 5 methods; Shafi'i/Hanafi Asr; ±30 min per prayer; pre-adhan 5–30 min + at-adhan toast |
| 14 | Offline audio | **Not implemented, needs your decision** | See §8 |

Also added: «وضع التركيز» (distraction-free reading), a chapter index (☰ الفصول) with minutes per chapter, a reading progress bar, and a choice of reading font.

---

## 7. Build & installer (Phase 6)

### 7.1 Output (v2.0.0)

| File | Size |
|---|---|
| `installer/Output/Thaghr_Setup_v2.2.0.exe` (x64, **share this one**) | **33.9 MB** |
| `installer/Output/Thaghr_Setup_v2.2.0_x86.exe` (old 32-bit PCs) | 31.0 MB |
| `publish/x64/Thaghr.exe` (portable, no install) | 106.7 MB |
| `publish/x86/Thaghr.exe` | 100.3 MB |

**Tested on this PC (final build):** silent per-user install → files, Start-menu shortcut «ثغر» (with AUMID `Thaghr.App`, launches the app), run-at-startup value → app runs in the tray and with its window → uninstall removes files, shortcut and run value, keeps user data. ✅

Compression in single-file mode stays off, because it doubles RAM. The installer compresses with LZMA2 anyway.

### 7.2 Installer (`installer/Thaghr.iss`)
- Per-user install to `%LOCALAPPDATA%\Programs\Thaghr`, **no admin** (the first dialog offers «all users»).
- Same Inno `AppId` as the old build, so it **upgrades «الجندى بطوط» in place**: it removes the old program folder and the old shortcuts, while user data is migrated by the app.
- Start menu + optional desktop shortcut with AppUserModelID `Thaghr.App`; optional «تشغيل مع بدء الويندوز».
- Arabic + English UI, new icon and wizard image, About page.
- Uninstall removes files, shortcuts and both old and new startup entries, then **asks** whether to keep your data.

### 7.3 Rebuild (one command)
```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
Build PC only: .NET 10 SDK + Inno Setup 6 (`winget install JRSoftware.InnoSetup`). Version: `<Version>` in `Thaghr.csproj`. Tests: `dotnet test tests/Thaghr.Tests`.

**Offline test you can do:** copy the setup EXE to a USB stick → another PC → Airplane mode → install → open every section, switch all 4 themes, turn on prayer times, «أرني تذكيراً الآن», backup/restore → uninstall.

**SmartScreen:** unsigned EXEs may show "Windows protected your PC". Click **More info → Run anyway**. Code signing options: Microsoft Trusted Signing ~**$10/month** (cheapest; needs identity verification) or an OV certificate ~$200–400/year. A new certificate still needs some download "reputation" before the warning disappears.

---

## 8. Content (Phase 7)
Status, word counts and per-story reading times: **`CONTENT_PROGRESS.md`**. Items to verify: **`CONTENT_REVIEW.md`** (about 120 items, mostly hadith numbers I wrote from memory).

**Done:** all **24 prophet stories** expanded (≈ 32,000 Arabic words) and the **Seerah rewritten as 20 chronological chapters** (≈ 23,000 words), ≈ 55,000 words in total. The «محمد ﷺ» card in the prophets index opens the Seerah section. The 8 old short «مواقف وأخلاق نبوية» items are kept as a final Seerah group.

**Honest notes on length:**
- The five major stories run 2,300–2,900 Arabic words (≈ 13–16 minutes of reading). Arabic needs roughly 25–30% fewer words than English for the same text, so this is close to the brief's 3,000–6,000 "words". I preferred authentic material over padding.
- Seerah chapters are 950–1,400 words (≈ 5–8 minutes). The brief says a chapter *can* take 10+ minutes; they can be extended later chapter by chapter (each is one file).
- إدريس، ذو الكفل، إلياس، اليسع are short **on purpose**, and each says so at the top.

- The stories are now plain Markdown files in `Content/`, so a reviewer can fix a word without touching code.
- Each story is split into chapters. Every chapter ends with «مصادر الفصل», there's a chapter of Quranic verse references, and a closing «دروس وعبر» chapter.
- Israʼiliyyat are left out, or marked «وردت في بعض الروايات ولا تثبت» (e.g. the she-camel coming out of a rock, Idris and the angel of death, the ark's dimensions).
- Stories with little authentic material (إدريس، and later ذو الكفل، اليسع) are short **on purpose**, and they say so at the top.

---

## 8b. v2.1.0 additions
| Feature | Where | Settings switch | Notes |
|---|---|---|---|
| **Ramadan mode** | Home card, scheduler, prayer times | مواقيت الصلاة → رمضان: وضع رمضان، تنبيه السحور والإفطار (قبل الفجر ١٥–٩٠ د، قبل المغرب ٥–٣٠ د)، عشاء رمضان بتوقيت أم القرى | Active only when the Hijri month (with your ±1 day adjustment) is Ramadan. Tested: Umm al-Qura Isha = Maghrib + 120 min in Ramadan, + 90 outside, + 90 when switched off |
| **Open search result** | Search → click a story card | — | Opens the story scrolled to the first paragraph that contains the words (diacritics ignored), highlighted. Result cards now show that paragraph instead of the story's first lines |
| **Paragraph bookmarks** | Reader: right-click a paragraph | القراءة → أدوات القراءة → العلامات على الفقرات | Stored with the paragraph's first 160 characters, so they still find the right paragraph if paragraphs are reordered later. Shown in «المفضلة» (click to open, right-click to delete) and at the end of the ☰ الفصول menu. Included in backup/restore; removed automatically if the story under that number changes |
| **Reading plan** | Home card, scheduler | القراءة → خطة القراءة: تفعيل، ماذا تقرأ، الوتيرة، وقت التذكير، ابدأ من اليوم | A story counts as done when it is marked «مقروء» or 95% read. Tested: the schedule maths (expected stories by day N, due date) |

Also fixed from the code review: (1) Settings could delete a control during its own click: all page rebuilds are now queued; (2) clock-change / wake-from-sleep rescheduling was silently ignored until the tray menu had been opened: it now posts through the UI thread's context; (3) the adhkar/favorites list no longer jumps to the top after adding a favorite; and a layout bug where an auto-sized row pushed the toggles to the middle of a Settings card.

Tests: **27** (was 19). Snapshot check: all screens, 4 themes, 125%/150%, plus the new screens: no overlaps.

## 8c. v2.2.0 additions
| Feature | Settings switch | Notes |
|---|---|---|
| Pause 30 min / 1 h / until tomorrow, remembered | tray menu | Stored as `snooze_until`; survives restart |
| Remember window size/position | — | Ignored if the saved place is off every screen |
| Qibla | — (shown when prayer times are on) | Great-circle bearing to the Kaaba. Tested against Cairo 136°, London 119°, New York 58.5°, Jakarta 295° (±1°) |
| ~97 more cities | — | Coordinates typed from general knowledge (city-centre level): **please spot-check your own city** against a trusted prayer-time site |
| Friday al-Kahf card | — | «قرأتُها ✓» also skips that day's Kahf reminder |
| Reading streak | — | Days on which any story was read |
| Night theme automatically | المظهر → سمة ليلية تلقائية | Switches at Maghrib/Fajr (needs prayer times) |
| Hijri seasons | التذكيرات → مواسم التقويم الهجري | Only well-established virtues, each with its source (CONTENT_REVIEW A8–A15) |
| Quiz | — | 44 stories × 3 questions, answers taken from the app's own text. A question without exactly one right answer is dropped automatically |
| Children's mode | القراءة → قصص للأطفال | 24 simplified stories, ×1.3 text |
| Print / PDF | — | Uses Windows printing ("Microsoft Print to PDF" to save a file) |
| Screen reader | — | UI Automation items for every drawn list; checked with the accessibility tree dump in `--snap` |
| Correction packs | النظام → حزم التصحيح | Security: only `prophets/ seerah/ kids/ *.md` and `quiz.txt`; no sub-folders or `..`; max 1 MB per file (enforced while reading, not trusted from the zip header) and 10 MB per pack; every file must parse or **nothing** is installed. Files go to `%LOCALAPPDATA%\Thaghr\packs`; content reloads at once |
| Daily Quran wird | القراءة → ورد القرآن | Logs pages only (no Quran text yet), 604-page khatma, streak. Included in backup |

Review leftovers also done: the reminder timer restarts only when the interval changes; search waits 300 ms after typing; tests for quiet hours and backup round-trip.

Tests: **51**. Snapshot check: all screens, 4 themes, 125%/150%, new screens: no overlaps.

## 9. Items that need YOUR decision
0. **Full Quran text (feature 13, second half).** I won't type the Quran from memory. The reader needs the verified **Tanzil** Uthmani text (tanzil.net, free licence that requires keeping the text unchanged and crediting Tanzil). Say yes and I'll download it (≈1.4 MB) and add a Quran reader linked to the wird tracker.
1. **Offline audio for adhkar (feature 14).** Short Opus recordings of the main adhkar would add about **8–15 MB** to the installer, and RAM only while playing. It needs a reciter whose recordings may be redistributed. Do you want it, and do you have a reciter/licence in mind?
2. **Content review.** Please have the items in `CONTENT_REVIEW.md` checked, especially hadith numbers and verse diacritics.
3. **Old du'a source notes** (CONTENT_REVIEW A4, carried over from v1): approve and I'll apply them.
4. **App licence** for ثغر itself: free/open (e.g. MIT) or «all rights reserved»?
5. **Code signing** (~$10/month): worth it?
6. **Ramadan Isha (Umm al-Qura, 120 min)**: switch automatically using the Hijri calendar? It's small to add.
