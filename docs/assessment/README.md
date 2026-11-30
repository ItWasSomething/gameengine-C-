# Unit 25: Full Stack Development — MyEngine Games

Version 3, 30 November 2026. MyEngine Games (the game-sharing website and the editor's publishing integration) is the assessor-approved alternative to the Dern-Support scenario. The graphics engine itself is outside this unit.

## Hand-in files

- `MyEngine-Learning-Aims-A-v3.docx` / `.pdf`: Aim A evaluative report
- `MyEngine-Learning-Aims-B-C-v3.docx` / `.pdf`: Aims B and C (proposal, designs, reviews, development, testing, evaluation)

## Sources (the Word files are generated from these)

1. [Aim A: evaluative report](aim-a-report.md)
2. [Submission overview and evidence map](submission-status.md)
3. [Aim B: proposal](aim-b-proposal.md)
4. [Aim B: design specification](aim-b-design.md)
5. [Requirements](requirements.csv)
6. [Client approval, design review, feedback register, user acceptance](review-and-acceptance.md)
7. [Aim C: development, iterations, deployment](aim-c-development.md)
8. [Aim C: testing](aim-c-testing.md)
9. [Current evidence](evidence/current-evidence-summary.md)
10. [Aim C: evaluation](aim-c-evaluation.md)

## Regenerating

From the repository root:

```powershell
dotnet run --project Website/Tests/Website.Checks.csproj                  # 40 checks
node docs/assessment/render-design-figures.mjs                            # ERD, wireframes, deployment figure
# before/after screenshots: start a Development server with an empty Site__DataPath
# (and Site__Admins=ember), then:
node docs/assessment/capture-site.mjs http://127.0.0.1:5090 docs/assessment/figures/feedback after
cd docs/assessment
python -I export-word.py --part a  --output MyEngine-Learning-Aims-A-v3.docx
python -I export-word.py --part bc --output MyEngine-Learning-Aims-B-C-v3.docx
powershell -File validate-word.ps1                                        # opens in Word, writes PDFs
python check-pdf-layout.py                                                # page bounds + contact sheets
```

## Versions

- v1 (9 Nov): `revisions/before-2026-11-18-update`
- v2 (18 Nov, the version the reviewers saw): `revisions/v2-2026-11-18`
- v3 (30 Nov): this folder

## Before hand-in

See "Still to do before hand-in" in [submission-status.md](submission-status.md): add the Netlify URL (and ideally host the back end), add exact session dates if known, attach the cover sheet and declaration.
