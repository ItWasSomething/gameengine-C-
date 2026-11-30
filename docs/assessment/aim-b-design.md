# Aim B — Software design specification (B.P3, B.M2)

Version 3.0, 30 November 2026. Version 2 (18 November) was reviewed by two people, Төгөлдөр and Түвшинжаргал. This version records what changed because of that review and why; each change carries its feedback ID (F01–F14, see the feedback decision register). Version 2 is kept unchanged by the learner as the record of what the reviewers saw (available on request). Requirement IDs refer to [requirements.csv](requirements.csv).

## What changed from version 2 (B.M2)

| Area | Version 2 (reviewed) | Version 3 | Feedback |
|---|---|---|---|
| Visual style | Pure black and white | Black and white plus one violet accent for the main action and selected state | F04 |
| Readability | Caption grey #6b6b6b at 11 px; placeholder grey 2.5:1 | #4d4d4d at 12 px (8.4:1); placeholders 5.3:1; dark-mode dividers 1.4:1 → 3.2:1 | F05, F06 |
| Home | Hero then grid | Hero, "How it works" strip, roomier grid, "Top rated" sort | F02, F03, F07 |
| Game page | One black download button; versions as small links | Accent download button marked "newest"; Newest/Older labels; ratings; report link | F07, F08, F11 |
| Publish | Three equal steps, all open | Two-item checklist, optional image step collapsed, optional fields labelled | F01, F09 |
| Sign-in | GitHub button only | "Why GitHub?" explanation, no account needed to download | F10 |
| Phone | 28 px tags, 15 px text | 44 px targets, 16 px text | F12 |
| Data | 8 tables | + Rating, + Report | F07, F08 |
| Deployment | Single-host plan | Netlify front end proxying to a container; origin pinning | Learner deployment choice |

## System architecture (B.P3)

![Figure B1. System architecture (layers and data flow).](figures/architecture.png)

![Figure B2. Deployment design, version 3. Netlify serves the pages and proxies dynamic paths, so the browser sees one origin.](figures/deployment-v3.png)

The browser only ever talks to the Netlify address. Netlify serves the built React files and forwards `/api`, `/auth`, `/media` and `/signin-github` to the ASP.NET container as a proxy (status 200), not a redirect. That keeps the session cookie and the `X-MyEngine` CSRF header working exactly as in development, and avoids CORS. Behind a proxy the API sees its own host name, so `Site:ForceOrigin` pins the public address that OAuth uses for its callback. Without it, GitHub sign-in would set the cookie on the wrong domain. API logic remains authoritative for ownership and validation. The UI consumes DTOs rather than exposing database objects. Images use random immutable names; builds are downloaded through a counting endpoint. No image in a listing triggers downloading an executable ZIP.

## User journeys and permissions (B.P3)

| User | Journey | Permission boundary |
|---|---|---|
| Visitor | Browse → search/tag → game → version → download | Public reads and downloads |
| Creator | Sign in → new game → metadata/media/build → game page | Authenticated create; only owner edits |
| Returning creator | Profile → own game → edit → new version | Server checks game ownership |
| Community user | Game → like/comment → remove own contribution | One like; comment author/game owner removal per implementation |
| Rater (v3) | Game → choose 1–5 stars → change or clear | Signed in; one rating per account; not on own game |
| Reporter (v3) | Game → Report → reason + details → confirmation | Signed in; one open report per account per game; not own game |
| Admin (v3) | Account menu → Reported games → open game → mark resolved / reopen | Username listed in server configuration `Site:Admins`; checked on every request |
| Editor user | Start device login → browser approval → poll → publish | Secret device code exchanged for scoped user identity |

Navigate to login with a local return path when an action needs authentication. Error feedback must not erase entered metadata unnecessarily. Display upload progress because a game build can take much longer than a normal JSON write.

## Visual design (B.P3, B.M2)

### Version 3 wireframes

![Figure B3. Wireframe v3: Browse (home), desktop and phone, annotated with the feedback each change answers.](figures/wireframe-home-v3.png)

![Figure B4. Wireframe v3: Game page, with the clearer download decision, ratings and the report form.](figures/wireframe-game-v3.png)

![Figure B5. Wireframe v3: Post a game, with the shorter first impression and a v2 → v3 comparison.](figures/wireframe-publish-v3.png)

### Design tokens (colour and type)

| Token | v2 light / dark | v3 light / dark | Why |
|---|---|---|---|
| Caption text `--muted` | #6b6b6b / #9a9a9a | #4d4d4d / #bdbdbd | F05: 8.4:1 contrast on white |
| Faint text `--faint` (placeholders, counts) | #a3a3a3 / #5c5c5c | #6b6b6b / #8f8f8f | F05: was 2.5:1, below the WCAG AA 4.5:1 minimum |
| Divider `--hair` | #dcdcdc / #2a2a2a | #b5b5b5 / #606060 | F06: dark divider 1.4:1 → 3.2:1 |
| Accent `--accent` | none | #6d28d9 / #c084fc | F04: one colour, 7.1:1 and 7.5:1 against the page |
| Label size | 11 px | 12 px | F05 |
| Body text on phones | 15 px | 16 px | F12 |
| Smallest touch target on phones | 28 px | 44 px | F12 (WCAG 2.5.5 / platform guidelines) |

Colour never carries meaning on its own. Selected filters also change fill, "Newest" is a word as well as a colour, and stars are read out as "Rated 4.0 out of 5 by 3 people".

### Version 2 text wireframes (as reviewed)

Kept so the before/after can be compared. These are what the reviewers saw.

```text
HOME — desktop
+------------------------------------------------------------+
| MYENGINE /games       Browse   Post a game       Account     |
+------------------------------------------------------------+
| Discover games                                             |
| [Search............................] [Sort v]               |
| [Tag] [Tag] [Tag]                                           |
| [Cover]       [Cover]       [Cover]                          |
| Title/author  Title/author  Title/author                     |
| Tags/stats    Tags/stats    Tags/stats                       |
|                  [Previous]  1  [Next]                      |
+------------------------------------------------------------+

GAME — desktop
+------------------------------------------------------------+
| Header                                                     |
| Title + author                                             |
| [Large image / screenshot viewer] | Download ZIP            |
| [Thumbnail] [Thumbnail]            | Version / size          |
| Description + tags                 | Like / owner edit       |
| Versions: version, changelog, download                      |
| Comments + authenticated comment entry                     |
+------------------------------------------------------------+

PUBLISH
+------------------------------------------------------------+
| 1. Game details: title, tagline, description, tags           |
| 2. Images: cover and screenshots; labelled file chooser      |
| 3. Build: ZIP, version, changelog; upload progress           |
| Error summary / actionable field feedback                   |
| [Publish]                                                  |
+------------------------------------------------------------+
```

On narrow screens, game cards and the game detail/download region stack vertically, with the download box directly under the screenshots. Keyboard users can use file inputs without drag-and-drop. Theme follows the system light/dark preference. Square edges and mostly monochrome styling match the editor; v3's accent is taken from the CRT panel so the page has one colour, not two competing ones.

## Alternatives and justified choices (B.M2)

| Decision | Alternative | Selected approach and trade-off |
|---|---|---|
| Application stack | Replace backend with Node | Reuse ASP.NET because editor and server already use C#; TypeScript client still provides browser UI |
| Hosting | Separate frontend/API origins | One production origin simplifies cookie/CSRF configuration; independent scaling deferred |
| Persistence | PostgreSQL service | SQLite for single-instance assessment; lower setup cost but weaker multi-instance fit |
| Publishing interface | One dense ungrouped form | Three numbered sections clarify sequence without hiding the whole form; validate server-side |
| Distribution | Browser/WebGL game execution | Downloadable Windows ZIP matches existing runtime and avoids unimplemented browser engine work |
| Navigation accessibility | Repeat all header links before content | Focus-visible skip link to main reduces repeated navigation; keep normal links available |
| Account navigation | Custom ARIA application menu | Ordinary button and links with expanded state and Escape-to-close; avoids pretending to implement menu arrow-key semantics |
| Colour (F04) | Full colour palette | One accent. Keeps the brand shared with the editor; one colour can mean "act here / selected" consistently. |
| Feedback on games (F07) | Written reviews with scores | Star ratings only. Comments already hold written opinions; separate reviews would duplicate them. |
| Rating storage (F07) | Store a running average on Game | Separate Rating table, average computed in the query. Changing or removing a rating stays correct, and one-per-user is a primary key, not code. |
| Moderation (F08) | Admin role column in the database | Admin usernames in server configuration. Nobody can grant themselves admin through the API, and there are only one or two moderators. |
| Reports from one person (F08) | Allow unlimited reports | One open report per user per game (unique index). Re-reporting updates it, so one person can't flood the queue. |
| Adding tables to a live database | Switch to EF Core migrations now | Start-up upgrader that creates missing tables from EF's own script. Enough for new tables; migrations become necessary for column changes (documented limit). |
| Front-end hosting | Separate origins with CORS | Netlify proxy to the API: one origin, so cookies and the CSRF header work unchanged |
| Login without GitHub (F13) | Email + password accounts | Deferred: needs password storage, reset emails and abuse protection. An explanation was added instead. |
| Browser play (F14) | WebGL/WebAssembly build | Rejected for now: a new engine target, not a website feature |

## Data requirements and ERD (B.P3)

![Figure B6. Entity relationship diagram, version 3. Rating and Report (violet) were added after design review.](figures/erd-v3.png)

Rating and Report have explicit foreign keys to Game and User with ON DELETE CASCADE. Deleting a game removes its ratings and reports in the database itself, which HTTP20 checks directly in the SQLite file. Rating also has a CHECK constraint (1–5 stars), so bad data is refused by the database even if the API were bypassed (DB03). For the older tables, relationships above express intended integrity. EF explicitly configures some relationships and infers others. GameTag, Screenshot and Like have scalar GameId without a Game navigation in the current model; verify actual SQLite foreign keys rather than claiming every conceptual edge is enforced. Review deletion cleanup in endpoint code when changing schema.

### Data dictionary

Types below are C# model types mapped by EF to SQLite. Limits describe application validation, not necessarily database column constraints. Required strings are non-null model members; empty string rejection depends on endpoint logic.

| Entity / key | Stored fields | Rules and use |
|---|---|---|
| User / Id:int | GitHubId:long?, Username:string, DisplayName:string, AvatarUrl:string, Bio:string, CreatedAt:DateTime | Unique username/GitHubId; display name ≤50 and bio ≤500 via profile update |
| Game / Id:int | Slug:string, Title:string, Tagline:string, Description:string, CoverPath:string?, DownloadCount:int, CreatedAt/UpdatedAt:DateTime, OwnerId:int | Unique slug; title 1–80, tagline ≤140, description ≤20000; owner references User |
| GameTag / GameId+Name | GameId:int, Name:string | Composite key; lower-case normalised tags, at most 6, each ≤24 |
| Screenshot / Id:int | GameId:int, Path:string, Order:int | Up to 8 per game; order controls gallery; server-generated file path |
| GameVersion / Id:int | GameId:int, Version:string, Changelog:string, FilePath:string, SizeBytes:long, Downloads:int, CreatedAt:DateTime | Version default 1.0, trimmed/truncated to 32; duplicate version checked in endpoint; build ≤1 GiB |
| Like / UserId+GameId | UserId:int, GameId:int, CreatedAt:DateTime | Composite key prevents duplicate likes |
| Comment / Id:int | GameId:int, UserId:int, Body:string, CreatedAt:DateTime | Body 1–2000 after trimming; text rendering rather than trusted HTML |
| ApiToken / Id:int | UserId:int, TokenHash:string, Name:string, CreatedAt:DateTime, LastUsedAt:DateTime? | Unique SHA-256 hash; plaintext returned at issue time only; revocable |
| Rating / UserId+GameId (v3) | UserId:int, GameId:int, Stars:int, CreatedAt/UpdatedAt:DateTime | Composite key = one rating per user per game; CHECK Stars 1–5; FK cascade from Game and User; owner may not rate own game (endpoint rule) |
| Report / Id:int (v3) | GameId:int, ReporterId:int, Reason:string, Details:string, CreatedAt:DateTime, ResolvedAt:DateTime? | Unique (GameId, ReporterId); Reason one of broken, malware, inappropriate, stolen, other; Details ≤1000 and required for "other"; ResolvedAt null = open |

All dates use UTC conversion. Images are stored outside the database; only their relative paths are recorded. PNG/JPEG/GIF/WebP signatures are recognised, with an 8 MiB cap. These checks do not decode images or scan ZIP content. Runtime data and secrets must not be committed.

## Algorithm designs (B.P3)

### Publish a game — FR03 / NFR01 / NFR02

```text
REQUIRE authenticated identity
CHECK cookie-write CSRF header when applicable
READ multipart form under upload size policy
VALIDATE title, tagline, description, tags and screenshot count
REQUIRE build
FOR build, cover and screenshots:
    CHECK declared length and file signature
    SAVE under random server-generated path
    ON validation failure: delete files already saved; return error
GENERATE available slug from title
CREATE game, tags, screenshots and first version associated with owner
SAVE database changes
RETURN published game identifier
```

Known robustness issue: validation rollback is explicit, but a later database exception can still leave files behind; database and filesystem are not one transaction. Unique slug generation is an availability check, so concurrent same-title submissions can race. Record these as future consistency refinements rather than claiming atomic publication.

### Browse — FR01

```text
NORMALISE page >= 1 and pageSize in 1..60
START Games query
IF search supplied: match title, tagline or tag using normalised LIKE input
IF tag supplied: filter by normalised exact tag
SELECT allowed sort mode, default newest
COUNT filtered rows
SKIP previous pages and TAKE page size
PROJECT card DTOs and return pagination metadata
```

Potential edge cases: tied sort values need stable ordering for reliable pagination; very large page numbers need overflow-safe offsets. Verify under seeded tests before claiming completeness.

### Download — FR05

```text
FIND game by slug, otherwise 404
FIND requested version or newest version, otherwise 404
RESOLVE stored path inside upload root
INCREMENT game and version download counters using database updates
CHECK file exists, otherwise 404
RETURN ZIP download
```

A request counted at response creation does not prove the entire download completed. The current implementation increments before checking file existence, so a missing stored file can also inflate counts. Counters indicate requests, not verified unique players; checking existence first is a future refinement.

### Rate a game — FR11

```text
REQUIRE signed-in user
REQUIRE stars between 1 and 5, otherwise 400 "Pick between 1 and 5 stars"
FIND game by slug, otherwise 404
IF user owns the game: 400 "You can't rate your own game"
IF user already rated this game: UPDATE stars and UpdatedAt
ELSE: INSERT rating (UserId, GameId, Stars)
RETURN average (2 dp, null when nobody has rated), count, my rating
```

Average is computed from the Rating rows every time instead of being stored, so changing or clearing a rating can never leave a stale total. "Top rated" sorts by average (unrated last), then by number of ratings, so a game with one 5-star rating does not automatically beat one with twenty 4.8s on a tie.

### Report a game — FR12

```text
REQUIRE signed-in user
NORMALISE reason; REQUIRE it is one of the five allowed reasons
REQUIRE details ≤ 1000 characters; REQUIRE details when reason = other
FIND game by slug, otherwise 404
IF user owns the game: 400 "edit or delete it instead"
IF this user already reported this game:
    UPDATE reason, details, time; set ResolvedAt = null (reopen)
ELSE: INSERT report
RETURN ok
ADMIN QUEUE: IF username not in Site:Admins → 403
    LIST open reports newest first, with open-report count per game
    RESOLVE / REOPEN sets or clears ResolvedAt
```

### Device login — FR09

![Figure B7. Editor device approval and publishing sequence.](figures/device-login.png)

Requests expire after ten minutes and are in-memory. Sequential completion removes both lookups. Concurrent approval/poll requests need additional atomicity review; the current unit case does not prove single-use behaviour under concurrency.

## Accessibility and inclusivity plan (B.P3)

Use semantic main/header/nav, labelled fields, visible focus and readable errors. Version 2 added a bypass link and Escape handling with focus return on the account menu. Version 3 fixed what the reviewers found:

- **Contrast:** all text tokens are at least 4.5:1 in both themes (F05, F06).
- **Touch targets:** at least 44 × 44 px on phones and other coarse pointers (F12).
- **Focus ring:** a 3 px accent outline, visible on both themes.
- **Star picker:** a real radio group, so it works with Tab and the arrow keys and is announced as "3 stars".
- **Report form:** a labelled fieldset with an alert for errors.

Still to test by hand: tab order through the whole publish flow, screen-reader names, 200% zoom and 320 CSS-pixel reflow. The site is not described as WCAG conformant without that audit. The [WCAG reference](https://www.w3.org/WAI/WCAG22/quickref/) informs these checks.

English text and Windows downloads currently limit audience reach. Explain the platform before download, avoid assuming fast broadband, show file sizes/progress, and plan localisation if users request it. System fonts provide a fallback when custom fonts are unavailable.

## Reused components and third-party dependencies (B.P3)

| Component | Reuse | Responsibility |
|---|---|---|
| React / React DOM / Router | Client rendering and navigation | Track versions/licences in lockfile; route and focus tests |
| Vite / TypeScript / oxlint | Build, type checking and static analysis | Toolchain maintenance and reproducible installation |
| ASP.NET / EF Core SQLite | API, auth, ORM and database provider | Configuration, authorisation and persistence tests |
| GitHub OAuth | External identity | Secrets, callback configuration and outage behaviour |
| Existing editor SiteClient | API consumer and publishing UI | Keep contracts compatible; protect local token |
| Shared UI/API helpers | Cards, avatars, errors and uploads | Consistent behaviour and accessible markup |
| React Bits CRTWarp | Copied JavaScript/CSS shader component with local TypeScript declarations | MIT + Commons Clause licence retained beside source; isolated decorative region, pause control, reduced motion and 30 FPS / 1.5 DPR limits |
| Netlify (v3) | Static hosting, HTTPS, proxy rules (`Website/Client/netlify.toml`) | Keep proxy target in sync with the API host |
| Docker base images + Render (v3) | `node:24-alpine`, `dotnet/sdk:10.0`, `dotnet/aspnet:10.0`; Render Blueprint (`render.yaml`) | Rebuild for security updates; secrets only in host settings; persistent disk needed for real use |

Package licences should be checked with a licence-audit tool before public distribution; this table lists the main dependencies, not a full audit.

## Design review and justification of changes (B.P4, B.M2)

Version 2 was reviewed in person by Төгөлдөр, a graphic designer, and Түвшинжаргал, a non-developer who stands in for a typical player. Choosing one visual specialist and one ordinary user was deliberate: one looks at how the site looks, the other at whether it makes sense. Their 14 comments are in the feedback decision register with a decision and reason for each.

The changes were prioritised by **impact on the core journeys** (find → judge → download; sign in → publish) and by **cost**:

- **Contrast, size and spacing (F03, F05, F06, F12):** cheap, affect every page, and fixed measurable failures (2.5:1 text, 28 px targets). Done first.
- **Clarity (F01, F02, F09, F10, F11):** the problems Түвшинжаргал described were about not knowing what to do next. They were fixed with words and layout, with no new features, so the publish form keeps every capability but shows less at once.
- **New features:**
  - Ratings (F07) were accepted because they help players choose, which is the site's main purpose.
  - Reports (F08) were accepted because they lower the proposal's highest risk (unsafe uploads).
  - Both needed full stack changes: tables, API, UI and tests.
- **Rejected or deferred:** browser play (F14) and non-GitHub login (F13) each cost more than the rest of the refinement combined and add new risk. Their reasons and the conditions for revisiting them are recorded rather than dismissed.

How the changes help the requirements: FR01/FR05 (discovery and the right download) gained ratings and clearer version choice; FR03 (publishing) is easier to start; NFR04 (usability) now has measured contrast and target sizes; the new FR11/FR12 cover the two accepted feature requests. Versions 1 and 2 are kept unchanged by the learner and are available on request.

## Refined home page and interaction decisions (B.M2)

The CRT effect is decorative and isolated from the search form and game list. It is lazy-loaded so its shader source is split from the main client bundle. On desktop, a two-column layout keeps the introduction/search on the left and the CRT on the right; below 860 CSS pixels it stacks. A labelled pause/resume button exposes state through aria-pressed. Reduced-motion preference produces a still image; if WebGL2 is unavailable, the dark panel remains while search and content stay usable. Rendering skips offscreen and hidden-document work.

Compared with a full-page animated background, a separate panel avoids drawing moving shapes behind reading text and limits the rendering area. Compared with removing animation entirely, the chosen option retains a visual connection to a game engine while giving users control. Design review did not object to the CRT panel; v3 reuses its violet as the site accent (F04).

## Design principle confirmed in review round 2 (B.M2)

The reviewers saw version 3 and judged the accent colour a "great choice" that supports the hero animation (F15). They also concluded that more animation would dilute the design and put users off (F16): "a simple, authentic site beats a classy site" for this purpose (F17). This becomes the rule for future visual changes: a change has to help someone find, judge, download or post a game, not just decorate. The one animation stays contained, pausable and still under reduced motion.

## Publishing flowchart (B.P3)

![Figure B8. Publishing flow, validation failures and database/filesystem consistency limitations.](figures/publish-flow.png)
