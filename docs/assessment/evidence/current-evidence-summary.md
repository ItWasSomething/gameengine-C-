# Current verification evidence — 30 November 2026 (C.P6)

| Evidence | Result | What it shows |
|---|---|---|
| automated-checks-2026-11-30.txt | 40 passed, 0 failed; exit 0 | The 33 earlier unit/database/HTTP/OAuth cases plus HTTP15–HTTP20 (ratings, reports, admin queue, cascade delete) and DB03 (schema upgrade, CHECK constraint) |
| schema-upgrade-2026-11-30.txt | Browse, rate and report all succeed on a database created by v2 | Existing sites gain the new tables on start-up (UPG01) |
| force-origin-2026-11-30.txt | OAuth callback = Netlify address; cookie Secure | The planned proxy deployment won't break GitHub sign-in (ORIG01) |
| before-metrics.json / after-metrics.json | Tap targets 28 → 44 px; body 15 → 16 px; captions 11 → 12 px; no overflow; 0 exceptions | Feedback F05 and F12 measurably fixed (UI01) |
| client-build-2026-11-30.txt | TypeScript + Vite build passed; exit 0 | v3 client compiles and bundles |
| client-lint-2026-11-30.txt | Exit 0, 15 warnings | Same count as v2; none introduced |
| ../figures/feedback/ | 9 before + 12 after screenshots from identical seeded data | Visual before/after for every accepted feedback item |
| Live site checks (LIVE01–02) | Pages, API and GitHub redirect over the public tunnel address | The deployed site works end to end up to GitHub's sign-in page |
| Editor package (ED01–03) | Editor ran unzipped outside the repo; a game from the bundled player ran; release asset checksum matches | The downloadable editor works without the SDK or source code |

Earlier logs (9–18 November) are kept unchanged for comparison, including the 18 November restricted-environment failure log (19 passed, 14 failed) and its unrestricted rerun (33 passed).

Human evidence (design review rounds 1 and 2, user acceptance session 1) is recorded in the review section from the learner's account of the sessions; no reviewer wording, timings or scores were added beyond what the learner reported.
