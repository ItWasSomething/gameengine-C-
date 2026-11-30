import { Link } from 'react-router-dom'
import { useTitle } from '../components/ui'

// The editor itself is hosted on GitHub Releases (free, made for large
// downloads); this page just explains it and links there. "latest/download"
// is a permanent GitHub URL that always serves the newest release's file,
// so publishing a new version never needs a site change.
export const REPO_URL = 'https://github.com/ItWasSomething/gameengine-C-'
export const EDITOR_ZIP = 'MyEngine-Editor-win64.zip'
const DOWNLOAD_URL = `${REPO_URL}/releases/latest/download/${EDITOR_ZIP}`
const RELEASES_URL = `${REPO_URL}/releases`

export function GetEngine() {
  useTitle('Get MyEngine')
  return (
    <div className="wrap form-page" style={{ maxWidth: 960 }}>
      <span className="label">The engine</span>
      <h1 style={{ marginTop: 12 }}>Get MyEngine.</h1>
      <p className="lead">
        A from-scratch C# game engine with a Unity-style editor: scenes, components, C# scripts that reload while you
        edit, a time-rewind debugger, and one-click builds you can post here.
      </p>

      <div className="get-grid">
        <div className="panel download-panel">
          <div className="panel-pad stack" style={{ gap: 12 }}>
            <span className="label">Windows 10/11 · 64-bit · .zip · about 110 MB</span>
            <a className="btn accent big block" href={DOWNLOAD_URL}>↓ Download MyEngine</a>
            <p className="hint">Always the newest release. Nothing else to install; the .NET runtime is included.</p>
            <a className="link-btn" href={RELEASES_URL} target="_blank" rel="noreferrer">All releases and changelogs ↗</a>
          </div>
        </div>

        <ol className="get-steps">
          <li><b>01</b><div><h3>Unzip</h3><p>Extract the whole <span className="mono">MyEngine</span> folder somewhere you like, e.g. Documents. Keep the files together.</p></div></li>
          <li><b>02</b><div><h3>Run MyEngine.exe</h3><p>Windows may warn about an unknown publisher (the app isn't code-signed). Choose <i>More info → Run anyway</i>.</p></div></li>
          <li><b>03</b><div><h3>Try the samples</h3><p>The Project Hub lists a sample project: press Play, then try editing a script in <span className="mono">Assets/Scripts</span>. For something to play straight away, run <span className="mono">Samples/Movement Shooter</span>, a wall-running, rocket-jumping wave shooter made with the engine.</p></div></li>
          <li><b>04</b><div><h3>Build &amp; share</h3><p><span className="mono">File → Build Game</span> makes a .zip anyone can play. Then <Link to="/new">post it here</Link>, or use <span className="mono">File → Publish to MyEngine Games</span>.</p></div></li>
        </ol>
      </div>

      <div className="section">
        <span className="label">Prefer the source code?</span>
        <p>
          MyEngine is on GitHub: <a className="inline-link" href={REPO_URL} target="_blank" rel="noreferrer">{REPO_URL.replace('https://', '')}</a>.
          Install the .NET 10 SDK, clone it, and run <span className="mono">dotnet run --project Editor/Editor.csproj</span>.
        </p>
      </div>
    </div>
  )
}
