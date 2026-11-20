# CONTENT_PROGRESS — expanded stories

Long stories live in `Content/prophets/*.md` and `Content/seerah/*.md` (format explained in `ContentFiles.cs`).
When a prophet's file exists, it **replaces** the old short version in the app. Until then the old short version is shown, so nothing is ever missing.
The Seerah switches to the new chapters only when **all 20** exist (so the section is never half old, half new). **All 20 now exist, so the app shows the new Seerah.** The 8 short «مواقف وأخلاق نبوية» items are kept as an extra group at the end.

Word counts are Arabic words, without the header. Arabic needs fewer words than English for the same content (about 1 Arabic word for 1.3 English words), so 2,500 Arabic words is roughly 12–15 minutes of careful reading.

## Prophets and Messengers (25)

| # | Prophet | Status | Words | Chapters | Batch |
|---|---|---|---|---|---|
| 1 | آدم | ✅ done | | 12 | 1 |
| 2 | إدريس | ✅ done (short on purpose: little authentic material) | | 7 | 1 |
| 3 | نوح | ✅ done | | 16 | 1 |
| 4 | هود | ✅ done | | 8 | 1 |
| 5 | صالح | ✅ done | | 9 | 1 |
| 6 | إبراهيم | ✅ done | | | 2 |
| 7 | لوط | ✅ done | | | 2 |
| 8 | إسماعيل | ✅ done | | | 2 |
| 9 | إسحاق | ✅ done | | | 2 |
| 10 | يعقوب | ✅ done | | | 3 |
| 11 | يوسف | ✅ done | | | 3 |
| 12 | أيوب | ✅ done | | | 3 |
| 13 | شعيب | ✅ done | | | 3 |
| 14 | موسى | ✅ done | | | 4 |
| 15 | هارون | ✅ done | | | 4 |
| 16 | ذو الكفل | ✅ done (short on purpose) | | | 4 |
| 17 | داود | ✅ done | | | 5 |
| 18 | سليمان | ✅ done | | | 5 |
| 19 | إلياس | ✅ done (short on purpose) | | | 5 |
| 20 | اليسع | ✅ done (short on purpose) | | | 5 |
| 21 | يونس | ✅ done | | | 6 |
| 22 | زكريا | ✅ done | | | 6 |
| 23 | يحيى | ✅ done | | | 6 |
| 24 | عيسى | ✅ done | | | 6 |
| 25 | محمد ﷺ | ✅ the card opens the Seerah section | — | — | — |

## Seerah (20 chapters)

| # | Chapter | Status |
|---|---|---|
| 1 | النسب والمولد | ✅ written |
| 2 | الطفولة والشباب | ✅ written |
| 3 | الزواج من خديجة | ✅ written |
| 4 | البعثة | ✅ written |
| 5 | الدعوة السرية والجهرية | ✅ written |
| 6 | الهجرة إلى الحبشة | ✅ written |
| 7 | عام الحزن والطائف | ✅ written |
| 8 | الإسراء والمعراج | ✅ written |
| 9 | بيعتا العقبة | ✅ written |
| 10 | الهجرة | ✅ written |
| 11 | بناء الدولة في المدينة | ✅ written |
| 12 | بدر | ✅ written |
| 13 | أحد | ✅ written |
| 14 | الخندق | ✅ written |
| 15 | الحديبية | ✅ written |
| 16 | خيبر | ✅ written |
| 17 | فتح مكة | ✅ written |
| 18 | حنين وتبوك | ✅ written |
| 19 | حجة الوداع | ✅ written |
| 20 | الوفاة | ✅ written |

## Measured word counts

Regenerate with: `Get-ChildItem Content -Recurse -Filter *.md` (or the bash loop in the report).

<!-- counts filled in at each commit -->

| File | Title | Words | Chapters | Reading time |
|---|---|---|---|---|
| Content/prophets/01-adam.md | آدم | 2,272 | 12 | ~13 min |
| Content/prophets/02-idris.md | إدريس | 716 | 7 | ~4 min |
| Content/prophets/03-nuh.md | نوح | 2,718 | 16 | ~15 min |
| Content/prophets/04-hud.md | هود | 1,277 | 8 | ~7 min |
| Content/prophets/05-salih.md | صالح | 1,287 | 9 | ~7 min |
| Content/prophets/06-ibrahim.md | إبراهيم | 2,926 | 16 | ~16 min |
| Content/prophets/07-lut.md | لوط | 1,317 | 9 | ~7 min |
| Content/prophets/08-ismail.md | إسماعيل | 933 | 8 | ~5 min |
| Content/prophets/09-ishaq.md | إسحاق | 802 | 7 | ~4 min |
| Content/prophets/10-yaqub.md | يعقوب | 944 | 8 | ~5 min |
| Content/prophets/11-yusuf.md | يوسف | 2,686 | 17 | ~15 min |
| Content/prophets/12-ayyub.md | أيوب | 917 | 8 | ~5 min |
| Content/prophets/13-shuayb.md | شعيب | 1,131 | 8 | ~6 min |
| Content/prophets/14-musa.md | موسى | 2,881 | 17 | ~16 min |
| Content/prophets/15-harun.md | هارون | 792 | 7 | ~4 min |
| Content/prophets/16-dhulkifl.md | ذو الكفل | 433 | 6 | ~2 min |
| Content/prophets/17-dawud.md | داود | 1,070 | 9 | ~6 min |
| Content/prophets/18-sulayman.md | سليمان | 1,343 | 10 | ~7 min |
| Content/prophets/19-ilyas.md | إلياس | 484 | 7 | ~3 min |
| Content/prophets/20-alyasa.md | اليسع | 265 | 5 | ~1 min |
| Content/prophets/21-yunus.md | يونس | 919 | 8 | ~5 min |
| Content/prophets/22-zakariya.md | زكريا | 794 | 7 | ~4 min |
| Content/prophets/23-yahya.md | يحيى | 767 | 8 | ~4 min |
| Content/prophets/24-isa.md | عيسى | 2,322 | 15 | ~13 min |
| Content/seerah/01-nasab-mawlid.md | النسب والمولد | 1,381 | 8 | ~8 min |
| Content/seerah/02-tufula-shabab.md | الطفولة والشباب | 952 | 8 | ~5 min |
| Content/seerah/03-khadija.md | الزواج من خديجة | 888 | 6 | ~5 min |
| Content/seerah/04-bitha.md | البعثة | 1,004 | 9 | ~6 min |
| Content/seerah/05-dawa.md | الدعوة السرية والجهرية | 1,100 | 6 | ~6 min |
| Content/seerah/06-habasha.md | الهجرة إلى الحبشة | 1,191 | 9 | ~7 min |
| Content/seerah/07-huzn-taif.md | عام الحزن والطائف | 1,081 | 9 | ~6 min |
| Content/seerah/08-isra-miraj.md | الإسراء والمعراج | 1,120 | 9 | ~6 min |
| Content/seerah/09-aqaba.md | بيعتا العقبة | 1,052 | 7 | ~6 min |
| Content/seerah/10-hijra.md | الهجرة | 1,339 | 8 | ~7 min |
| Content/seerah/11-dawla.md | بناء الدولة في المدينة | 952 | 8 | ~5 min |
| Content/seerah/12-badr.md | غزوة بدر الكبرى | 1,283 | 9 | ~7 min |
| Content/seerah/13-uhud.md | غزوة أحد | 1,320 | 10 | ~7 min |
| Content/seerah/14-khandaq.md | غزوة الخندق (الأحزاب) | 1,167 | 8 | ~6 min |
| Content/seerah/15-hudaybiya.md | صلح الحديبية | 1,278 | 11 | ~7 min |
| Content/seerah/16-khaybar.md | خيبر وعمرة القضاء | 1,078 | 9 | ~6 min |
| Content/seerah/17-fath.md | فتح مكة | 1,331 | 11 | ~7 min |
| Content/seerah/18-hunayn-tabuk.md | حنين وتبوك | 1,255 | 8 | ~7 min |
| Content/seerah/19-wada.md | حجة الوداع | 979 | 8 | ~5 min |
| Content/seerah/20-wafat.md | الوفاة | 1,517 | 9 | ~8 min |
