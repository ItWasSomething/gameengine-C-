# Executed evidence

Recorded during the 9 November 2026 assessment-pack work in the supplied Windows workspace.

| File | Executed command | Result |
|---|---|---|
| automated-checks.txt | dotnet run --project Website/Tests/Website.Checks.csproj | 27 passed, 0 failed; process exit 0 |
| client-build.txt | npm run build with Program Files Node first on PATH | TypeScript and Vite build passed |
| client-lint.txt | npm run lint | Exit 0 with 14 warnings; not warning-free |
| server-publish.txt | dotnet publish Website/Server -c Release -o artifacts/website | Release packaging passed |

Environment observed: Windows PowerShell, .NET SDK 10.0.401, Node 24.13.1, Vite 8.3.5. The incompatible PATH-selected Node was 18.20.8. Installed versions differ from some package.json minimum/range entries; the lockfile and actual command output describe this run.

The published folder is a generated artefact excluded from Git. The client was rebuilt after the HTTP suite stopped to avoid Windows static-file watcher locks. Logs show the final successful runs; earlier failures and resolutions are recorded in the testing document.

The original evidence set did not contain screenshots. The version 2 pack now embeds developer screenshots captured 12 November in figures/. No client signatures, reviewer responses, public deployment records or user timings have been supplied. Add real evidence after performing those activities, naming files by task/date/version. Do not put credentials or tokens in screenshots or logs.

## Current revision

See current-evidence-summary.md for dated 18 November runs: 33 checks passed outside the restricted process context, the initial restricted failure log, successful build/release packaging and 15 lint warnings. Word validation opened both v2 documents and exported PDFs. Human acceptance remains unperformed as confirmed by the learner.
