import { useCallback, useEffect, useState } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { api, REPORT_REASONS, timeAgo, type Report } from '../api'
import { useAuth } from '../auth'
import { Empty, useTitle } from '../components/ui'

const reasonText = (key: string) => REPORT_REASONS.find(([k]) => k === key)?.[1] ?? key

// /admin/reports — the queue behind "Report this game". Only usernames in
// the server's Site:Admins setting get here; the server checks again on
// every request, so hiding the link is convenience, not security.
export function ReportsPage() {
  const { me, loading } = useAuth()
  const [showResolved, setShowResolved] = useState(false)
  const [reports, setReports] = useState<Report[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  useTitle('Reported games')

  const load = useCallback(() => {
    api<Report[]>(`/api/reports?open=${!showResolved}`).then(setReports).catch(e => setError(e.message))
  }, [showResolved])
  useEffect(() => { if (me?.isAdmin) load() }, [me, load])

  if (loading) return <div className="loading-bar" />
  if (!me) return <Navigate to="/login?next=/admin/reports" replace />
  if (!me.isAdmin) return <div className="wrap"><Empty title="Admins only"><p className="muted">This page is for site moderators.</p></Empty></div>

  const resolve = async (id: number, resolved: boolean) => {
    await api(`/api/reports/${id}/resolve`, { method: 'POST', json: { resolved } })
    load()
  }

  return (
    <div className="wrap form-page" style={{ maxWidth: 980 }}>
      <span className="label">Moderation</span>
      <h1 style={{ marginTop: 12 }}>Reported games.</h1>
      <div className="row" style={{ margin: '24px 0' }}>
        <div className="tabs" role="group" aria-label="Which reports">
          <button className={!showResolved ? 'on' : ''} aria-pressed={!showResolved} onClick={() => setShowResolved(false)}>Open</button>
          <button className={showResolved ? 'on' : ''} aria-pressed={showResolved} onClick={() => setShowResolved(true)}>All</button>
        </div>
      </div>
      {error ? <div className="error-box">{error}</div>
        : !reports ? <div className="loading-bar" />
        : reports.length === 0 ? <Empty title="Nothing to review"><p className="muted">No open reports. Nice.</p></Empty>
        : (
          <ul className="report-list">
            {reports.map(r => (
              <li key={r.id} className={`panel panel-pad${r.resolvedAt ? ' resolved' : ''}`}>
                <div className="row">
                  <Link to={`/games/${r.gameSlug}`}><b>{r.gameTitle}</b></Link>
                  <span className="muted">by {r.gameOwner.displayName}</span>
                  <span className="spacer" />
                  {r.openReportsForGame > 1 && <span className="pill accent">{r.openReportsForGame} open reports</span>}
                  <span className="label">{timeAgo(r.createdAt)}</span>
                </div>
                <p style={{ marginTop: 10 }}><b>{reasonText(r.reason)}</b></p>
                {r.details && <p className="prose" style={{ marginTop: 6, fontSize: 15 }}>{r.details}</p>}
                <div className="row" style={{ marginTop: 14 }}>
                  <span className="label">Reported by {r.reporter.displayName}</span>
                  <span className="spacer" />
                  {r.resolvedAt
                    ? <button className="btn small" onClick={() => resolve(r.id, false)}>Reopen</button>
                    : <button className="btn small primary" onClick={() => resolve(r.id, true)}>Mark resolved</button>}
                </div>
              </li>
            ))}
          </ul>
        )}
    </div>
  )
}
