# Aim C — Development, iteration and deployment (C.P5, C.M3)

## Baseline and scope (C.P5)

The existing website contains a React/TypeScript frontend, ASP.NET API, EF/SQLite persistence, file storage and editor publishing integration. Its source is the completed implementation artefact; this pack does not recreate or claim authorship history for that baseline. The workspace also contains unrelated in-progress engine/editor edits; these were left in place.

The repository folders are the source-code submission: `Website/Client/src`, `Website/Server`, `Website/Tests` and the relevant `Editor/Publishing` integration. Do not submit node_modules, build outputs, user-secrets, App_Data or personal tokens as authored source. Use the package lockfile to identify installed frontend dependencies.

## Implemented layers and responsibilities (C.P5)

| Layer | Source | Responsibility |
|---|---|---|
| Presentation | Website/Client/src/pages and components | Listings, forms, gallery, account UI, errors and progress |
| API client | Website/Client/src/api.ts | DTO types, same-origin requests, CSRF header and XHR progress |
| Application | Website/Server/Api | Validation, browsing, CRUD, versioning, likes/comments and profiles |
| Identity | Website/Server/Auth | Cookie/OAuth, hashed bearer tokens and device approval |
| Persistence | Website/Server/Data | Entities, keys, relationships and UTC conversion |
| File storage | Website/Server/Storage/FileStore.cs | Upload limits, candidate-type signatures and containment |
| Test harness | Website/Tests | Unit/database checks and isolated HTTP integration |

A creator's browser submission moves through all layers: form → multipart API → validation and identity → files and database → published identifier → rendered game page. Editor publishing replaces the browser form with an authenticated API consumer while retaining server rules.

## Recorded iteration: accessibility (C.M3)

Observed baseline: the common layout had no bypass link. The account disclosure closed on outside mouse clicks or navigation, but not Escape.

Implemented refinement in `Layout.tsx` and `index.css`:

- Add a keyboard-visible “Skip to content” link targeting a focusable main region.
- Give the account disclosure an explicit controlled-region relationship.
- Close the disclosure on Escape and return focus to its opening button.
- Remove both document listeners when the effect ends.

Reason: repeated navigation is costly for keyboard users, and focus return makes closing the disclosure predictable. Normal anchor links remain in the disclosure; no unsupported application-menu role was introduced. This improvement came from source inspection. The feedback-driven iteration is iteration 3 below.

Validation: client TypeScript and production bundling pass when Node 24 is selected. Human keyboard/screen-reader validation is pending. This is narrower than claiming complete accessibility compliance.

## Recorded iteration: reproducible verification (C.M3, C.P6)

The baseline documentation reported historical checks, but no dedicated website test project was present. `Website/Tests` now supplies executable unit cases, real SQLite cases and HTTP checks against an isolated process. It uses existing project dependencies rather than adding a test framework dependency. Each test prints an identifier/result, and failures return a nonzero process exit.

The HTTP fixture creates a temporary database/uploads directory and a generated ZIP with a text entry. It starts only its own server process on a loopback port, uses disposable development accounts and terminates that process afterwards. It does not use the existing site database. Unit signature tests intentionally use small synthetic byte sequences to test recognition, not full file safety; the HTTP publishing case uses an actual ZIP archive.

## Environment defect and resolution (C.P6)

The first production build selected Node 18.20.8 through the system PATH and failed because the installed bundler imports `styleText` from `node:util`. The explicitly installed executable in `C:\Program Files\nodejs` reports Node 24.13.1. Prepending that directory to the command's PATH allowed the same build to complete. No dependency downgrade was needed.

This is build-environment evidence, not a website runtime defect. Use a compatible Node version consistently in terminals and CI. The README now explains the PATH precedence issue.

## Local reproduction (C.P5)

From the repository root:

```powershell
dotnet run --project Website/Tests/Website.Checks.csproj
```

From Website/Client on this machine:

```powershell
$env:PATH = 'C:\Program Files\nodejs;' + $env:PATH
& 'C:\Program Files\nodejs\npm.cmd' run build
& 'C:\Program Files\nodejs\npm.cmd' run lint
```

Run the API in a separate terminal using `dotnet run --project Website/Server` and client development server with `npm run dev` after selecting the correct Node. The server defaults to port 5080 and Vite proxies requests in development. Dependency installation should use the lockfile (`npm ci`) on a clean workstation; do not claim a clean-machine installation was tested here.

## Deployment (current): hosted on the learner's PC (C.P5)

The site is live from the learner's PC. The server runs in Production mode with its own data folder, and a Cloudflare quick tunnel gives it a public `https://…trycloudflare.com` address with HTTPS. GitHub sign-in is configured through an OAuth app whose callback is that address. Verified over the public address: the home, game and Get MyEngine pages, `/api/health`, and the GitHub redirect with the correct client ID and callback (LIVE01–LIVE02 in testing).

![Figure C14. Live site over the public tunnel address, 30 November 2026: home page of the newly deployed (still empty) site.](figures/live/live-home-desktop.png)

![Figure C15. Live sign-in page with the real GitHub OAuth app enabled (development sign-in is off in Production).](figures/live/live-login-desktop.png)

![Figure C16. Live Get MyEngine page linking to the editor release on GitHub.](figures/live/live-get-desktop.png)

Limits: the site is only up while the PC is on, and a quick tunnel's address changes when the tunnel restarts (the OAuth app's URLs then have to be updated). A permanent address needs a named Cloudflare tunnel with a domain, or the container route below.

## Deployment design: container route (prepared alternative) (C.P5)

The target is one public origin (design Figure B2):

- **Front end:** the React build is served by Netlify.
- **Back end:** Netlify forwards `/api`, `/auth`, `/media` and `/signin-github` to the ASP.NET container.

| Part | What exists | Status |
|---|---|---|
| Front end on Netlify | Built React site; `Website/Client/netlify.toml` (build command, publish folder, proxy rules, SPA fallback, Node 24) | Tried first: the front end alone was deployed to Netlify. Without the back end the pages loaded but data, sign-in and downloads couldn't work, because Netlify can't run ASP.NET. Replaced by hosting the whole site on the learner's PC (above). |
| Back-end container | `Website/Dockerfile`: three stages (Node builds the client, the .NET SDK publishes the server, the ASP.NET runtime runs it on port 8080 with data at `/var/data`) | Written, not built: Docker isn't installed on the development PC. Each stage uses the same commands that pass locally (`npm ci`/`npm run build`, `dotnet publish`). |
| Host definition | `render.yaml` Blueprint: Docker service, health check `/api/health`, secrets marked `sync: false` so they are typed into the host, never committed | Ready; needs a Render account |
| Public origin behind a proxy | New `Site:ForceOrigin` setting. With it, OAuth's callback and the cookie use the Netlify address even though requests arrive at the container's own host | **Verified locally:** callback became `https://<netlify-address>/signin-github` and the cookie was marked Secure (`evidence/force-origin-2026-11-30.txt`) |
| Existing data after upgrades | `SchemaUpgrade.AddMissingTables` runs at start-up | **Verified** on a real v2 database: rating and reporting work immediately after upgrade (`evidence/schema-upgrade-2026-11-30.txt`) |

Steps to finish the back end:

1. Create the Render service from `render.yaml`.
2. Set `Site__ForceOrigin` and `Site__PublicUrl` to the Netlify address, plus `Site__Admins` and the GitHub OAuth secrets.
3. Set the GitHub OAuth app's callback to `https://<netlify-address>/signin-github`.
4. Replace `YOUR-BACKEND` in `netlify.toml` with the Render address and redeploy Netlify.
5. Check `/api/health` through the Netlify address, then sign in, publish, rate and report once.

**Known limit:** Render's free plan has no persistent disk, so the SQLite file and uploads are wiped on each redeploy. That's acceptable for a demonstration. Real use needs the paid disk (commented in `render.yaml`) and the backup/restore rehearsal in K7.

## Development log (C.M3)

| Date | Activity | Evidence / result | Remaining work |
|---|---|---|---|
| 2026-11-09 | Read assignment briefs and inspect website | Source-based baseline and assessment mapping | Written alternative-scenario approval attachment |
| 2026-11-09 | Prepare report, proposal, designs and test plan | assessment folder | Learner review, client approval, two design reviews |
| 2026-11-09 | Add keyboard navigation improvements | Layout.tsx and index.css diff | Manual interaction audit |
| 2026-11-09 | Add and run unit/database checks | 14 cases passed before HTTP suite was added | Extended suite evidence |
| 2026-11-09 | Diagnose Node mismatch and build | Node 18 failure; Node 24 success | Use correct PATH consistently |
| 2026-11-12 | GitHub OAuth recovery, OAuth test host, CRT panel | OAUTH01–05; browser checks | Live OAuth |
| 2026-11-18 | Version 2 documents; client approval of v2 proposal | v2 Word files; 33/33 checks | Design review |
| 2026-11-21 | Design review with Төгөлдөр and Түвшинжаргал (in person) | 14 comments → feedback register F01–F14 | Decide and act on each |
| 2026-11-26 | User acceptance session 1 on v2 (localhost) | 4 tasks completed, "mostly smooth"; not timed | Timed retest on v3 |
| 2026-11-30 | Iteration 3: refinement from feedback | Before screenshots → Rating/Report tables, endpoints, UI → 7 new checks → after screenshots; 40/40 pass | Retest with users |
| 2026-11-30 | Deployment preparation | Dockerfile, render.yaml, netlify.toml, ForceOrigin verified | — |
| 2026-11-30 | Iteration 4: packaged editor, Get MyEngine page, GitHub release v0.1.0 | Editor ran from an unzipped folder; game built from the bundled player ran | — |
| 2026-11-30 | Movement Shooter added to the download; release v0.1.1 | Shooter and an editor-built game both start from a fresh unzip; v0.1.1 is the latest release | — |
| 2026-11-30 | Site hosted on the learner's PC via Cloudflare tunnel; GitHub OAuth app | Pages, API and GitHub redirect verified over the public address | Keep PC on; permanent address |
| 2026-11-30 | Design review round 2 on v3 | F15–F19: all confirm the changes; no new issues | Timed retest |

Effort per session was not logged in hours. The order above is the real order of work.

## Recorded iteration: GitHub authentication and publishing (C.M3)

The implementation uses a GitHub OAuth authorization-code redirect, PKCE, an HttpOnly session cookie, and a server-created profile linked to the provider's numeric identity. The editor uses the application's own device approval mechanism to obtain a revocable bearer token; enabling GitHub's separate Device Flow option is not necessary for this mechanism.

AuthSetup.SafeReturnUrl rejects external, backslash and control-character return paths. The remote-failure handler now preserves a validated local destination in the login retry URL. This fixes the case where cancelled sign-in lost the editor approval page or publishing destination. OAuthChecks adds simulated GitHub token/profile responses while using the actual OAuth middleware, session cookie, database and publishing endpoints. It verifies PKCE, browser publishing, editor version publishing, cancellation recovery, forged-state rejection and repeat-login account ownership.

During the 12 November setup session, the locally running server did not load Development user-secrets. It was restarted with Development environment variables, then a Windows event-log permission failure was resolved for that local run. The provider endpoint reported GitHub enabled and the sign-in endpoint returned HTTP 302 to github.com with the correct localhost callback and PKCE. No secret values are included in this submission. These observations verify configuration and challenge initiation, not completion of a live user-authorized callback.

## Recorded iteration: CRT visual integration (C.M3)

At the learner's request, the React Bits CRTWarp JavaScript/CSS component was integrated into the home page. Its complete source and licence are retained in Website/Client/src/components/CRTWarp. A declaration file supplies prop types to the TypeScript app. Changes are limited to the home page and supporting CSS/component files; browsing, searching and publishing continue to use the existing API.

The effect is limited to 30 FPS and a maximum device pixel ratio of 1.5. The pause button also suppresses flicker, grain, interference and pointer response while paused. Reduced-motion, offscreen visibility and missing-WebGL2 behaviour are handled. The earlier automated Chrome session checked desktop at 1440×1000 and mobile at 390×844, pause/resume state, reduced motion, and absent-WebGL fallback without uncaught browser exceptions. This is developer-run browser evidence, not human acceptance testing.

![Figure C1. Desktop implementation screenshot captured 12 November 2026 during developer browser checks.](figures/crt-desktop.png)

![Figure C2. Mobile implementation at 390×844, captured 12 November 2026.](figures/crt-mobile.png)

![Figure C3. Reduced-motion implementation at 390×844, captured 12 November 2026.](figures/crt-reduced-motion.png)

## Evidence update: 18 November 2026

At this date the assessor had approved the alternative project and no user testing had yet taken place (both since done; see the 30 November update). Version 1 documents and the previous Word files are retained under revisions/before-2026-11-18-update; the technical refinements above form version 2.

Fresh automated verification outside the restricted Windows process environment completed with 33 passed and 0 failed. The first restricted run completed with 19 passed and 14 failed after authentication requests encountered environment-related failures; both logs are retained. The successful unrestricted run resolves that verification issue for this environment, but does not establish clean-machine portability. The TypeScript/Vite build passed; lint exited successfully with 15 warnings. No warning-free claim is made.

Source reference at export: Git HEAD 3a63f505ec6b2b87cd10c27bd89563d8d4d80b0e plus uncommitted changes. The accompanying curated source archive and SHA-256 manifest identify the actual snapshot more precisely than HEAD alone. Unrelated graphics-engine, rewind and movement changes are excluded from the assessment snapshot.


## Iteration 3: refinement from design review (30 November 2026) (C.M3, B.M2)

This is the feedback-driven iteration. The process:

1. **Freeze a baseline.** The v2 site was built and seeded with the same demo content (five games, two versions, likes and a comment), and the pages the reviewers commented on were screenshotted at fixed sizes (`capture-site.mjs`). The script also measured the smallest touch target, caption size and colour, and horizontal overflow on a 390 px phone.
2. **Change the data layer first.** Added `Rating` and `Report` entities with keys, a CHECK constraint and cascading foreign keys (`Data/Models.cs`, `AppDb.cs`). Added `SchemaUpgrade` so an existing `site.db` gains the new tables on start-up instead of crashing with "no such table".
3. **API.** Added `Api/CommunityEndpoints.cs`:
   - `PUT`/`DELETE /api/games/{slug}/rating`
   - `POST /api/games/{slug}/report`
   - `GET /api/reports` and `POST /api/reports/{id}/resolve` (admin only, via `Auth/Admins.cs`)

   Game cards and the detail response now carry the rating average and count, the viewer's own rating and whether they have reported the game. The browse query gained a `rated` sort, and `/api/me` reports `isAdmin`.
4. **Tests before UI.** Added HTTP15–HTTP20 and DB03 to the existing suite. They cover one rating per user, the validation limits, the self-rating and self-report blocks, the admin-only queue, re-reporting updating rather than duplicating, and cascade deletion checked directly in the SQLite file. They passed on their first full run alongside the existing 33.
5. **Front end:**
   - `StarPicker` (an accessible radio group), `Stars`, `RatingSection` and `ReportSection`
   - the admin `ReportsPage`
   - "How it works" strip, the publish checklist with the collapsed images step, and the "Why GitHub?" panel
   - clearer version labels
   - the stylesheet token changes for contrast, accent and phone sizes
6. **Regression and after state.** 40/40 automated checks pass; build OK; lint stays at the 15 pre-existing warnings (one new warning in my own page was fixed). The same capture script was run against a fresh v3 server.

| Measured on a 390 px phone | Before (v2) | After (v3) |
|---|---|---|
| Smallest tag touch target | 28 px | 44 px |
| Smallest sort-tab touch target | 32 px | 44 px |
| Body text | 15 px | 16 px |
| Caption size / colour | 11 px, #6b6b6b | 12 px, #4d4d4d |
| Horizontal overflow | none | none |
| Uncaught browser exceptions | 0 | 0 |

![Figure C4. Before (v2): home page. Cards tight, no guidance under the hero, grey captions.](figures/feedback/before-home-desktop.png)

![Figure C5. After (v3): "How it works" strip, roomier cards with ratings, accent on the selected sort, "Top rated".](figures/feedback/after-home-desktop.png)

![Figure C6. Before (v2): game page in dark mode. Inner dividers almost invisible, download button competes with Like.](figures/feedback/before-game-dark.png)

![Figure C7. After (v3): visible dividers, accent download button labelled "newest version", Newest label, rating in the stats.](figures/feedback/after-game-dark.png)

![Figure C8. Before (v2): post a game. All three steps open at once.](figures/feedback/before-publish-desktop.png)

![Figure C9. After (v3): "You only need two things", optional images collapsed, optional fields labelled.](figures/feedback/after-publish-desktop.png)

![Figure C10. After (v3): rating section and report confirmation on a game page (signed-in non-owner).](figures/feedback/after-rating-section.png)

![Figure C11. After (v3): report form with reasons and details.](figures/feedback/after-report-form.png)

![Figure C12. After (v3): admin report queue (visible only to usernames in Site:Admins).](figures/feedback/after-admin-reports.png)

![Figure C13. After (v3): phone home page with 44 px tags, 16 px text and the stacked "How it works" steps (compare before-home-mobile.png).](figures/feedback/after-home-mobile.png)

All before/after images, including the mobile game page, login and publish pages, are in `figures/feedback/` with matching `before-`/`after-` names.

## Iteration 4: downloadable editor and hosting (30 November 2026) (C.M3, C.P5)

The home page and publish page told people to "build your game in the MyEngine editor", but the site gave no way to get it. The only route was cloning the GitHub repository and running it from a terminal. Iteration 4 closes that gap, and round 2 of design review (F19) confirmed it.

- **Packaged editor.** `tools/package-editor.ps1` publishes the editor as `MyEngine.exe` with the .NET runtime included. It also bundles a ready-built game player and the sample project, and zips the result (76 MB). It is not a single-file exe on purpose: the script compiler gives Roslyn the real DLL files on disk.
- **Build Game without the source code.** `GameBuilder` now copies the bundled player when it exists, so making a game needs neither the repo nor the .NET SDK. From a source checkout it still compiles the player as before.
- **Bug found by packaging.** The sample script `PlayerMovement3D.cs` declared `Input`/`Key` aliases the engine already provides globally, so it didn't compile. Fixed.
- **Movement Shooter sample.** The FPS wave shooter (wall-running, rocket jumps, four weapons) is engine code rather than an editor project, so it ships as a ready-to-play game in `Samples/Movement Shooter`. It is a copy of the game player whose `game.json` says `"mode": "fps"`; editor-built games are unaffected. Its window title now uses the game's name.
- **Releases.** The zip is published as GitHub releases: v0.1.0 (editor and sample project, 80 MB) and v0.1.1 (adds the Movement Shooter, 117 MB, marked latest). The site's new **Get MyEngine** page links to GitHub's permanent "latest release" URL, so a new version needs no site change; it served v0.1.1 as soon as that was published. The first release was accidentally published as a pre-release, and the "latest" URL returned 404 because it ignores pre-releases. Marking it as a normal release fixed it.
- **Phone header.** The third nav link overflowed a 390 px screen. Nav links now scroll inside the bar, and on phones "Browse" is hidden (the logo goes home) and "Post a game" shortens to "Post". Measured: page width 390 = viewport, so no horizontal scroll.
- **Hosting.** The site now runs on the learner's PC in Production mode. It is published to `%LOCALAPPDATA%\MyEngineGames` and exposed through a Cloudflare quick tunnel (`tools/host-site.ps1`), with GitHub sign-in configured through an OAuth app. The script finds pages relative to the app folder; the first run served the API but 404'd the pages because it started from the wrong folder, which was fixed. A `-ReuseTunnel` option restarts the site without changing its public address.

## Evidence update: 30 November 2026

- Design review and user acceptance session 1 took place and are recorded in the review section.
- Iteration 3 above is the change made in response.
- Automated suite: **40 passed, 0 failed** (`evidence/automated-checks-2026-11-30.txt`).
- Client build: passed. Lint: exit 0 with 15 warnings, the same count as v2; none were introduced by this iteration.
- New evidence logs: `schema-upgrade-2026-11-30.txt`, `force-origin-2026-11-30.txt`, `before-metrics.json`, `after-metrics.json`.
- v2 documents are preserved in `revisions/v2-2026-11-18`.
