# Unit 25 supporting source snapshot

Created 30 November 2026 (version 3); 61 selected files. Archive SHA-256: e46de3a0387de5f2c3280577471106d2eb91ab4627b5f1f1b66282b1d0c950b7.

Includes the standalone website client/server/test source, the editor's publishing
and build integration, and the packaging/hosting scripts. The integration excerpt requires the rest of the editor
project to run; this is not a complete graphics-engine/editor distribution.
The website and tests can be restored and built using Website/README.md.

Excluded: user-secrets, configured local appsettings, runtime database, uploads,
API tokens, node_modules, bin/obj, generated wwwroot and unrelated engine changes.
Dependencies must be restored before building. A clean-machine restore has not
been verified. The manifest identifies the exact source snapshot; Git HEAD alone
does not include uncommitted changes.
