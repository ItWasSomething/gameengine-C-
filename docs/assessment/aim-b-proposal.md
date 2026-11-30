# Aim B — Project proposal (B.P3)

Version 3.0, 30 November 2026. Version 2 (18 November) was approved by the client and taken to design review. Version 3 adds the two features and the changed priorities that came out of that review (F07, F08, F13, F14 in the feedback register). Earlier versions are kept by the learner and are available on request.

The assessor approved MyEngine Games as the alternative to the Dern-Support scenario. The website already existed in a first form before this proposal. The proposal therefore treats that build as the baseline and plans its refinement; it is not presented as a plan written before any code.

## Business context and problem (B.P3)

The client is the MyEngine project owner. MyEngine is a C# game engine used to build playable projects and to demonstrate development in a devlog series. Creators who use it need to distribute games and updates; players need to find a game, judge whether it is worth downloading, and get the right file. Today that means passing ZIP files around in chat messages. That gives no store page, no version history, no way to know which file is newest, and no way to flag a broken or unsafe upload.

The proposed solution is **MyEngine Games**: a game-sharing website with creator profiles, searchable listings, screenshots, versioned Windows downloads, likes, comments and star ratings, and a reporting route for problem uploads. The engine's editor can sign in through the browser and publish a new version directly using the same API.

## Stakeholders and scope (B.P3)

| Stakeholder | Need | Success evidence |
|---|---|---|
| Visitor/player | Find a suitable game, judge it, download the right version | Browse-to-download acceptance task; ratings visible on cards |
| Creator | Publish, update and present their own games | Publishing tests; publish form usable without help |
| Editor user | Publish without typing credentials into the editor | Device approval, token use and revocation tests |
| Community | Give feedback and flag problems | Likes, comments, ratings, reports |
| Owner/operator (admin) | Keep the service safe and manageable | Report queue; deployment, backup and authorisation evidence |
| Assessor | Trace requirements through designs, testing and evaluation | Requirements matrix, feedback register, preserved versions |

**In scope:** browsing and filtering, profiles, GitHub sign-in, creator-owned create/edit/delete, images, versioned ZIP builds, likes, comments, star ratings (v3), reporting with an admin queue (v3), and editor tokens.

**Out of scope:** game-engine rendering, payments, multiplayer hosting, playing games in the browser (requested in review, F14; rejected because it would need a new engine build target), and non-GitHub accounts (F13; deferred with reasons). Downloading an uploaded executable never certifies it safe, which is why reporting was added.

## Proposed technical approach (B.P3)

- **Front end:** React 19 + TypeScript, built by Vite.
- **Back end:** ASP.NET Core minimal APIs (.NET 10).
- **Data:** EF Core over SQLite, with uploads on disk.
- **Identity:** GitHub OAuth for browsers; hashed bearer tokens for the editor.
- **Deployment:** one public origin. Netlify serves the pages and proxies `/api`, `/auth` and `/media` to a container running the API.
- **Secrets:** in host configuration, never in source control.

This reuses working code and limits new work to what the review and tests show is needed. A Node back end would duplicate working server logic and break the C# editor integration. SQLite suits a single-instance site of this size; moving to a database service and object storage is a growth option, not a starting cost.

## Requirements and measurable success criteria (B.P3)

The authoritative list is [requirements.csv](requirements.csv) (FR01–FR12, NFR01–NFR08). FR11 (ratings) and FR12 (reports) were added in version 3.

| KPI | Target | Method | Result (30 Nov 2026) |
|---|---|---|---|
| K1 task completion | Each test user completes the core browse, download and community tasks | Observed acceptance session | **Met for the tasks attempted.** Both users completed search, download, like/comment and edit on v2. Publishing was not attempted. |
| K2 discoverability | Find and start downloading a named game within 2 minutes | Timed task | Not measured; the tasks were completed but not timed |
| K3 publishing usability | Publish a prepared ZIP within 5 minutes after sign-in | Timed task | Not measured |
| K4 data protection | Every planned unauthorised-write case rejected | Automated HTTP negative tests | **Met:** 40 of 40 checks pass, including every 401/403/400 negative case |
| K5 responsiveness | Browse p95 < 500 ms locally, 100 games, 5 concurrent clients | Load session | Not measured |
| K6 accessibility | Touch targets ≥ 44 px on phones; text contrast ≥ 4.5:1; no horizontal scroll at 390 px | Automated browser metrics + manual audit | **Partly met:** 44 px targets, 4.8:1 minimum text contrast and no overflow measured. Keyboard and screen-reader audit not done. |
| K7 recoverability | Restore database + uploads to a clean instance within 15 minutes | Timed rehearsal | Not measured |

K6 was made more specific in version 3. Review showed the real problems were size and contrast, which can be measured objectively.

## Risks and implications (B.P3)

| Risk | Likelihood / impact | Treatment | Status in v3 |
|---|---|---|---|
| R1 Malicious or broken ZIP content | Medium / high | Size/type validation; reporting route; admin queue | **Reduced:** reports + admin queue added (F08). Signature checks are still not malware scanning. |
| R2 Account or token compromise | Medium / high | HTTPS, HttpOnly cookie, hashed tokens, revocation, ownership checks | Unchanged; tested (HTTP02, HTTP06, HTTP12) |
| R3 Lost database or uploads | Medium / high | Persistent volume, backups, restore drill | Open: Render free plan has no disk; restore drill not done |
| R4 GitHub unavailable / users without GitHub | Medium / medium | Public browsing and downloading need no account; sign-in page explains GitHub | Explanation added (F10); alternative login deferred (F13) |
| R5 Storage/bandwidth growth | Medium / medium | Upload limits, pagination | Unchanged |
| R6 Inaccessible interface | Medium / high | Contrast, target size, keyboard support | **Reduced:** contrast and target sizes fixed and measured (F05, F06, F12) |
| R7 Schema changes on live data | Medium / high | Migrations before live schema changes | **Reduced:** new features use new tables, which a start-up upgrader adds to existing databases (DB03 plus a real-database check). Column changes would still need migrations. |
| R8 Trusting forwarded headers / wrong public address behind a proxy | Medium / high | Pin the public origin in configuration | **Reduced:** `Site:ForceOrigin` setting, verified (force-origin evidence log) |
| R9 Fake or abusive reports | Low / medium | One open report per user per game; admin-only queue; reporter identity hidden from creators | New in v3; tested (HTTP18, HTTP19) |
| R10 Rating manipulation | Low / medium | One rating per account; owners can't rate their own game | New in v3; tested (HTTP15, HTTP16). Multiple GitHub accounts remain possible. |

**Implications:**

- The interface has to explain that downloads are Windows ZIPs.
- The operator needs hosting with a persistent disk, a backup routine, and a moderator who checks the report queue.
- Costs depend on the host. A free tier is enough for a demonstration but loses data on redeploy, so real use needs a small paid plan with a disk.

## Work plan and what actually happened (B.P3, C.M3)

| Stage | Deliverable | Planned | Actual |
|---|---|---|---|
| 1 | Baseline audit, Aim A, proposal v1 | 1 session | Done 9 Nov 2026 |
| 2 | Client approval | 1 session | Assessor approved the alternative project (confirmed 18 Nov); client (project owner) approved v2 before design review |
| 3 | Design review with two people | 2 sessions | Done 21 Nov (Төгөлдөр, Түвшинжаргал) |
| 4 | User acceptance session | 1 session | Done 26 Nov on v2 (same two people) |
| 5 | Feedback refinement (v3), new tests, regression | 2–3 sessions | Done 30 Nov: 14 items triaged, 12 acted on, 7 new automated checks, 40/40 pass |
| 6 | Public deployment | 1 session | Whole site live from the learner's PC (Cloudflare tunnel, GitHub OAuth); container route prepared as an alternative |
| 7 | Downloadable editor (v4) | — | Done 30 Nov: Get MyEngine page + GitHub release |
| 8 | Review of v3 with the same reviewers | 1 session | Done 30 Nov (round 2: F15–F19, no new issues) |
| 9 | Timed user retest | 1 session | Not done; recommended next (see evaluation) |
