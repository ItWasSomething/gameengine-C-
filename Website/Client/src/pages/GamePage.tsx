import { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api, formatBytes, formatCount, REPORT_REASONS, timeAgo, type Comment, type GameDetail, type RatingSummary } from '../api'
import { useAuth } from '../auth'
import { Avatar, Empty, Lightbox, StarPicker, Stars, useTitle, useToast } from '../components/ui'

export function GamePage() {
  const { slug } = useParams()
  const { me } = useAuth()
  const navigate = useNavigate()
  const [game, setGame] = useState<GameDetail | null>(null)
  const [missing, setMissing] = useState(false)
  const [shot, setShot] = useState(0)
  const [lightbox, setLightbox] = useState(false)
  const [toast, showToast] = useToast()
  useTitle(game?.title ?? '')

  const load = useCallback(() => {
    api<GameDetail>(`/api/games/${slug}`).then(setGame).catch(() => setMissing(true))
  }, [slug])
  useEffect(load, [load])

  if (missing) return <div className="wrap"><Empty title="Game not found"><Link className="btn" to="/">Back to browse</Link></Empty></div>
  if (!game) return <div className="loading-bar" />

  // The cover is shown first unless it's already one of the screenshots.
  const images = [...(game.coverUrl && !game.screenshots.some(s => s.url === game.coverUrl) ? [game.coverUrl] : []), ...game.screenshots.map(s => s.url)]
  const latest = game.versions[0]

  const toggleLike = async () => {
    if (!me) { navigate(`/login?next=/games/${game.slug}`); return }
    const res = await api<{ liked: boolean; likes: number }>(`/api/games/${game.slug}/like`, { method: game.likedByMe ? 'DELETE' : 'POST' })
    setGame({ ...game, likedByMe: res.liked, likes: res.likes })
  }

  // A plain link would work too; this also bumps the counter on screen
  // without refetching the whole game.
  const download = (versionId?: number) => {
    window.location.href = `/api/games/${game.slug}/download${versionId ? `/${versionId}` : ''}`
    setGame(g => g && { ...g, downloads: g.downloads + 1 })
    showToast('Download started')
  }

  return (
    <>
      <section className="game-head">
        <div className="wrap">
          <div className="row" style={{ marginTop: 0, marginBottom: 16 }}>
            {game.tags.map(t => <Link key={t} className="tag" to={`/?tag=${t}`}>{t}</Link>)}
          </div>
          <h1>{game.title}</h1>
          {game.tagline && <p className="tagline">{game.tagline}</p>}
          <div className="row">
            <Link to={`/u/${game.author.username}`} className="row" style={{ gap: 10 }}>
              <Avatar user={game.author} />
              <b>{game.author.displayName}</b>
            </Link>
            <span className="label">Updated {timeAgo(game.updatedAt)}</span>
            <span className="spacer" />
            {game.isOwner && <Link className="btn small" to={`/games/${game.slug}/edit`}>Edit game</Link>}
          </div>
        </div>
      </section>

      <div className="wrap game-layout">
        <div className="game-media">
          {images.length > 0 ? (
            <div className="viewer">
              <div className="viewer-main" onClick={() => setLightbox(true)} title="Click to enlarge">
                <img src={images[shot]} alt={`${game.title} screenshot ${shot + 1}`} />
              </div>
              {images.length > 1 && (
                <div className="thumbs">
                  {images.map((src, i) => (
                    <button key={src} className={i === shot ? 'on' : ''} onClick={() => setShot(i)} aria-label={`Screenshot ${i + 1}`}>
                      <img src={src} alt="" />
                    </button>
                  ))}
                </div>
              )}
            </div>
          ) : <div className="viewer"><div className="viewer-main"><div className="cover-empty" style={{ background: 'var(--paper)' }}><b>NO SCREENSHOTS</b></div></div></div>}
        </div>

        <div className="game-details">
          <div className="section">
            <span className="label">About this game</span>
            {game.description ? <div className="prose">{game.description}</div> : <p className="muted">No description yet.</p>}
          </div>

          <RatingSection game={game} onChange={r => setGame(g => g && { ...g, ...r })} />
          <Comments slug={game.slug} count={game.commentCount} />
          <ReportSection game={game} onReported={() => setGame(g => g && { ...g, reportedByMe: true })} />
        </div>

        <aside className="game-aside">
          <div className="panel download-panel">
            <div className="panel-pad stack" style={{ gap: 12 }}>
              <span className="label">Windows · .zip{latest ? ` · ${formatBytes(latest.sizeBytes)}` : ''}</span>
              <button className="btn accent big block" disabled={!latest} onClick={() => download()}>
                ↓ Download{latest ? ` v${latest.version}` : ''}
              </button>
              {latest && <p className="hint">This is always the <b>newest version</b>. Most players want this one.</p>}
              <button className={`btn block${game.likedByMe ? ' on' : ''}`} onClick={toggleLike} aria-pressed={game.likedByMe}>
                {game.likedByMe ? '♥ Liked' : '♡ Like'}
              </button>
            </div>
            <div className="meta">
              <div><span className="label">Downloads</span><b>{formatCount(game.downloads)}</b></div>
              <div><span className="label">Likes</span><b>{formatCount(game.likes)}</b></div>
              <div><span className="label">Version</span><b>{latest?.version ?? '—'}</b></div>
              <div><span className="label">Rating</span><b>{game.rating != null ? `★ ${game.rating.toFixed(1)}` : '—'}</b></div>
            </div>
          </div>

          <div className="panel panel-pad">
            <span className="label">All versions</span>
            {game.versions.length > 1 && <p className="hint" style={{ marginTop: 8 }}>Older versions are kept in case an update breaks something for you.</p>}
            <ul className="versions" style={{ margin: '8px 0 0', padding: 0 }}>
              {game.versions.map((v, i) => (
                <li key={v.id}>
                  <span className="v">v{v.version}{i === 0
                    ? <span className="pill accent">Newest</span>
                    : <span className="pill">Older</span>}</span>
                  <button className="btn small" onClick={() => download(v.id)} aria-label={`Download version ${v.version}, ${formatBytes(v.sizeBytes)}`}>↓ {formatBytes(v.sizeBytes)}</button>
                  <span className="label" style={{ gridColumn: '1 / -1' }}>{timeAgo(v.createdAt)} · {formatCount(v.downloads)} downloads</span>
                  {v.changelog && <span className="changelog">{v.changelog}</span>}
                </li>
              ))}
            </ul>
          </div>
          <p className="muted" style={{ fontSize: 13, marginTop: 16 }}>
            How to play: unzip the download, then double-click the .exe inside. Windows may warn about an unknown publisher, because games here aren't code-signed.
          </p>
        </aside>
      </div>

      {lightbox && <Lightbox images={images} index={shot} onIndex={setShot} onClose={() => setLightbox(false)} />}
      {toast}
    </>
  )
}

function Comments({ slug, count }: { slug: string; count: number }) {
  const { me } = useAuth()
  const [comments, setComments] = useState<Comment[] | null>(null)
  const [body, setBody] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => { api<Comment[]>(`/api/games/${slug}/comments`).then(setComments).catch(() => setComments([])) }, [slug, me])

  const post = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!body.trim()) return
    setBusy(true)
    setError(null)
    try {
      const c = await api<Comment>(`/api/games/${slug}/comments`, { method: 'POST', json: { body } })
      setComments(cs => [c, ...(cs ?? [])])
      setBody('')
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  const remove = async (id: number) => {
    if (!confirm('Delete this comment?')) return
    await api(`/api/comments/${id}`, { method: 'DELETE' })
    setComments(cs => cs?.filter(c => c.id !== id) ?? null)
  }

  const total = comments?.length ?? count
  return (
    <div className="section">
      <span className="label">Comments ({total})</span>
      {me ? (
        <form className="stack" style={{ gap: 12, marginBottom: 8 }} onSubmit={post}>
          <textarea className="textarea" style={{ minHeight: 96 }} value={body} maxLength={2000}
            onChange={e => setBody(e.target.value)} placeholder="Say something about this game…"
            onKeyDown={e => { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) post(e) }} />
          {error && <div className="error-box">{error}</div>}
          <div className="row"><span className="label">Ctrl+Enter to post</span><span className="spacer" />
            <button className="btn primary" disabled={busy || !body.trim()}>{busy ? 'Posting…' : 'Post comment'}</button></div>
        </form>
      ) : (
        <div className="notice row"><span>Sign in to join the conversation.</span><span className="spacer" />
          <Link className="btn small primary" to={`/login?next=/games/${slug}`}>Sign in</Link></div>
      )}
      <div className="comments">
        {comments?.length === 0 && <p className="muted" style={{ padding: '18px 0' }}>No comments yet.</p>}
        {comments?.map(c => (
          <div key={c.id} className="comment">
            <Avatar user={c.author} />
            <div>
              <div className="comment-head">
                <Link to={`/u/${c.author.username}`}>{c.author.displayName}</Link>
                <span className="label">{timeAgo(c.createdAt)}</span>
                <span className="spacer" />
                {c.canDelete && <button className="link-btn" onClick={() => remove(c.id)}>delete</button>}
              </div>
              <p>{c.body}</p>
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}

function RatingSection({ game, onChange }: { game: GameDetail; onChange: (r: RatingSummary) => void }) {
  const { me } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const rate = async (stars: number | null) => {
    setBusy(true)
    setError(null)
    try {
      onChange(await api<RatingSummary>(`/api/games/${game.slug}/rating`, stars == null ? { method: 'DELETE' } : { method: 'PUT', json: { stars } }))
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="section">
      <span className="label">Ratings</span>
      <div className="row" style={{ gap: 24, alignItems: 'center' }}>
        <Stars value={game.rating} count={game.ratingCount} />
        <span className="spacer" />
        {game.isOwner ? <span className="muted">You can't rate your own game.</span>
          : me ? (
            <div className="row" style={{ gap: 12 }}>
              <span className="muted">{game.myRating ? 'Your rating' : 'Rate it'}</span>
              <StarPicker value={game.myRating} onChange={rate} disabled={busy} />
              {game.myRating != null && <button className="link-btn" onClick={() => rate(null)} disabled={busy}>clear</button>}
            </div>
          ) : <Link className="btn small" to={`/login?next=/games/${game.slug}`}>Sign in to rate</Link>}
      </div>
      {error && <div className="error-box" style={{ marginTop: 12 }}>{error}</div>}
    </div>
  )
}

function ReportSection({ game, onReported }: { game: GameDetail; onReported: () => void }) {
  const { me } = useAuth()
  const [open, setOpen] = useState(false)
  const [reason, setReason] = useState('')
  const [details, setDetails] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (game.isOwner) return null
  if (game.reportedByMe) return <p className="muted report-note" role="status">You reported this game. An admin will review it.</p>
  if (!open) {
    return (
      <p className="report-note">
        {me
          ? <button className="link-btn" onClick={() => setOpen(true)}>Report this game</button>
          : <Link className="link-btn" to={`/login?next=/games/${game.slug}`}>Sign in to report this game</Link>}
      </p>
    )
  }

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await api(`/api/games/${game.slug}/report`, { method: 'POST', json: { reason, details } })
      onReported()
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="section panel panel-pad stack" onSubmit={submit} aria-labelledby="report-title">
      <h3 id="report-title">Report this game</h3>
      <p className="muted">Reports go to the site admins only. The creator won't see who reported it.</p>
      <fieldset className="choices">
        <legend className="visually-hidden">Reason</legend>
        {REPORT_REASONS.map(([key, text]) => (
          <label key={key} className="choice">
            <input type="radio" name="reason" value={key} checked={reason === key} onChange={() => setReason(key)} />
            <span>{text}</span>
          </label>
        ))}
      </fieldset>
      <label className="field"><span>Details {reason === 'other' ? '*' : '(optional)'}</span>
        <textarea className="textarea" style={{ minHeight: 90 }} maxLength={1000} value={details} onChange={e => setDetails(e.target.value)}
          placeholder="What happened? e.g. which version, what the warning said" />
      </label>
      {error && <div className="error-box" role="alert">{error}</div>}
      <div className="row">
        <button type="button" className="btn ghost" onClick={() => setOpen(false)}>Cancel</button>
        <span className="spacer" />
        <button className="btn primary" disabled={busy || !reason || (reason === 'other' && !details.trim())}>{busy ? 'Sending…' : 'Send report'}</button>
      </div>
    </form>
  )
}
