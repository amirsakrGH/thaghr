# SUGGESTIONS — ideas for after v2.0.0

Ratings: **Value** (high / medium / low) · **Effort** (S / M / L) · **RAM/CPU impact**.
Already done in v2.0.0 and left out here: prayer times, timed adhkar, Friday reminders, Hijri date, ذكر/قصة اليوم, quiet hours, favorites, diacritics toggle, tasbeeh goal/streak, backup/restore, shortcuts, focus mode, 4 themes, chapters and reading progress.

## ⚡ Quick wins

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **Ramadan mode**: Umm al-Qura Isha +30 min automatically, a suhoor/iftar countdown on Home | High | S | none | Hijri month is already computed |
| **Open a search result** (jump to the story chapter that matched) | High | S | none | Today search shows cards only |
| **Bookmark a single verse / paragraph** inside a story | Medium | S–M | none | Store (section, ord, block index) |
| **Pause options**: 30 min / until tomorrow, remembered across restart | Medium | S | none | Extends the existing 1-hour pause |
| **Screen-reader labels** for custom-drawn cards (UI Automation) | Medium | M | none | Settings controls already have names; the drawn lists don't expose items yet |
| **Remember window size/position** | Medium | S | none | |
| **Export a story chapter to PDF / print** | Low | S | none | Windows "Microsoft Print to PDF" |

## 🛠 Medium features

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **Weekly reading plan**: e.g. one prophet story per week with gentle reminders | High | M | none | Builds on progress tracking |
| **Native Windows notifications** (Action Center) as an option | Medium | M | none | The installer already sets the AppUserModelID shortcut |
| **Qibla direction** for the selected city (static compass card) | Medium | S | none | Pure maths, offline |
| **More cities** (all Egyptian centers, Gulf and Maghreb cities) | Medium | S | +a few KB | Data only |
| **Quiz cards** after each story (3 questions, answers from the text) | Medium | M | none | Good for students; content must be reviewed |
| **Hijri events calendar** (Ramadan, Dhul-Hijjah days, Ashura) with reminders | Medium | M | none | Only well-established virtues with sources |

## 🏗 Big features

| Idea | Value | Effort | RAM/CPU | Notes |
|---|---|---|---|---|
| **Offline audio for short adhkar** | Medium | L | +8–15 MB disk; RAM only while playing | Needs a reciter whose recordings may be redistributed — **your decision** |
| **Full Quran text with Hafs Uthmani font** and a daily wird tracker | High | L | +2–4 MB disk | Must use a verified source text (e.g. Tanzil, with its licence) |
| **Content packs** (download-free: import a `.thaghr-pack` file) so reviewers can ship corrections without a new build | Medium | M | none | Markdown loader already exists |
| **Code signing + automatic release build** | Medium | M | none | Removes SmartScreen warning; ~$10/month |

## Top 3 recommended next
1. **Finish and review the content.** Have a teacher check `CONTENT_REVIEW.md`, then complete the remaining stories and the Seerah.
2. **Ramadan mode + open-search-result.** Small changes that make daily use much smoother.
3. **Weekly reading plan.** It turns the long stories into a habit, and the reading-progress features are already in place.
