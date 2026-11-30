"""Create a curated website-source snapshot; exclude runtime data and credentials."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import csv
import hashlib
import json

root = Path(__file__).resolve().parents[2]
assessment = root / 'docs' / 'assessment'
target = assessment / 'submission'
target.mkdir(exist_ok=True)
include = set()
suffixes = {'.cs', '.csproj', '.ts', '.tsx', '.jsx', '.css', '.html', '.json', '.md', '.ps1'}
for directory in ['Website/Client/src', 'Website/Server', 'Website/Tests', 'Editor/Publishing', 'Editor/Build']:
    for file in (root / directory).rglob('*'):
        relative = file.relative_to(root)
        if file.is_file() and file.suffix in suffixes and not any(
            part in {'bin', 'obj', 'App_Data', 'wwwroot', 'node_modules'} for part in relative.parts
        ) and file.name != 'appsettings.Development.json':
            include.add(file)
for name in ['README.md', 'Configure-GitHubLogin.ps1']:
    include.add(root / 'Website' / name)
# Deployment configuration (v3).
for relative in ['Website/Dockerfile', 'Website/Client/netlify.toml', 'render.yaml',
                 # Iteration 4: downloadable editor, Movement Shooter, hosting on this PC.
                 'tools/package-editor.ps1', 'tools/host-site.ps1', 'Game/Program.cs', 'Editor/Program.cs']:
    include.add(root / relative)
for name in ['package.json', 'package-lock.json', 'tsconfig.json', 'tsconfig.app.json', 'tsconfig.node.json',
             'vite.config.ts', 'index.html', '.gitignore']:
    file = root / 'Website' / 'Client' / name
    if file.exists():
        include.add(file)

manifest = []
with ZipFile(target / 'MyEngine-Unit25-source-2026-11-30.zip', 'w', ZIP_DEFLATED) as archive:
    for file in sorted(include):
        data = file.read_bytes()
        if file.name == 'appsettings.json':
            settings = json.loads(data)
            if any(settings.get('GitHub', {}).get(key) for key in ['ClientId', 'ClientSecret']):
                raise RuntimeError('Refusing to package configured GitHub credentials')
        relative = file.relative_to(root).as_posix()
        archive.writestr(relative, data)
        manifest.append([relative, len(data), hashlib.sha256(data).hexdigest()])
with (target / 'source-manifest-sha256.csv').open('w', encoding='utf-8', newline='') as output:
    writer = csv.writer(output)
    writer.writerow(['Path', 'Bytes', 'SHA256'])
    writer.writerows(manifest)
archive_path = target / 'MyEngine-Unit25-source-2026-11-30.zip'
digest = hashlib.sha256(archive_path.read_bytes()).hexdigest()
(target / 'README.md').write_text(f'''# Unit 25 supporting source snapshot

Created 30 November 2026 (version 3); {len(manifest)} selected files. Archive SHA-256: {digest}.

Includes the standalone website client/server/test source, the editor's publishing
and build integration, and the packaging/hosting scripts. The integration excerpt requires the rest of the editor
project to run; this is not a complete graphics-engine/editor distribution.
The website and tests can be restored and built using Website/README.md.

Excluded: user-secrets, configured local appsettings, runtime database, uploads,
API tokens, node_modules, bin/obj, generated wwwroot and unrelated engine changes.
Dependencies must be restored before building. A clean-machine restore has not
been verified. The manifest identifies the exact source snapshot; Git HEAD alone
does not include uncommitted changes.
''', encoding='utf-8')
print(f'Source archive: {len(manifest)} files; SHA-256 {digest}')
