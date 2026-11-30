# Submission overview and evidence map

Unit 25: Full Stack Development. Version 3, 30 November 2026. Project: MyEngine Games, the approved alternative to the Dern-Support scenario. This document covers Learning Aims B and C; Learning Aim A is submitted separately.

## How this pack is organised

1. **Proposal:** business problem, scope, requirements, KPIs with results, risks.
2. **Design specification:** what changed after review, architecture, deployment, wireframes, ERD, data dictionary, pseudocode, accessibility, reuse, justification.
3. **Requirements:** FR01–FR12, NFR01–NFR08 with evidence for each.
4. **Review and acceptance:** client approval, both design reviews, the 14-item feedback decision register, user acceptance session 1.
5. **Development:** layers, every iteration including the feedback-driven iteration 3 with before/after screenshots, deployment, development log.
6. **Testing:** strategy, 40 automated cases plus upgrade/deployment/browser checks, user testing, manual checks, defect register.
7. **Evaluation:** requirements and KPIs, effectiveness, efficiency, process quality, conclusions, future development.

## Brief-to-evidence mapping

| Criterion | What the brief asks for | Where the evidence is | Status |
|---|---|---|---|
| B.P3 | Proposal: context, solution, FR/NFR, KPIs, risks | Proposal; requirements | Complete |
| B.P3 | Designs: requirement specs, algorithms, visual design, data design, accessibility, reuse | Design spec: Figures B1–B8, pseudocode for publish/browse/download/rate/report, ERD v3 + data dictionary, design tokens, accessibility plan, reuse table | Complete |
| B.P4 | Review designs with at least two people; record feedback | Review section: Төгөлдөр (graphic designer) and Түвшинжаргал (player), in person, 18–24 Nov; 14 comments | Complete |
| B.M2 | Refine designs in response to feedback and justify changes | Feedback decision register (accept/defer/reject with reasons); design spec "What changed from version 2" and "Design review and justification"; review round 2 confirming the changes (F15–F19); v2 kept in `revisions/v2-2026-11-18` | Complete |
| C.P5 | Full stack solution using a deployment stack | React/TypeScript + ASP.NET Core + EF Core/SQLite + file store + editor client; live over HTTPS from the learner's PC (Cloudflare tunnel, GitHub OAuth); downloadable editor via GitHub Releases; container route prepared | Complete |
| C.P6 | Test with several methods including test plans and unit test cases; document defects | 40 automated cases (unit, database, HTTP, OAuth), upgrade and origin checks, before/after browser metrics, user acceptance session, defect register | Complete. Manual keyboard/screen-reader checks pending |
| C.M3 | Iterative development; feedback used to produce an updated version | Iterations 1–4; iteration 3 driven by F01–F14 (before/after screenshots and metrics); iteration 4 (editor download, hosting); round 2 review confirming both | Complete |
| BC.D2 | Evaluate the refined solution against requirements: efficiency, effectiveness, conclusions, future | Evaluation chapter | Complete. KPIs K2, K3, K5, K7 not measured; stated as such |

The assessor decides achievement; this table only shows where each piece of evidence is.

## Versions and supporting files

| Item | Location |
|---|---|
| Version 1 documents | `revisions/before-2026-11-18-update` |
| Version 2 documents (as reviewed) | `revisions/v2-2026-11-18` |
| Version 3 documents | `MyEngine-Learning-Aims-A-v3.docx`, `MyEngine-Learning-Aims-B-C-v3.docx` |
| Before/after screenshots | `figures/feedback/before-.png`, `after-.png` |
| Design figures v3 | `figures/erd-v3.png`, `wireframe-*-v3.png`, `deployment-v3.png` (source `figures/src/design-v3.html`) |
| Logs | `evidence/` (30 November logs are current) |
| Reproduction scripts | `capture-site.mjs` (seed + screenshot + metrics), `render-design-figures.mjs`, `export-word.py` |
| Source | `Website/Client`, `Website/Server`, `Website/Tests`, `Editor/Publishing`; deployment files `Website/Dockerfile`, `render.yaml`, `Website/Client/netlify.toml` |
| Source snapshot | `submission/MyEngine-Unit25-source-2026-11-30.zip` (53 files) with `source-manifest-sha256.csv` |

## Still to do before hand-in

1. **Mark the GitHub release v0.1.0 as the latest release** (untick pre-release) so the site's download button works, then sign in once on the live site and take screenshots of the hosted site for C.P5.
2. **Optional, but strengthens C.P6/BC.D2:** a short timed task session (template in the review section) to put numbers on K2/K3.
3. **Add the exact dates** of the design review and user session if you have them (messages, photos, calendar).
4. **Cover sheet and the centre's declaration.** AI assistance was used for code changes, document drafting, figure production and verification. All reviewer and tester information comes from the learner's own account of the sessions.
