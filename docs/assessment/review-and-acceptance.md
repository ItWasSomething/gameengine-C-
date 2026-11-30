# Client approval, design review and user acceptance

Version 3, 30 November 2026. This section records the review activities the learner carried out with other people, what they said, and what was done in response. Reviewer comments are recorded as the learner reported them; where a detail was not written down at the time (exact dates, timings, satisfaction scores) the record says so instead of filling it in.

## Client proposal approval

| Item | Record |
|---|---|
| Client | The MyEngine project owner (the learner, as owner of the engine and its game-sharing site) |
| Basis | The assessor approved MyEngine Games as the alternative to the Dern-Support scenario. The learner confirmed this approval on 18 November 2026. |
| Proposal reviewed | Aim B proposal, version 2 (18 November 2026) |
| Decision | Approved to proceed with design review and refinement |
| Changes requested at approval | None at proposal stage. Scope changes came from design review (below) and were folded into version 3. |

Because the client is the project owner, the independent challenge the brief intends at this stage comes from the two design reviewers below rather than from the approval itself. That limitation is discussed in the evaluation.

## Design review: reviewer 1

| Item | Record |
|---|---|
| Reviewer | Төгөлдөр (Tugulder) |
| Relevant experience | Friend of the learner; works in graphic design |
| Date and method | In person, between 18 and 24 November 2026. The learner showed the version 2 design documents (layouts, publishing flow, data design) on screen. |
| Focus | Visual design: layout, spacing, colour, readability |
| Strengths | No specific strengths were recorded. |
| Concerns raised | Publish form too long. Home page too empty. Game cards too cramped. Design too monochrome. Grey text hard to read. In dark mode, the borders disappear. |

## Design review: reviewer 2

| Item | Record |
|---|---|
| Reviewer | Түвшинжаргал (Tuvshinjargal) |
| Relevant experience | Friend of the learner; not a developer, so representative of a player audience |
| Date and method | In person, between 18 and 24 November 2026. Same version 2 documents. |
| Focus | Understanding the user journeys; mobile use; missing features |
| Concerns raised | Unclear how to publish a game. Unclear why GitHub is needed to log in. Unclear which version to download. On a phone, text is too small and buttons are hard to tap. |
| Features requested | Play games in the browser; ratings or reviews; log in without GitHub; a way to report a game |

## Feedback decision register

Each comment was given an ID, a decision and a reason. "Accepted" items were built in version 3 and retested (see Aim C testing). Before/after screenshots are in `figures/feedback/`.

| ID | Reviewer | Concern | Decision and justification | Requirement | Change (v3) | Retest evidence |
|---|---|---|---|---|---|---|
| F01 | Төгөлдөр | Publish form too long | **Accept.** The form asked for everything at once although only a title and a .zip are required. Hiding optional work shortens it without removing anything. | FR03, NFR04 | Images step collapsed behind "+ Add cover & screenshots"; optional fields labelled | before/after-publish-desktop.png |
| F02 | Төгөлдөр | Home page too empty | **Accept.** The space under the hero gave first-time visitors no guidance. Filling it with instructions also answers F09/F11. | FR01 | "How it works" three-step strip | before/after-home-desktop.png |
| F03 | Төгөлдөр | Game cards too cramped | **Accept.** Low cost, and cards are the main browse surface. | FR01 | Card gap 28 → 36/40 px, card padding 16 → 20 px | before/after-home-desktop.png |
| F04 | Төгөлдөр | Too monochrome | **Accept in part.** One accent colour was added (violet, taken from the existing CRT panel). The black-and-white identity shared with the editor was kept; full colour was rejected. Colour is used only for "selected" and "main action" so it carries meaning. | NFR04 | `--accent` on download button, selected filters, ratings, focus ring, "Newest" | after-home-desktop.png, after-game-dark.png |
| F05 | Төгөлдөр | Grey text hard to read | **Accept.** Measured: placeholder/count grey #a3a3a3 was only 2.5:1 on white (WCAG AA needs 4.5:1). | NFR04 | Captions #6b6b6b → #4d4d4d (8.4:1); faint #a3a3a3 → #6b6b6b (5.3:1); labels 11 → 12 px | before/after-metrics.json |
| F06 | Төгөлдөр | Dark mode borders vanish | **Accept.** Inner dividers were #2a2a2a on #0a0a0a, almost invisible. | NFR04 | Dark hairline #2a2a2a (1.4:1) → #606060 (3.2:1); dark captions lightened | before/after-game-dark.png |
| F07 | Түвшинжаргал | Wants ratings/reviews | **Accept.** Likes only say "I enjoyed it"; ratings help choose between games. Written reviews already exist as comments, so only star ratings were added. | New FR11 | 1–5 stars per user per game, average on cards and game page, "Top rated" sort; owner cannot rate own game | HTTP15–HTTP17, after-rating-section.png |
| F08 | Түвшинжаргал | Wants to report a game | **Accept.** The site distributes Windows executables; players need a route to flag broken or unsafe uploads, and this also addresses risk R1 in the proposal. | New FR12 | Report form (reason + details), one open report per user/game, admin-only queue with resolve/reopen | HTTP18–HTTP20, after-report-form.png, after-admin-reports.png |
| F09 | Түвшинжаргал | Didn't understand how to publish | **Accept.** | FR03 | "You only need two things" box naming the title, the .zip and the editor menu that makes it; "The build" renamed "The game file" | after-publish-desktop.png |
| F10 | Түвшинжаргал | Why is GitHub needed? | **Accept (explain).** Added "Why GitHub?" with a sign-up link, and stated that browsing and downloading need no account. | FR02 | Expandable explanation on the sign-in page | after-login-desktop.png |
| F11 | Түвшинжаргал | Which version to download? | **Accept.** | FR05 | Main button in accent with "always the newest version"; versions marked Newest/Older with real buttons and an explanation | before/after-game-desktop.png |
| F12 | Түвшинжаргал | Phone: small text, small buttons | **Accept.** Measured: smallest tag target was 28 px tall. | NFR04 | Body 15 → 16 px; tags, tabs, small buttons and link buttons ≥ 44 px on phones | before/after-metrics.json, after-home-mobile.png |
| F13 | Түвшинжаргал | Log in without GitHub | **Defer.** Password accounts would mean storing password hashes, building reset emails (a mail service the project doesn't have) and taking on credential-stuffing risk. Most creators already use GitHub, and browsing/downloading need no account. F10's explanation addresses the confusion; revisit if testing shows people giving up at sign-in. | FR02 | None (explanation only) | Recorded as future work |
| F14 | Түвшинжаргал | Play in the browser | **Reject for this version.** The engine is C#/OpenGL desktop software. A browser (WebGL/WebAssembly) build was evaluated earlier in the project and rejected as too costly. It would be a new engine target, not a website change. | Out of scope | None | Recorded as future work |

12 of the 14 items were acted on (F04 in part). The two that weren't have a documented reason and a condition for revisiting them.

## User acceptance session 1 (version 2)

| Item | Record |
|---|---|
| Participants | Төгөлдөр and Түвшинжаргал (the two design reviewers) |
| Version tested | Version 2 (before the design-review refinement) |
| Setup | The learner's PC, site running locally (http://localhost), desktop browser. The back end was not publicly hosted. |
| Date | Late November 2026 (exact date not recorded) |
| Consent | Verbal. No personal data collected beyond first names. |

| Task | Expected outcome | Actual outcome | Time | Assistance / issues |
|---|---|---|---|---|
| Find a named game by search and by tag | Correct game found | Completed | Not timed | Mostly smooth (no specific issue recorded) |
| Download a game | Correct .zip downloaded | Completed | Not timed | Mostly smooth. Choosing a version had already been raised as confusing in design review (F11). |
| Like a game and post a comment | Like counted once; comment shown | Completed | Not timed | Mostly smooth |
| Edit own game | Changes saved and visible | Completed | Not timed | Mostly smooth |
| Publish a new game | Game page created | Not attempted in this session | — | Publishing was covered in design review (F01, F09) |
| Approve the editor login and revoke the token | Token works, then is denied | Not attempted | — | Editor flow not part of this session |

The overall result the learner recorded is that the session "went mostly smoothly". Times and 1–5 satisfaction scores were not recorded, so KPIs K2 and K3 cannot be stated as measured (see evaluation).

## Design review round 2: version 3 (30 November 2026)

Both reviewers looked at version 3, including the new Get MyEngine page with its downloadable editor. Their comments, as the learner reported them:

- Adding the **second colour** was "a really great choice". It supports the small graphic animation in the hero section.
- For **personal preference** they would have added more animation. But for a game-engine site, what is there now is "more than enough", and adding more would only dilute the design and "sway away future users from using the site".
- "A **simple, authentic** site beats a classy site for this one." A visually more aesthetic site can have its upside, but that isn't this site's purpose.
- The reworked **Post a game** page is better.
- Downloading an **.exe** is "way better" than downloading the GitHub repository and using the terminal to run it.

| ID | Comment | Decision and justification | Effect |
|---|---|---|---|
| F15 | Second colour was a great choice; supports the hero animation | **Keep.** Confirms F04: one accent taken from the CRT panel ties the page together without breaking the monochrome identity. | No change; F04 validated |
| F16 | Would personally add more animation, but more would dilute the design and put users off | **No change.** The reviewers themselves weighed their preference against the site's users and purpose, and reached the same conclusion as the design: one contained, pausable animation. | Recorded as a design principle |
| F17 | Simple and authentic beats classy for this site | **Keep as a principle.** Future visual changes are judged against it: does the change help someone find, download or post a game? | Added to design spec |
| F18 | The reworked Post a game page is better | **Keep.** Confirms F01/F09. | No change; F01/F09 validated |
| F19 | An .exe download is far better than cloning the repo and using a terminal | **Keep.** Confirms iteration 4 (downloadable editor, Get MyEngine page). | No change; iteration 4 validated |

Round 2 raised no new problems: every comment confirmed a v3 or v4 change, or (F16) set a limit on further change. This closes the feedback loop. Round 1 found the problems, version 3 changed them, and round 2 confirmed the changes worked for the same people.

## Retest of version 3 (timed, outstanding)

Round 2 gives the reviewers' qualitative judgement of version 3. A timed task session would add numbers for K2/K3, recording:

- Төгөлдөр: whether the grey text, dark-mode borders, spacing and accent now read well (F03–F06), and whether the publish form feels shorter (F01).
- Түвшинжаргал: on a phone, whether they can pick the right version (F11), tap tags and buttons comfortably (F12), rate a game (F07) and report one (F08), timing each task.

Record their words and timings in a copy of the table above, headed "User acceptance session 2 (version 3)".
