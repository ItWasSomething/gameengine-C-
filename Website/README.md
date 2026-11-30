# MyEngine Games — the website

A site where people post games made with MyEngine: screenshots, a description,
tags, and a downloadable Windows build (`.zip`). Visitors browse, search,
like, comment and download; creators upload new versions over time — from the
browser, or straight from the editor with **File → Publish to MyEngine Games**.

```
Website/
├─ Server/   ASP.NET Core API (.NET 10) + SQLite (EF Core) + file uploads
└─ Client/   React + TypeScript (Vite) — the actual web pages
```

## Run it locally

You need the .NET 10 SDK and Node.js 20+.

Use a Node version compatible with the installed Vite toolchain (Node 24 is
verified on this machine). The Windows PATH may select an old nvm shim even
when invoking npm from Program Files. Before client commands, select it with:

```powershell
$env:PATH = 'C:\Program Files\nodejs;' + $env:PATH
```

Assessment documentation and evidence: [Unit 25 pack](../docs/assessment/README.md).
Run the website's executable unit/database/HTTP checks from the repository root:

```powershell
dotnet run --project Website/Tests/Website.Checks.csproj
```

The HTTP checks launch isolated local servers with temporary data and do not
use the existing site database. OAuth checks exercise the real callback,
session cookie, GitHub account creation, browser publishing and editor token
publishing with simulated GitHub HTTP responses. Live GitHub authorization
still requires the OAuth App setup below.

**Terminal 1 — the API** (http://localhost:5080):

```powershell
dotnet run --project Website/Server
```

**Terminal 2 — the site** (http://localhost:5173, hot reload):

```powershell
cd Website/Client
npm install        # first time only
npm run dev
```

Open http://localhost:5173. Vite forwards `/api`, `/auth`, `/media` and
`/signin-github` to the API, so the browser sees one site and the login cookie
just works.

Until GitHub login is set up (below), the sign-in page shows a **dev-only
sign-in** that takes any username — enough to try posting, liking and
commenting. It only exists when the server runs in Development.

## Set up "Sign in with GitHub"

1. GitHub → **Settings → Developer settings → OAuth Apps → New OAuth App**.
   - Homepage URL: `http://localhost:5080`
   - Authorization callback URL: `http://localhost:5080/signin-github`
2. Copy the **Client ID**, generate a **Client secret**.
3. Store them with .NET user-secrets (kept outside the repo, so they can't be
   committed by accident):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File Website/Configure-GitHubLogin.ps1
   ```
4. Restart the server. The sign-in page now shows **Continue with GitHub**.

If you open the Vite dev site on port 5173, register `http://localhost:5173/signin-github`
as an additional callback and start sign-in from that same address. User secrets
are loaded when the ASP.NET server runs in Development.

## Publishing from the editor

In the editor: **File → Publish to MyEngine Games…** → **Sign in in browser**.
The editor opens `/device?code=XXXX-XXXX`; you approve it there (signed in with
GitHub), and the editor receives its own API token. It never sees your GitHub
password or session. Then **Build & Publish** builds the game and uploads it —
as a new game the first time, as a new version after that.

Signed-in editors are listed (and can be revoked) on the site's **Settings** page.
The editor's website URL defaults to `http://localhost:5080`; change it in the
Publish window once the site is deployed.

## How it works

| Piece | Where |
|---|---|
| Tables: users, games, tags, screenshots, versions, likes, comments, ratings, reports, API tokens | `Server/Data/Models.cs` |
| Browse/search/sort (incl. `sort=rated`), create, edit, versions, downloads, likes, comments | `Server/Api/GameEndpoints.cs` |
| Star ratings (1-5, one per user, not on your own game) and "Report this game" + the admin queue | `Server/Api/CommunityEndpoints.cs` |
| Who's an admin (usernames in `Site:Admins`, comma-separated) | `Server/Auth/Admins.cs` |
| Adds tables that are new since a `site.db` was created (runs on start-up) | `Server/Data/SchemaUpgrade.cs` |
| Sign in/out, profiles, settings, editor device login | `Server/Api/UserEndpoints.cs`, `Server/Auth/` |
| Uploads (type checked by file content, random names) | `Server/Storage/FileStore.cs` |
| Pages | `Client/src/pages/` |

Security choices worth knowing:
- **Cookies** are HttpOnly + SameSite=Lax, and every cookie-authenticated
  write must carry an `X-MyEngine: 1` header (other websites can't add custom
  headers, so they can't forge requests — CSRF protection).
- **API tokens** for the editor are stored as SHA-256 hashes only.
- **Uploads**: images must really be PNG/JPEG/GIF/WebP and builds must really
  be zips (checked by their first bytes), with size limits (8 MB per image,
  1 GB per build) and random file names.
- **Rate limits** on uploads, comments, ratings, reports and device-login starts.
- **Reports** are visible only to admins (`/admin/reports`); creators never see
  who reported them. One open report per person per game.
- Downloads are counted with a single SQL `UPDATE`, so simultaneous downloads
  don't lose counts.

Data lives in `Server/App_Data/` (`site.db` + `uploads/`). It's git-ignored;
back up that folder to back up the site.

## Host it on your own PC (Cloudflare quick tunnel)

```powershell
winget install Cloudflare.cloudflared          # once
powershell -File tools/host-site.ps1 -Rebuild  # from the repo root; Ctrl+C stops
```

The script publishes the site to `%LOCALAPPDATA%\MyEngineGames\app`, keeps data
in `...\data` (back this up), starts a tunnel and prints the public
`https://<random>.trycloudflare.com` address (also saved in `current-url.txt`).
The site is only up while the PC is on and the script runs.

GitHub sign-in: create an OAuth app (github.com/settings/applications/new) with
Homepage `<address>` and callback `<address>/signin-github`, then save
`%LOCALAPPDATA%\MyEngineGames\secrets.json`:

```json
{ "GitHubClientId": "...", "GitHubClientSecret": "...", "Admins": "your-github-username" }
```

A quick tunnel's address changes every time the script starts, so update the
OAuth app's two URLs after each restart. For a permanent address use a named
Cloudflare tunnel (needs a domain on a free Cloudflare account) or a host below.

## The downloadable editor (Get MyEngine page)

`powershell -File tools/package-editor.ps1 -Version 0.1.0` builds
`artifacts/editor-dist/MyEngine-Editor-win64.zip`: the editor as `MyEngine.exe`,
a ready-built game player in `Player/` (so Build Game needs no .NET SDK), the
sample project, and `Samples/Movement Shooter/` (the FPS mode as a playable game:
a player copy whose `game.json` has `"mode": "fps"`). Upload it to a GitHub release with exactly that file name; the
site's `/get` page links to `releases/latest/download/MyEngine-Editor-win64.zip`,
which always serves the newest release.

## Deploying: Netlify (pages) + Render (API)

Netlify can host the React pages but can't run ASP.NET, so the API runs in a
container and Netlify *proxies* the dynamic paths to it. The browser only
ever sees the Netlify address, so cookies and the CSRF header work exactly as
in development (no CORS).

| File | What it does |
|---|---|
| `Client/netlify.toml` | Build settings + proxy rules for `/api`, `/auth`, `/media`, `/signin-github`, SPA fallback |
| `Dockerfile` | Builds the client and server, runs the API on port 8080 with data in `/var/data` |
| `../render.yaml` | Render Blueprint for the container (secrets are entered in Render, never committed) |

1. **Render:** New → Blueprint → this repo. When asked, set:
   - `Site__ForceOrigin` and `Site__PublicUrl` = your Netlify address, e.g. `https://myengine-games.netlify.app`
   - `Site__Admins` = your GitHub username (who can see reports)
   - `GitHub__ClientId` / `GitHub__ClientSecret` from a GitHub OAuth app whose
     callback URL is `https://<your-netlify-address>/signin-github`
2. **Netlify:** Base directory `Website/Client`. Replace `YOUR-BACKEND` in
   `netlify.toml` with the Render address (`https://<name>.onrender.com`), redeploy.
3. Open `https://<your-netlify-address>/api/health` → `{"ok":true}`, then sign in.

Why `Site__ForceOrigin`: behind Netlify's proxy the API sees its own Render host
name, and OAuth would build its callback (and set the cookie) for that host.
The setting pins both to the public address. Leave it unset everywhere else.

**Storage:** Render's free plan has no persistent disk — the database and uploads
are wiped on every redeploy. Fine for a demo; for real use, add the disk that's
commented out in `render.yaml` (paid) and back up `/var/data`.

### Any other host

`npm run build` in `Client/` writes the pages into `Server/wwwroot/`, so one
ASP.NET process can serve pages and API from one origin:
`dotnet publish Website/Server -c Release -o out`, run it behind HTTPS (Caddy,
nginx, …), and set `Site__PublicUrl`, `Site__DataPath` (persistent folder),
`Site__Admins` and the GitHub settings as environment variables.

## Database changes

The database is created on first run (`EnsureCreated`), and `SchemaUpgrade`
adds any *new tables* to an existing `site.db` on start-up — that's how ratings
and reports appeared on sites created before them. It can't change existing
tables: before the first change to an existing column, switch to EF Core
migrations.
