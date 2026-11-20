# SUGGESTIONS — feature ideas for الجندى بطوط

Ratings: **Value** (high/medium/low) · **Effort** (S/M/L) · **RAM/CPU impact**.
Already done today: in-app search that ignores diacritics ✅, favorites ✅, reading-progress tracking ✅, adjustable reader font size ✅, pause notifications 1 h ✅, tasbeeh counter ✅. These are left out below.

## ⚡ Quick wins

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **«ذكر اليوم» / «قصة اليوم» card** on the adhkar screen | High | S | none | Pick by date (`DayOfYear % count`) so it's the same all day |
| **Hijri date** in the header | High | S | none | Built into .NET: `UmAlQuraCalendar`, no internet |
| **Quiet hours** (e.g. 23:00–07:00 and work hours, no reminders) | High | S | none | Two time pickers + one check in `OnTick` |
| **Friday reminders** (سورة الكهف، الصلاة على النبي ﷺ) | High | S | none | Add Friday-only rows to the reminder pool |
| **Pause options** 30 min / 1 h / until tomorrow + remember across restart | Medium | S | none | Extend the existing snooze item |
| **Keyboard shortcuts** (Ctrl+F search, Ctrl+1..6 sections, Space = tasbeeh, ←/→ next chapter) | Medium | S | none | Accessibility too |
| **Screen-reader labels** (`AccessibleName` on custom-drawn views) | Medium | S | none | Custom-drawn controls are currently silent to screen readers |
| **Export/import settings & favorites** (one `.json` file) | Medium | S | none | Good for moving PCs |
| **Split long prophet stories** into 2–3 parts | Medium | S | none | See REVIEW_REPORT §7 |

## 🛠 Medium features

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **Offline prayer times by city** + adhan-time reminder (text only) | **High** | M | tiny (one calculation per day) | Standard astronomical formulas (Egyptian General Authority / Umm al-Qura methods); ship a small city list with coordinates |
| **Morning/evening adhkar reminder after Fajr / after Asr** | High | M (S after prayer times) | none | Builds on prayer times |
| **Tasbeeh daily goal + streak** | Medium | S–M | none | One `daily_counts` table |
| **Reading mode** (full-screen, distraction-free, F11) | Medium | S–M | none | Reader already exists; hide sidebar/header |
| **Quran-quality font for verses** (Amiri Quran, OFL) | Medium | M | +1 MB disk | Fixes the ۝ marker look |
| **"Continue reading"** button on startup | Medium | S | none | `LastOrd` is already stored |

## 🏗 Big features

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **Optional offline audio for short adhkar** | Medium | L | +5–40 MB disk; RAM only while playing | Opus files, opt-in download *of the installer variant*, never online |
| **«بطوط» mascot** with small motivational animations | Medium (fun, good for younger users) | M–L | low if vector (GDI+ paths), avoid GIFs | Should appear only in the toast / on milestones so it stays calm |
| **Windows native notifications** (Action Center) instead of the custom popup | Low–Medium | M | none | The current popup is already quiet and works everywhere; native toasts would need the AUMID shortcut (installer already creates it) |
| **Content editor/pack system** (JSON packs instead of C# data files) | Medium | L | none | Lets a reviewer fix content without recompiling |
| **Code signing + auto-built releases** | Medium | M | none | Removes SmartScreen warning; ~$10/month (Trusted Signing) |

## Top 3 recommended next
1. **Offline prayer times + after-Fajr/Asr adhkar reminders.** The biggest real-life value, and almost no RAM.
2. **Hijri date + «ذكر اليوم» card + Friday reminders.** Three small things that make the app feel alive every day.
3. **Quiet hours + keyboard shortcuts/screen-reader labels.** Respectful notifications and accessibility.
