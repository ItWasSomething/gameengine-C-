# Aim C — Test plan, cases and results (C.P6)

Version 3, 30 November 2026 (first prepared 9 November). Four methods were used, each answering a different question:

- **Automated tests:** does the code enforce its rules?
- **Browser measurement:** did the visual fixes actually change the numbers?
- **Design review:** does the design make sense to other people?
- **User acceptance testing:** can real people complete the tasks?

Results are taken only from logs in `evidence/` and the recorded sessions.

## Strategy (C.P6)

Use unit tests for storage boundaries and token primitives, SQLite integration for persisted constraints, HTTP integration for middleware/API/database/file cooperation, static checks for client code, and manual/user acceptance tests for real interaction. These methods answer different questions. Prioritise cross-user access and upload handling because failures affect other people's data.

Automated test command: `dotnet run --project Website/Tests/Website.Checks.csproj`. The executable harness exits nonzero if any case fails; it is not an xUnit/VSTest adapter and is not run by `dotnet test`. The main HTTP process uses Development-only identity to test application permission boundaries. The additional OAuthChecks host exercises real OAuth middleware and callbacks with simulated GitHub HTTP responses; live provider authorization remains a separate acceptance activity.

## Automated case design (C.P6)

| ID | Input/action | Expected outcome | Type / requirement |
|---|---|---|---|
| UTC01 | Empty build | Error, no saved build | Negative / NFR02 |
| UTC02 | Four arbitrary bytes named game.zip | Reject despite extension | Negative / NFR02 |
| UTC03 | ZIP signature with traversal-like filename | Random build filename inside storage | Positive / NFR02 |
| UTC04 | Arbitrary bytes named cover.png | Reject despite extension | Negative / NFR02 |
| UTC05 | PNG header | Recognise candidate PNG | Positive / NFR02 |
| UTC06 | Resolve ../outside.zip | Throw containment error | Security / NFR02 |
| UTC07 | Declared image size limit +1 byte | Reject before reading | Boundary / NFR02 |
| UTC08 | Declared build size limit +1 byte | Reject before reading | Boundary / NFR02 |
| UTC09 | SHA-256 of abc | Published known hash | Unit / FR09 |
| UTC10 | Generate 1000 tokens | Expected format; no observed duplicate | Unit / FR09 |
| UTC11 | Device lookup, complete, lookup again | Normalised human lookup; removed codes | Unit / FR09 |
| UTC12 | Unknown device identifiers | No request resolved | Negative / FR09 |
| DB01 | Save user/game, clear tracker, reload | Relationship and UTC date retained | SQLite integration / NFR03 |
| DB02 | Two games with same slug | Database rejects duplicate | Constraint / NFR03 |
| HTTP01 | Start isolated API and GET health | Successful readiness | Smoke / NFR06 |
| HTTP02 | Anonymous identity; fake bearer | Both return 401 | Security / NFR01 |
| HTTP03 | Two development sign-ins, inspect identity | Owner cookie resolves correct username | Integration / FR02 partial |
| HTTP04 | Publish generated valid ZIP | 201 and slug | Integration / FR03 |
| HTTP05 | Search title plus tag | One matching game | Integration / FR01 |
| HTTP06 | Other user patches owner game | 403 | Security / FR04 |
| HTTP07 | Owner write without X-MyEngine | 400 | CSRF / NFR01 |
| HTTP08 | Owner sets blank title | 400 | Validation / FR10 |
| HTTP09 | Add 2.0 twice | First succeeds, duplicate rejected | Integration / FR05 |
| HTTP10 | Download latest | ZIP contains fixture entry; count is 1 | Integration / FR05 |
| HTTP11 | Same account likes twice | Count remains 1 | Integration / FR07 |
| HTTP12 | Poll, approve, issue, use, revoke token | Pending before approval; identity works then 401 | Integration / FR09 |
| HTTP13 | Unknown API path | 404 rather than SPA success | Negative / FR10 |

### Added in iteration 3 (feedback F07, F08 and deployment)

| ID | Input/action | Expected outcome | Type / requirement |
|---|---|---|---|
| HTTP15 | Rate 4, change to 2; read browse card and anonymous detail | One rating (count 1, average 2); card shows it; anonymous viewer has no "my rating" | Integration / FR11 |
| HTTP16 | Rate 0, rate 6, owner rates own game, anonymous rates, unknown game | 400, 400, 400, 401, 404 | Negative / FR11 |
| HTTP17 | Second game rated 5; sort=rated; clear first rating | Second game first; cleared rating gives count 0, average null | Integration / FR11 |
| HTTP18 | Unknown reason; "other" without details; 1001-char details; owner reports; anonymous reports; report twice | 400, 400, 400, 400, 401; second report updates the first; only the reporter sees "reported" | Negative + integration / FR12 |
| HTTP19 | Non-admin reads queue; admin signs in; admin lists, resolves; non-admin resolves | 403; isAdmin true only for admin; one report with the updated reason; resolved leaves open list; non-admin resolve 403 | Security / FR12 |
| HTTP20 | Owner deletes a rated, reported game; count rows in the SQLite file | 0 ratings and 0 reports left (database cascade) | Integration / NFR03 |
| DB03 | Old-schema database (tables dropped) → run upgrader twice → insert rating → insert 9 stars for a missing game | Tables recreated; second run harmless; bad row rejected by CHECK/foreign key | Database / NFR03 |
| UPG01 | Start v3 server on a real database created by v2; browse, rate, report | Cards include rating fields; rating 200; report 200 | Upgrade / NFR06 (log) |
| ORIG01 | Production server with Site:ForceOrigin = an https Netlify address; start GitHub sign-in | Callback is the Netlify `/signin-github`; correlation cookie Secure | Deployment / FR02 (log) |
| LIVE01 | Public tunnel address: `/`, `/get`, a game URL, `/api/games`, `/api/health` | All 200; health ok; page title served (after fixing the wrong-folder 404) | Deployment / NFR06 |
| LIVE02 | Public address: `/api/auth/providers`, then start GitHub sign-in | github true, dev false; redirect to github.com with the registered client ID and callback `<address>/signin-github` | Deployment / FR02 |
| ED01 | Unzip the editor package outside the repo; open the sample project | Editor starts, sample scene renders, scripts compile (after fixing the sample's duplicate aliases) | Packaging / FR13 |
| ED02 | Assemble a game from the bundled player the way Build Game does; run it | Game starts and keeps running with no errors (6 s check) | Packaging / FR13 |
| ED03 | `releases/latest/download/MyEngine-Editor-win64.zip` and the tagged URL | v0.1.0: tagged URL 200, checksum matches the build; "latest" 404 while marked pre-release, fixed by un-marking it. v0.1.1: latest = v0.1.1, asset 116,987,479 bytes = the local build | Release / FR13 |
| ED04 | Fresh unzip of v0.1.1: run `Samples/Movement Shooter/Movement Shooter.exe`; run an editor-style scene game from the same player | Shooter opens its main menu titled "Movement Shooter"; scene game opens titled with its own name; no errors | Packaging / FR13 |
| UI02 | Get MyEngine page at 390 px with three nav links | Page width = viewport (no horizontal scroll); "Get MyEngine" fully visible | Browser measurement / NFR04 |
| UI01 | Same seeded content, v2 vs v3, phone 390 px | Smallest tap target ≥ 44 px; body 16 px; no overflow; 0 exceptions | Browser measurement / NFR04 |

Synthetic signature tests deliberately do not validate archive structure or image decoding. Random token uniqueness sampling is a regression check, not proof of cryptographic security. Device tests are sequential; concurrent token exchange remains unverified.

## Executed results (C.P6)

- Initial unit/database suite: **14 passed, 0 failed**.
- Earlier extended unit/database/HTTP suite: **27 passed, 0 failed**; retained in automated-checks.txt.
- Current unit/database/HTTP/OAuth suite, 18 November 2026: **33 passed, 0 failed**, unrestricted process exit 0; see evidence/automated-checks-2026-11-18-unrestricted.txt.
- Initial restricted-environment run on the same date: **19 passed, 14 failed**, retained in evidence/automated-checks-2026-11-18.txt. Authentication request failures in the restricted Windows context were resolved by the unrestricted rerun; they have not been hidden.
- Client production build: passed with Node 24.13.1 after an initial Node 18 environment failure.
- oxlint rerun on 18 November 2026: exit 0 with **15 warnings**, including effect state updates, mixed hook/component exports, an existing missing key and upstream CRTWarp ref access. See evidence/client-lint-2026-11-18.txt.
- Release packaging: **passed**; see [server-publish.txt](evidence/server-publish.txt).
- **30 November 2026 (v3): 40 passed, 0 failed**, exit 0 (`evidence/automated-checks-2026-11-30.txt`): the 33 earlier cases plus HTTP15–HTTP20 and DB03. Every earlier case still passes, so the refinement introduced no regression in publishing, ownership, CSRF, downloads, device login or OAuth.
- UPG01 and ORIG01: passed (`evidence/schema-upgrade-2026-11-30.txt`, `evidence/force-origin-2026-11-30.txt`).
- UI01: smallest tap target 28 → 44 px, sort tabs 32 → 44 px, body 15 → 16 px, captions 11 → 12 px at #4d4d4d, no overflow, no exceptions (`evidence/before-metrics.json`, `evidence/after-metrics.json`).
- Client build (v3): passed. Lint: exit 0, 15 warnings (unchanged count).

## User acceptance testing (C.P6)

Session 1 used version 2 on the learner's PC, with Төгөлдөр and Түвшинжаргал. Full record in the review section.

| Task | Result |
|---|---|
| Find a named game by search and tag | Completed by both |
| Download a game | Completed by both |
| Like and comment | Completed by both |
| Edit own game | Completed |
| Publish a new game | Not attempted |
| Editor device login | Not attempted |

The learner recorded that the session "went mostly smoothly". No times or satisfaction scores were recorded. The design-review comments (F01–F14) gave more specific problems than the session did, and those drove iteration 3. A timed retest on v3, including publishing and rating on a phone, is the main remaining test activity.

## Manual regression and accessibility checks (C.P6)

| ID | Steps | Expected result | Actual result |
|---|---|---|---|
| M01 | Browse → tag → sort → back/forward | URL and displayed results remain consistent | Pending |
| M02 | Publish with keyboard and file chooser | All fields operable; upload progress and actionable errors | Pending |
| M03 | Cover and screenshot add/reorder/remove | Gallery reflects saved order and file cleanup | Pending |
| M04 | Download an older version through page | Correct labelled release downloaded | Partly covered: HTTP10 checks the bytes; the v3 page labels Newest/Older with separate buttons (screenshot). Hand check pending. |
| M05 | Tab from page start and activate skip link | Focus reaches main content without header repetition | Pending |
| M06 | Open account links, press Escape | Links close; opening button receives focus | Pending |
| M07 | 320 CSS-pixel viewport and 200% zoom | Core tasks usable without lost controls | Pending |
| M08 | Light/dark contrast and focus audit | Text/focus distinguishable against every surface | Text colours computed: lowest is 4.8:1 (faint text on the light-grey hover background); faint on white 5.3:1, captions 8.4:1, accent 7.1:1 (light) / 7.5:1 (dark). Visual check from screenshots in both themes. Focus-ring hand check pending. |
| M09 | Screen reader with forms, errors and progress | Names and changes understandable | Pending |
| M10 | GitHub sign-in and sign-out in configured environment | Correct callback/session; logout removes browser access | Pending |
| M11 | Slow/offline network during upload | Clear recovery path; no false success | Pending |
| M12 | Comments and profile limits at/above boundary | Correct validation and no executable markup | Pending |
| M13 | Delete own game, inspect metadata/files | No accessible leftover game content | Pending |

## Performance and recovery plan — not executed (C.P6)

For K5, seed 100 games in a disposable dataset and record machine specifications, build configuration, dataset size and five concurrent clients. Warm up, then collect at least 100 browse response times and calculate p95 and error rate. Do not use the development server's first request as the result. Compare against the agreed 500 ms target and investigate query plans before changing storage technology.

For K7, stop writes, copy database and uploads together, restore into a clean test data directory and verify a profile, game, images and byte-identical ZIP. Record elapsed time and actual recovery point. Do not copy an actively written SQLite file without accounting for its journal/WAL state.

## Defect and refinement register (C.P6)

| ID | Observation | Action/status | Retest |
|---|---|---|---|
| ENV01 | npm selected incompatible Node 18 | Prepend installed Node 24 directory | Production build passes |
| TEST01 | Device HTTP fixture omitted required first-party header | Send X-MyEngine on anonymous editor device requests | HTTP12 passes |
| TEST02 | Windows retained temporary SQLite handles at teardown | Launch server directly, clear pools and retry transient cleanup lock | Full suite exits 0 |
| ENV02 | Vite output directory locked while isolated server was running | Run bundling after HTTP server exits | Recorded client build passes |
| A11Y01 | No common-layout skip link | Add focus-visible bypass link and target | Build passes; human check M05 pending |
| A11Y02 | Account disclosure lacked Escape handling | Close and return focus to opener | Build passes; human check M06 pending |
| ENV03 | Restricted Windows verification produced authentication request failures on 18 November | Retain the failed log and rerun outside the restricted process environment | Unrestricted suite: 33 passed, 0 failed |
| A11Y03 | Faint text (#a3a3a3) 2.5:1 on white; captions hard to read (F05) | Darken tokens; labels 12 px | M08 colours computed; UI01 |
| A11Y04 | Dark-mode dividers #2a2a2a nearly invisible (F06) | #606060 | Before/after dark screenshots |
| A11Y05 | Tag touch targets 28 px on phones (F12) | 44 px minimum on small/coarse screens | UI01: 44 px |
| UX01 | Version choice unclear; secondary downloads were small text links (F11) | Real buttons with accessible names; Newest/Older labels | after-game screenshots |
| DATA01 | `EnsureCreated` never adds new tables to an existing site.db, so ratings would crash a live site with "no such table" | `SchemaUpgrade.AddMissingTables` on start-up | DB03, UPG01 |
| DEP01 | Behind a Netlify proxy the OAuth callback would use the back-end host, so the cookie would land on the wrong site | `Site:ForceOrigin` setting | ORIG01 |
| LINT01 | New admin page set state synchronously in an effect (new lint warning) | Removed the synchronous reset | Lint back to 15 warnings |
| HOST01 | Hosted server served the API but 404'd every page | Start the server from its app folder (wwwroot is resolved from the current directory) | LIVE01 |
| PKG01 | Sample script failed to compile in the packaged editor (duplicate global aliases) | Removed the duplicate `using` lines | ED01 |
| PKG02 | Build Game needed the repo + .NET SDK, so it would fail in the downloaded editor | Bundled player in `Player/`; GameBuilder copies it | ED02 |
| REL01 | Site download link 404 | Release marked pre-release; "latest" ignores those. Mark as latest release. | ED03 |
| UI03 | Third nav link overflowed phones | Scrollable nav; shorter labels under 480 px | UI02 |
| RISK01 | Uploaded file signature does not establish safety | Document limitation; decoding/scanning design pending | Not implemented |
| RISK02 | Database/file operations lack shared transaction | Record cleanup/compensation future work | Not implemented |
| RISK03 | Device exchange and slug creation concurrency | Add atomic/concurrency tests before production claims | Not implemented |

Pending manual tests are left as pending; none were marked passed from source inspection.

## Additional authentication and browser cases (C.P6)

| ID | Input/action | Recorded outcome and scope |
|---|---|---|
| HTTP14 | Begin GitHub challenge | Redirect to github.com; current-origin callback, state and S256 PKCE present; secret absent from authorization URL |
| OAUTH01 | Simulated token/profile response through real callback; publish ZIP | Session resolves a GitHub-linked creator; browser publication returns 201 |
| OAUTH02 | Approve editor from GitHub session; issue bearer; upload version | Editor sees creator's game and publishes version 2.0 |
| OAUTH03 | GitHub cancellation with saved editor destination | Retry URL preserves the local device approval path |
| OAUTH04 | Forged callback state after logout | Browser remains unauthorized; Development login unavailable on the Production test host |
| OAUTH05 | Repeat callback for the same provider identity | Existing account reused; game ownership preserved; one user record |
| BROWSER01 | Desktop 1440×1000, mobile 390×844 | CRT canvas present and no document horizontal overflow in earlier 12 November developer session |
| BROWSER02 | Pause and resume | Button aria-pressed toggles; this check does not independently measure every pixel's stability |
| BROWSER03 | Reduced motion and missing WebGL2 | Still-image preference and usable content fallback; no uncaught browser exceptions in that session |

Browser checks cover selected presentation states only. They do not complete M02 keyboard publishing, M07 320-pixel/zoom acceptance or M09 assistive-technology testing. Those, the live GitHub sign-in (M10) and the timed user retest are the remaining manual activities.

## Evidence files and interpretation (C.P6)

Current logs are dated 30 November 2026; the 18 November logs (including the restricted failure log) are kept for comparison. Before/after screenshots in `figures/feedback/` were captured on 30 November from seeded local servers by `capture-site.mjs`; the CRT screenshots are from 12 November. An automated test pass establishes its stated assertion, not compliance with every requirement or assessor criterion.
