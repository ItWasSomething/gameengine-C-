# Unit 25 supporting source snapshot

Created 30 November 2026 (version 3); 53 selected files. Archive SHA-256: c743057f18b3639dd7019556a4b4f98e29d57ea753e290550fdb4768b0d74479.

Includes the standalone website client/server/test source and the relevant editor
publishing integration. The integration excerpt requires the rest of the editor
project to run; this is not a complete graphics-engine/editor distribution.
The website and tests can be restored and built using Website/README.md.

Excluded: user-secrets, configured local appsettings, runtime database, uploads,
API tokens, node_modules, bin/obj, generated wwwroot and unrelated engine changes.
Dependencies must be restored before building. A clean-machine restore has not
been verified. The manifest identifies the exact source snapshot; Git HEAD alone
does not include uncommitted changes.
