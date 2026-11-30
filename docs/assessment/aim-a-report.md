# Aim A — Applications and considerations for full stack development (A.P1, A.P2, A.M1, A.D1)

Audience: owner of Soume Computing. Context: junior developer recruitment exercise. Version 3, revised 30 November 2026. Unit 25: Full Stack Development, Learning Aim A.

## Purpose and fundamental concepts (A.P1)

A full stack solution coordinates a user interface, server-side rules, persistent data and the environment that delivers them. It is useful when people need shared, controlled information rather than an isolated document or a static advertisement. The important property is the cooperation of these layers; employing one developer for every layer is a staffing choice, not a technical requirement.

For MyEngine Games, a visitor selects a game in a React interface. The browser sends an HTTP request to an ASP.NET API, which queries SQLite through Entity Framework Core and returns JSON. React presents the response. A creator's publish request also includes files: the server checks identity, ownership and input, saves metadata in the database and stores binary assets on disk. Returning a successful page without persisting the version would fail the user's objective even if the interface looked correct.

HTTP methods communicate intent: GET reads games, POST creates a version, PATCH updates metadata and DELETE removes permitted content. Status codes distinguish outcomes such as unauthenticated (401), forbidden (403), missing (404) and rate-limited (429). Authentication establishes identity; authorisation checks whether that identity may change a particular game. Client-side validation improves guidance, while server-side validation is essential because another HTTP client can bypass the browser entirely.

Relational storage represents entities and relationships with primary keys, foreign keys and uniqueness constraints. Game tags form a one-to-many set under a game; likes use a composite user/game key so a user cannot accumulate repeated likes. Binary downloads belong outside JSON responses and are streamed as files. Transport encryption protects the network connection; hashing API tokens reduces the consequence of a database leak but does not stop misuse of a token stolen from the editor itself.

## Tools and deployment technologies (A.P1)

HTML provides document structure, CSS controls layout and responsive presentation, and JavaScript drives interaction. TypeScript checks interface shapes before deployment; it does not validate untrusted JSON at runtime. React enables reusable cards, forms and account state. Vite bundles the client for deployment. These tools reduce repeated interface work, although dependency upgrades and browser testing add maintenance costs.

C# and ASP.NET Core supply API routing, authentication middleware and dependency injection. EF Core translates data queries and maps relationships. SQLite reduces setup and operational complexity for a small deployment, but a file database and local uploads complicate distribution across multiple application instances. A separate database service and object storage become more attractive when concurrent writes, availability or storage growth justify the extra operational work.

Git records changes and supports review and rollback. Automated builds, static analysis, unit tests and HTTP integration tests catch different failures: a successful TypeScript build cannot prove that another user's game is protected. A deployment pipeline should build both halves, run these checks, create an artefact, configure secrets separately and release to a staging environment before production. Hosting also needs TLS, persistent storage, backups, monitoring and a tested recovery process; copying source files to a host does not demonstrate a reliable service.

### The tools by layer

| Layer | Common tools | What they do | Typical alternative and trade-off |
|---|---|---|---|
| Presentation | HTML, CSS, JavaScript/TypeScript; React, Vue, Angular | Structure, layout, interaction; reusable components | Server-rendered pages (PHP, Razor): simpler, less interactive |
| Build | Vite, webpack, npm | Bundle, minify, manage packages | No build step: fine for small sites, harder to scale |
| Application / API | ASP.NET Core (C#), Node/Express, Django, Laravel | Routing, validation, authentication, business rules | Serverless functions: no server to manage, but cold starts and vendor lock-in |
| Data | SQLite, PostgreSQL, MySQL, SQL Server; MongoDB; ORMs such as EF Core | Persistent, related records; queries | Hosted database: less maintenance, monthly cost |
| Files | Disk, object storage (S3-compatible) | Images, downloads | Object storage scales independently of the server |
| Identity | OAuth providers (GitHub, Google), cookies, tokens | Who the user is, safely | Own passwords: full control, but you must store hashes and handle resets |
| Quality | Git, unit/integration tests, linters, CI pipelines | Catch defects before users do | Manual testing only: cheaper at first, misses regressions |
| Delivery | Static hosts/CDNs (Netlify, Vercel), containers (Docker), PaaS (Render, Azure App Service), VPS with a reverse proxy | Put the application online over HTTPS | Each trades control for convenience; free tiers often lack persistent storage |

Developers usually pick a recognised stack rather than individual tools:

- **LAMP** (Linux, Apache, MySQL, PHP): cheap shared hosting.
- **MERN** (MongoDB, Express, React, Node): one language, JavaScript, end to end.
- **.NET + React**: a typed language on both sides and strong tooling.

The "best" stack is the one the team can maintain and that fits the data. A team of C# developers gains little from switching to Node just because it is popular.

### Deployment in practice

Deploying is where full stack projects most often stall, because the front end and back end have different hosting needs. Static pages can go on a CDN almost for free. An API with a database needs a running process and persistent storage. MyEngine Games shows the problem directly:

- **Front end:** the React build is on Netlify, a static host.
- **Back end:** Netlify can't run the ASP.NET API, so the API is packaged as a Docker container for a platform such as Render.
- **Joining them:** Netlify proxies `/api` and `/auth` to the container, so the browser still sees one website, and cookies and security headers keep working.
- **Configuration:** two settings that worked locally needed changing for this layout. OAuth had to be told the public address, or sign-in would set its cookie on the wrong domain. The database needed a way to add new tables to an existing file without losing data.

Neither problem appears in local development. That's why a deployment pipeline with a staging environment, automated tests and a backup/restore rehearsal is part of the tooling, not an extra.

## Situation 1: online retail and product discovery (A.P1, A.M1)

A retailer needs customers to discover products and complete transactions while inventory and order data remain consistent. Shopify documents a headless model in which a custom storefront uses its APIs for commerce functions. This is a real example of separating the presentation layer from reusable server capabilities. [Shopify headless overview](https://shopify.dev/docs/storefronts/headless/overview).

Analysis: a custom interface can suit a specialist audience and reuse commerce services across web and mobile channels. Customers gain a more suitable shopping flow, while the organisation can distinguish its brand without rebuilding payment and catalogue services. However, the merchant becomes responsible for integration failures and frontend maintenance. A slow product page may lose orders even when the commerce backend works. Dependence on a provider also exposes the organisation to API changes and service availability.

Judgment: a custom full stack storefront is justified when the required buying journey cannot be served economically by standard templates. For a small shop with ordinary needs, a hosted template can deliver the business outcome with less implementation and operational risk. The number of custom technologies is not a measure of business value.

## Situation 2: education and learning management (A.P1, A.M1)

An educational organisation needs learners to access course content while staff manage participation and assessment. Moodle's architecture documentation describes a PHP web application, database access and an extensible plugin structure. This illustrates a full stack system where presentation, application rules and persistent course data must cooperate. This source is an archived architectural overview, not a statement that every current deployment uses identical infrastructure. [Moodle architecture](https://docs.moodle.org/dev/Moodle_architecture).

Analysis: shared records allow learners and teachers to use the same course information without distributing conflicting copies. Extensibility lets an institution meet local teaching needs. The drawbacks include hosting, plugin compatibility, backup responsibility and the impact of downtime during deadlines. Individuals with limited bandwidth or assistive technology can be disadvantaged by a heavy or inaccessible interface. Organisations must decide which data genuinely needs to be collected and who should be able to access it.

Judgment: an established learning platform is usually a stronger starting point than recreating its basic capabilities. Custom development is valuable for gaps and integrations, provided it preserves accessibility and data control. A locally successful feature is not effective if it prevents part of the class from participating.

## Situation 3: collaborative software development (A.P1, A.M1)

Development teams need to coordinate shared work and maintain consistent project information. GitLab's architecture design document discusses evolving its Rails monolith toward a modular monolith and selective independently deployable units. It supports the narrower conclusion that architectural boundaries and development productivity are explicit concerns in a real collaboration platform; it does not show that all proposed changes have already shipped. [GitLab monolith decomposition design](https://handbook.gitlab.com/handbook/engineering/architecture/design-documents/modular_monolith/).

Analysis: an integrated full stack product can connect interfaces and backend workflows without requiring users to reconcile separate systems. Shared permissions and data improve coordination. As the codebase grows, interdependent modules can increase change risk and require broader regression tests. Splitting services can reduce some coupling but introduces network failures, observability and release coordination work. A small team can be harmed by adopting distributed infrastructure before it has a need or the resources to operate it.

Judgment: start with clear modules and measured bottlenecks. Extract services where independent scaling or ownership brings evidence-based benefits. For MyEngine Games, one application and database are proportionate; recreating the infrastructure of a large collaboration platform would delay useful functionality.

## Comparison of impacts (A.M1, A.D1)

| Consideration | Retail | Education | Developer collaboration |
|---|---|---|---|
| Principal need | Reliable purchase journey | Reliable and inclusive learning access | Consistent shared project workflow |
| High-impact failure | Orders fail or stock differs | Learners lose access near deadlines | Teams cannot coordinate changes |
| Personal benefit | Convenient shopping | Flexible access to learning | Less duplicated coordination |
| Organisational benefit | Reusable sales channels | Centralised course information | Traceable shared work |
| Main trade-off | Custom experience versus operating cost | Extensibility versus maintenance and inclusion | Integration versus codebase coupling |

These are reasoned implications of the documented architectures and scenarios, not measured outcomes of surveys conducted for this assignment.

## Impact on individuals and organisations (A.P2, A.M1)

| Who | Benefits | Drawbacks | Weighing them |
|---|---|---|---|
| End users (customers, learners, players) | One place for shared, up-to-date information; works on any device with a browser; features such as search, history and personal accounts | Depend on the service being up; personal data held by someone else; inaccessible interfaces exclude people | Positive when the interface is accessible and the service is reliable. Both are design choices, not automatic. |
| Developers | Understand a feature end to end; fewer hand-offs; employable across roles | Breadth can mean shallow knowledge of security, accessibility or databases; constant tool churn | Valuable for small teams and prototypes; specialists still needed as systems grow |
| Small organisations | One small team can ship a complete product; cheaper hosting than ever; can start simple (one server, SQLite) | Reliance on one or two people; hidden operating costs (backups, updates, monitoring); security responsibility | Strongly positive if they choose a proportionate stack and budget for operations |
| Large organisations | Integrated products, shared data across departments, faster iteration | Coupling across a big codebase; coordination overhead; legacy migration | Positive when architecture boundaries are deliberate (see GitLab) |
| Society | Services such as online learning and shopping reach more people | Digital exclusion; data breaches; energy use of always-on services | Depends on accessibility, privacy and efficiency being treated as requirements |

## Wider considerations (A.P2, A.M1)

Security crosses every layer. A polished login page does not prevent an API ownership flaw. File uploads introduce storage exhaustion and malicious-content risks. Signature checks identify a candidate file type; they do not prove that an executable is safe or an image fully decodes. Risk controls must be proportionate to what is stored and who can publish it.

Accessibility is part of effectiveness: keyboard navigation, meaningful labels, visible focus, responsive reflow and understandable errors determine whether people can complete tasks. WCAG provides criteria for keyboard operation, bypassing repeated blocks, contrast and other needs. Checking one improvement cannot establish whole-site conformity. [W3C WCAG quick reference](https://www.w3.org/WAI/WCAG22/quickref/).

Privacy requires purposeful collection, appropriate access and clear retention and deletion decisions. User profiles and comments can expose personal information even when the application does not store passwords. Content ownership and licensing also matter when creators publish screenshots, games and third-party assets. Formal obligations depend on the actual operator and deployment location; this report makes no legal compliance determination.

For individuals, a full stack role provides visibility across a feature and can reduce handoff delays. Its breadth can also overload a junior developer or conceal gaps in specialist security and accessibility knowledge. For organisations, one small team can deliver cohesive features, but reliance on one person creates continuity risk. Documentation, automated checks and code review reduce that dependency. Reusing open-source components reduces initial cost while retaining responsibilities for licences, updates and vulnerabilities.

Operational and environmental costs also scale with unnecessary transfers and repeated computation. Pagination, cached images and avoiding automatic large downloads benefit users on limited connections and reduce bandwidth demand. These are practical design considerations; energy savings have not been measured here.

## Evaluating the impact: when is full stack worth it? (A.D1)

Comparing the three situations gives four questions that decide whether full stack development will have a positive impact for a given need:

1. **Is there shared data that changes?** Retail stock, course records and project issues all do. That is what justifies a back end and database. A brochure site doesn't.
2. **Do different people need different permissions?** Customers versus staff, learners versus teachers, contributors versus maintainers. If yes, server-side rules are essential, and getting them wrong has a high impact (another user's data).
3. **Can the organisation operate it?** Hosting, backups, updates and security patches are permanent costs. Moodle and Shopify's models exist partly because many organisations can't run everything themselves. For them, the positive impact comes from extending a platform, not building one.
4. **Will real users be able to use it?** This is the question teams most often answer last, and it changes the impact most.

My own project is concrete evidence for the fourth point. MyEngine Games passed all 33 of its automated tests, yet when two people reviewed the designs they found 14 problems in one sitting:

- confusion about which version to download
- why GitHub sign-in was needed
- what to put in the publish form
- grey text with a contrast ratio of 2.5:1 (below the 4.5:1 WCAG minimum)
- touch targets 28 px tall on a phone

None of these could be found by testing the code. The fixes were cheap: the text contrast became 5.3:1 and the targets 44 px. But until then the solution would have had a smaller and less inclusive impact than its working code suggested. **The technical stack decides what a full stack solution can do; whether it has a positive impact depends on whether people were involved in checking it.**

## Overall evaluation and recommendation (A.D1)

Full stack development is most valuable when an identified need spans shared data, controlled changes and a usable interface. The examples show that different needs imply different priorities: transaction reliability, learning inclusion and coordinated workflows. A static website is adequate for unchanging public information; an integrated application earns its extra cost when users need persistent, authorised interaction.

For MyEngine Games, a reusable API is justified because both the browser and the desktop editor publish content. React, ASP.NET and SQLite match the existing skills and the small scale. The benefit is a connected publishing workflow; the cost is maintaining two application layers, authentication, storage and, as deployment showed, two kinds of hosting.

**Recommendation to Soume Computing:**

- Use full stack development where a need involves shared, changing data with different permissions.
- Choose the smallest stack the team can operate.
- Plan deployment from the first week.
- Put real users in front of the design before treating automated tests as proof of quality.

Larger infrastructure should follow measured constraints rather than come before them.

The following reference list identifies the sources supporting factual descriptions. The comparisons and recommendations are reasoned evaluations, rather than claims of measured outcomes at these organisations.

## Assessment coverage

| Criterion | Report evidence |
|---|---|
| A.P1 | Three industry situations: retail, education and collaborative development; each connects a specific need to full stack processes |
| A.P2 | Benefits, drawbacks and wider considerations for users and organisations across the examples |
| A.M1 | Analysis of integration, accessibility, maintenance, dependence and operational trade-offs |
| A.D1 | Situation-specific judgments; cross-situation comparison; stakeholder impact table; four-question impact evaluation supported by project evidence; recommendation |

## References

1. Shopify (n.d.). About headless commerce. https://shopify.dev/docs/storefronts/headless/overview (accessed 18 November 2026). Primary source for separating storefront presentation from commerce services.
2. Moodle (n.d.). Moodle architecture. https://docs.moodle.org/dev/Moodle_architecture (accessed 18 November 2026). Archived primary architectural overview; used with its historical scope made explicit.
3. GitLab (n.d.). Rails Monolith Decomposition. https://handbook.gitlab.com/handbook/engineering/architecture/design-documents/modular_monolith/ (accessed 18 November 2026). Primary design document; proposed architecture is not presented as fully deployed fact.
4. W3C (n.d.). How to Meet WCAG: Quick Reference. https://www.w3.org/WAI/WCAG22/quickref/ (accessed 18 November 2026). Primary accessibility criteria and guidance (contrast 1.4.3, target size 2.5.5/2.5.8).
5. MyEngine Games project: source code (Website/Client, Website/Server, Editor/Publishing), design review and test evidence (Learning Aims B and C pack, 30 November 2026). Primary evidence for the project examples.

## Preparation and attribution

AI assistance was used for drafting, source checking and document preparation; this is acknowledged in the centre's declaration. Industry outcomes are reasoned from the cited sources, not measured.
