# Aim C — Evaluation of the design, development and refinement (BC.D2)

Version 3, 30 November 2026. This evaluates MyEngine Games against the requirements and KPIs in the proposal, using evidence from development, automated testing, two rounds of design review, the user session and the live deployment. It also judges how well the process worked, not just the product.

## Did the solution meet the requirements? (BC.D2)

| Requirement | Evidence | Judgement |
|---|---|---|
| FR01 Browse and discover | HTTP05; user session (both users found named games by search and tag); v3 adds ratings on cards and "Top rated" (HTTP17) | **Met.** The core journey works for real users; v3 gives players a reason to choose one game over another. |
| FR02 Account identity | OAUTH01–05 through the real middleware; LIVE02: the live site redirects to GitHub with the registered app and callback | **Met.** Configured live with a real GitHub OAuth app. A recorded end-to-end sign-in by a user on the live address would complete the evidence. |
| FR03 Publish a game | HTTP04, OAUTH01; v3 form simplified (F01, F09) | **Met technically.** The publishing experience was criticised in review and has been improved, but no user has yet published through the v3 form. |
| FR04 Owner-only management | HTTP06; user session (edit own game) | **Met.** |
| FR05 Versioned downloads | HTTP09–10; user session; v3 "Newest/Older" (F11) | **Met.** The confusion about which version to download was a real usability gap the API tests could never have found. |
| FR06–FR08 Images, community, profiles | HTTP11 (likes); user session (like and comment); source review | **Mostly met.** Likes and comments were used successfully. Screenshot reordering and profile limits have no dedicated tests. |
| FR09 Editor publishing | HTTP12, OAUTH02 | **Met** for the sequential flow; concurrent polling untested. |
| FR10 Input feedback | HTTP08, HTTP13, HTTP16, HTTP18; every new endpoint returns a plain-language message ("You can't rate your own game.") | **Met** for the tested cases. |
| FR11 Ratings (new) | HTTP15–17, screenshots | **Met.** |
| FR12 Reports (new) | HTTP18–20, screenshots | **Met.** Needs a moderator to actually check the queue, which is a process, not code. |
| FR13 Get the engine (v4) | ED01–ED04; release v0.1.1 with the Movement Shooter; review round 2 (F19) | **Met.** Ready-to-run editor download; games build without the SDK. Reviewers called the .exe "way better" than cloning and using a terminal. |
| NFR01–NFR03 Security, uploads, data | 40/40 checks incl. all negative cases; DB03 CHECK + cascade; HTTP20 checks the SQLite file directly | **Met** for the tested boundaries. Not a full security audit. |
| NFR04 Usability/accessibility | UI01 before/after; computed contrast | **Improved and measured** (targets 28 → 44 px, faint text 2.5:1 → 5.3:1). Keyboard and screen-reader audit not done, so not "met". |
| NFR05 Performance | None | **Not evaluated.** |
| NFR06 Build and deployment | Build logs; LIVE01–02; host script; container route prepared; UPG01, ORIG01 | **Met, with limits.** The whole site is live from the learner's PC over HTTPS. It is only up while the PC is on, and the free tunnel address changes on restart. |
| NFR07 Recoverability | None | **Not evaluated.** |
| NFR08 Maintainability | Layered code; 40 automated checks; lint count stable | **Met.** v3's changes slotted into the existing layers without touching unrelated code. |

**Overall:** all thirteen functional requirements are met. Of the non-functional ones, security, data, maintainability and deployment are met (deployment with the limits above); usability improved measurably and was confirmed by the reviewers; performance and recovery were not evaluated.

## KPIs (BC.D2)

| KPI | Target | Result | Comment |
|---|---|---|---|
| K1 task completion | Core tasks completed | **Met for 4 of 6 planned tasks** | Publishing and editor login were not attempted by users. That's the most important gap, because publishing is where the reviewers saw the most confusion. |
| K2 find + download < 2 min | Timed | Not measured | Completed "mostly smoothly", but no times. Without times the target can't be claimed. |
| K3 publish < 5 min | Timed | Not measured | — |
| K4 unauthorised writes rejected | All | **Met (100%)** | Every 401/403/400 case passes, including the new rating/report rules |
| K5 p95 < 500 ms | Load test | Not measured | — |
| K6 accessibility (refined) | 44 px targets, ≥ 4.5:1 text, no overflow | **Met for what was measured** | Keyboard/screen-reader part outstanding |
| K7 restore < 15 min | Rehearsal | Not measured | Blocked by hosting choice (no free persistent disk) |

Two of seven KPIs are fully met, one partly, and four were not measured. The unmeasured ones share a cause: the user sessions weren't timed, and no load or restore rehearsal was run. Timing tasks costs almost nothing, so that is the first thing I'd change (see the reflection).

## Effectiveness (BC.D2)

The solution solves the problem in the proposal. Instead of passing ZIPs through chat, a creator has a page with screenshots, version history and a download count, and players can find, judge and download the right file. The editor publishes to the same API, which is the strongest argument for a full stack solution here. A static site couldn't accept uploads or know who owns a game.

Design review made the solution more effective than testing alone would have:

- The 33 automated checks passing on v2 said nothing about whether a player understood which version to download (F11), why they needed GitHub (F10), or what to put in the publish form (F09). Two people looking at the designs found 14 issues in one sitting.
- Five of those were measurable failures I could then verify: 2.5:1 text contrast, 28 px tap targets, and dark-mode dividers at 1.4:1.

Different testing methods found different classes of problem, and the combination is what made the refinement worth doing.

## Efficiency (BC.D2)

- **Development efficiency.** Iteration 3 touched every layer: two tables, five endpoints, admin configuration, five new React components, the stylesheet and seven tests. It didn't change the existing endpoints' behaviour, which the unchanged 33 checks confirm. Reusing existing patterns kept it small: the composite key from Like became Rating's one-per-user rule, the CSRF/rate-limit setup covers the new writes automatically, and the card projection gained two fields. The before/after capture script was written once and run twice, which made the comparison repeatable instead of a set of hand-taken screenshots.
- **Runtime efficiency.** The rating average is computed in the same SQL query as the card, not in a second request per card, and the database CHECK and foreign keys enforce the rules without application round trips. Nothing was load-tested (K5), so this is a reasoned claim, not a measured one.
- **Trade-off taken knowingly.** Computing the average on every browse is slower than storing it, but it can't drift out of date. At this site's scale correctness is worth more. If K5 later fails, a stored average updated in the same transaction is the fix.

## Quality of the design and development process (BC.D2)

**What worked**

- **Freezing a baseline before changing anything.** The v2 screenshots and metrics were captured first, so every "after" claim has a "before" to compare with.
- **Writing the API tests before the UI.** The rules (no self-rating, one report per person, admin-only queue) were fixed and verified before any button existed, so the UI couldn't mask a server gap.
- **Finding problems no reviewer would see.** Planning the deployment exposed two defects in advance: an existing database would crash on the new tables (DATA01), and OAuth would break behind a proxy (DEP01). Both were fixed and tested before going live, instead of being discovered by users.
- **Going back to the same reviewers.** Round 2 on version 3 found no new problems and confirmed each change: the accent colour (F15), the simpler publish page (F18) and the .exe download (F19). The reviewers also set a useful limit themselves (F16): more animation would dilute the site. Without round 2, "improved" would only be my own claim.
- **Recording rejected feedback with reasons.** Browser play and non-GitHub login were rejected or deferred with written reasons and conditions for revisiting. That makes the scope decision visible to the client instead of silently ignoring a request.

**What didn't work as well**

- **The client is the developer.** Approval of the proposal therefore carried little independent challenge. The design reviewers supplied the challenge instead, but a separate client (for example a creator who would actually use the site) would have tested the requirements earlier.
- **The user session wasn't instrumented.** No times or scores were recorded. "Mostly smooth" is useful but can't be compared against K2/K3. Round 2 shows v3 is preferred, but not by how much.
- **Both reviewers also did the user testing.** They had already seen the designs, so they knew where things were. Fresh participants would give a fairer read on discoverability.
- **Reviewer strengths weren't recorded.** Only problems were noted, so it isn't known which parts of v2 the reviewers thought worked and should be protected.
- **Deployment came last.** The first attempt put only the front end on Netlify, which can't run the API, so the public site showed no data. The fix was hosting the whole site on one machine. Planning hosting with the first build would have avoided the detour, and I'd also choose a permanent address from the start.

## Conclusions (BC.D2)

MyEngine Games is a working, publicly hosted full stack solution that meets all thirteen functional requirements. Development was genuinely iterative:

- Version 3 triaged 14 review comments, acted on 12 and declined two with reasons, verified by 40 automated checks and measured before/after comparisons.
- Version 4 added a ready-to-run editor download and live hosting.
- A second review round confirmed the changes with no new issues.

The weakest areas are evidence rather than code: there are no timed user results and no performance or recovery measurements, and the hosting depends on one PC and a temporary address.

## Future development, in priority order (BC.D2)

1. **A permanent address.** Move from the quick tunnel to a named Cloudflare tunnel with a domain, or to the prepared container on a host with a persistent disk. Then record a full live journey: sign in, publish, download, rate, report.
2. **Run a timed user session on v3 with new participants.** Include publishing and a phone, recording times and 1–5 scores, to measure K1–K3 properly and confirm the F01/F09–F12 fixes help.
3. **Finish the accessibility audit.** Keyboard-only publishing, a screen reader on the report and rating controls, and 200% zoom (M02, M07, M09).
4. **Measure K5 and rehearse K7.** Seed 100 games and run the load test; back up and restore into a clean instance.
5. **Moderation workflow.** Email the admin on new "malware" reports, let admins hide a game pending review, and publish a short content policy.
6. **Reconsider the deferred items with data.** If timed sessions show people abandoning at sign-in, add a second login provider (F13) through the existing OAuth middleware rather than password storage. Browser play (F14) stays an engine project.
7. **Move to EF Core migrations** before the first change to an existing column. The start-up upgrader only covers new tables.
