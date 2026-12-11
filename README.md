# ثغر (Thaghr)

> «اذكر ربك وكن على ثغرك»

**ثغر** is a calm, lightweight Windows companion for remembrance. In Arabic, a *thaghr* is a frontier post guarded by a vigilant soldier. The app sits quietly next to the clock, reminds you of Allah at a gentle pace, and gives you well-sourced reading when you have time.

It works **100% offline**: no internet, no accounts, no telemetry. Everything (content, fonts, prayer-time maths) is inside one EXE.

## Features

- **اليوم (Home):** Hijri date, today's prayer times with "next prayer in…", ذكر اليوم, قصة اليوم, «أكمل من حيث توقفت», today's tasbeeh.
- **الأذكار والأدعية:** morning, evening, after prayer, sleep, waking, and categorized du'as with sources. Right-click → copy or add to favorites.
- **Long reading:** stories of the prophets and messengers, the Seerah, Islamic history and companions. Chapters (☰ الفصول), reading time, saved position, completion %, focus mode (F11), and a choice of reading font (Cairo / Amiri).
- **Quiet reminders** every 5/10/15/30/60 min or a custom interval. You choose the categories, quiet hours, an optional sound, and can pause for 30 minutes, 1 hour or until tomorrow morning from the tray (remembered across restarts).
- **Offline prayer times:** about 150 cities (Egypt, the Arab world, Turkey, South Asia, Europe, the Americas) or manual coordinates, 5 calculation methods (default: Egyptian General Authority of Survey), Shafi'i/Hanafi Asr, per-prayer minute adjustments, reminders before and at adhan.
- **Timed adhkar** after Fajr and Asr, and **Friday reminders** (al-Kahf, salawat, the hour of response).
- **Tasbeeh:** daily goal, streak, 7-day history. Click or press Space to count.
- **Ramadan mode** (automatic in Ramadan only): iftar and suhoor countdown on Home, gentle suhoor/iftar reminders, and Umm al-Qura's 120-minute Isha.
- **Weekly reading plan:** one story every day / 2 days / 3 days / week, from the prophets, the Seerah or both, with a Home card ("next story", progress, ahead/behind) and a reminder that opens the story.
- **Paragraph bookmarks:** right-click any paragraph → «ضع علامة». Bookmarks appear in «المفضلة» and in the chapters menu, and open exactly at that paragraph.
- **Search opens the story at the matching paragraph** (highlighted).
- **Qibla direction** for your city: on Home and as a compass in Settings → مواقيت الصلاة.
- **Friday card:** "Did you read al-Kahf today?" with a ✓ that also silences the Kahf reminder.
- **Hijri seasons** (optional): the ten days of Dhul-Hijjah, Arafah, Eid, Ashura/Tasu'a and the white days, each with its hadith source, on Home and as a reminder the evening before.
- **Daily Quran wird tracker** (optional): you read from your own mushaf and log pages with one click; the card shows today's pages, your page in the khatma (of 604), days left and your streak.
- **Reading streak** on Home, **night theme switching automatically** at dusk and dawn (optional), and the **window remembers its size and position**.
- **Quiz after each story** («✎ اختبر نفسك», 3 questions for each prophet and each Seerah chapter).
- **Children's mode** (optional): «قصص للأطفال», 24 simplified prophet stories in larger text, each ending with «ماذا نتعلّم؟».
- **Print / save as PDF** a chapter or a whole story (🖨 in the reader).
- **Screen-reader support:** every drawn list (Home, story index, reader, adhkar) exposes its items to Narrator/NVDA; ↑/↓ moves item by item and Enter opens.
- **Correction packs:** a reviewer can send one `.thaghr-pack` file (a zip of corrected story files and/or `quiz.txt`). Settings → النظام → «استيراد حزمة تصحيح…» checks the whole pack before installing it, and «إزالة كل التصحيحات» returns to the original text.
- **Show / hide diacritics.** The original text is never changed, and Quranic verses keep their diacritics by default.
- **Arabic search** that ignores diacritics and أ/إ/آ، ة/ه، ى/ي differences.
- **4 reading themes:** رَقّ (warm light), سَكينة (cool light), ليل (navy), **ثغر** (olive, default). All pass WCAG AA contrast.
- **Backup / restore** of settings, favorites, progress and tasbeeh in one file.
- Fully right-to-left, keyboard friendly (Ctrl+F, Ctrl+,, F11, Esc, Ctrl+1…8), sharp on high-DPI screens.

## System requirements

- Windows 10 version 1809 or newer, or Windows 11 (x64; an x86 build is also provided).
- Nothing else: .NET and the fonts are inside the app.
- About 10 MB of RAM in the tray, about 60 MB with the window open, and ~0% CPU when idle.

## Install

Download the latest installer from the [download page](https://amirsakrgh.github.io/thaghr/) or from [GitHub Releases](https://github.com/amirsakrGH/thaghr/releases/latest).

1. Run `Thaghr_Setup_v2.2.1.exe` (no administrator rights needed).
2. If Windows shows **"Windows protected your PC"**, click **More info → Run anyway**. This appears because the installer isn't code-signed yet.
3. Choose the optional desktop shortcut or «تشغيل مع بدء الويندوز».

Your data is stored only on your PC in `%LOCALAPPDATA%\Thaghr\`. When you uninstall, you're asked whether to keep it. Upgrading from «الجندى بطوط» keeps your settings, favorites and progress automatically.

## Build from source

Requirements on the build PC: [.NET 10 SDK](https://dotnet.microsoft.com/download) and Inno Setup 6 (`winget install JRSoftware.InnoSetup`).

```powershell
# clean → publish (x64 + x86, self-contained single EXE) → installers → prints paths and sizes
powershell -ExecutionPolicy Bypass -File build.ps1
```

| Command | What it does |
|---|---|
| `dotnet build` | Debug build |
| `dotnet test tests/Thaghr.Tests` | 51 unit tests (prayer times, Qibla, diacritics, search, theme contrast, quiet hours, backup round-trip, Hijri events, quiz, correction packs) |
| `bin\Debug\net10.0-windows\Thaghr.exe --snap <folder>` | Dev only: renders every screen in every theme to PNG and reports overlapping controls |
| `bin\Debug\net10.0-windows\Thaghr.exe --make-icon <projectDir>` | Dev only: regenerates `Assets/app.ico`, `Assets/logo.png` and the installer images from `Logo.cs` |

The version number is `<Version>` in `Thaghr.csproj`. The output goes to `installer/Output/Thaghr_Setup_vX.Y.Z.exe`.

## Content and sources

Content comes only from trusted Ahl al-Sunnah sources: the Quran and the tafsirs of Ibn Kathir, al-Tabari and al-Sa'di; Sahih al-Bukhari, Sahih Muslim and the Sunan; Ibn Kathir's *Qisas al-Anbiya* and *al-Bidaya wal-Nihaya*; *al-Raheeq al-Makhtum*, Ibn Hisham, *Zad al-Ma'ad*; and Hisn al-Muslim for adhkar. Every story ends with its sources.

The long stories are plain Markdown files in [`Content/`](Content/), so a reviewer can correct them without programming. Progress is in [CONTENT_PROGRESS.md](CONTENT_PROGRESS.md), and items awaiting a scholar's check are in [CONTENT_REVIEW.md](CONTENT_REVIEW.md).

## Project files

- [REVIEW_REPORT.md](REVIEW_REPORT.md): full technical review (security, design, themes, tests, installer).
- [SUGGESTIONS.md](SUGGESTIONS.md): ideas for later versions.
- [design/logo-options/](design/logo-options/): the three logo concepts (open `index.html`).

## Licences

- Fonts: **Cairo** and **Amiri**, both SIL Open Font License 1.1 (`Assets/Fonts/*-OFL.txt`).
- App code: [MIT License](LICENSE), © 2026 Amir Sakr.
