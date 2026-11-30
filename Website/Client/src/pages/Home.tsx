import { lazy, Suspense, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, type PagedGames, type TagCount } from '../api'
import { Empty, GameCardView, GridSkeleton, useTitle } from '../components/ui'

const CRTWarp = lazy(() => import('../components/CRTWarp/CRTWarp.jsx'))

const SORTS = [
  ['new', 'Newest'],
  ['popular', 'Popular'],
  ['rated', 'Top rated'],
  ['downloads', 'Most downloaded'],
  ['updated', 'Updated'],
] as const

// Browse page. Search, sort, tag and page all live in the URL (?q=&tag=&sort=),
// so a filtered view can be bookmarked or shared and Back works.
export function Home() {
  const [params, setParams] = useSearchParams()
  const q = params.get('q') ?? ''
  const tag = params.get('tag') ?? ''
  const sort = params.get('sort') ?? 'new'
  const page = Number(params.get('page') ?? 1)

  const [draft, setDraft] = useState(q)
  const [data, setData] = useState<PagedGames | null>(null)
  const [tags, setTags] = useState<TagCount[]>([])
  const [error, setError] = useState<string | null>(null)
  const [crtPaused, setCrtPaused] = useState(false)
  useTitle('')

  useEffect(() => { setDraft(q) }, [q])
  useEffect(() => { api<TagCount[]>('/api/tags').then(setTags).catch(() => {}) }, [])
  useEffect(() => {
    setData(null)
    setError(null)
    const search = new URLSearchParams({ sort, page: String(page) })
    if (q) search.set('q', q)
    if (tag) search.set('tag', tag)
    api<PagedGames>(`/api/games?${search}`).then(setData).catch(e => setError(e.message))
  }, [q, tag, sort, page])

  const update = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params)
    for (const [k, v] of Object.entries(changes)) v ? next.set(k, v) : next.delete(k)
    if (!('page' in changes)) next.delete('page')
    setParams(next)
  }

  const pages = data ? Math.ceil(data.total / data.pageSize) : 0
  const filtered = q || tag

  return (
    <>
      <section className="hero">
        <div className="wrap hero-grid">
          <div className="hero-copy">
          <h1>Games made with MyEngine.</h1>
          <p>Download free games built on a from-scratch C# engine — or post your own with screenshots, a description and a build.</p>
          <form className="search" style={{ marginTop: 32, maxWidth: 720 }} onSubmit={e => { e.preventDefault(); update({ q: draft.trim() || null }) }}>
            <input value={draft} onChange={e => setDraft(e.target.value)} placeholder="Search games, tags…" aria-label="Search games" />
            <button type="submit">Search</button>
          </form>
          </div>
          <div className="hero-crt">
            <div className="hero-crt-picture" aria-hidden="true">
              <Suspense fallback={null}>
                <CRTWarp
                  color="#c755f7"
                  backgroundColor="#120f17"
                  mask="aperture"
                  curvature={0.25}
                  persistence={0.4}
                  fps={30}
                  dpr={1.5}
                  flicker={crtPaused ? 0 : 0.05}
                  noise={crtPaused ? 0 : 0.1}
                  interference={crtPaused ? 0 : 0.2}
                  mouseReact={!crtPaused}
                  changeOnClick={false}
                  paused={crtPaused}
                />
              </Suspense>
            </div>
            <button
              type="button"
              className="hero-crt-toggle"
              aria-pressed={crtPaused}
              onClick={() => setCrtPaused(value => !value)}
            >
              {crtPaused ? 'Resume animation' : 'Pause animation'}
            </button>
          </div>
        </div>
      </section>

      {/* Design review: the home page felt empty and first-time visitors
          didn't know what to do with a .zip. Three plain steps answer both. */}
      {!filtered && (
        <section className="how" aria-labelledby="how-title">
          <div className="wrap">
            <h2 id="how-title" className="visually-hidden">How it works</h2>
            <ol className="how-steps">
              <li><b>01</b><div><h3>Find a game</h3><p>Search, or tap a tag like <i>platformer</i> or <i>puzzle</i>. Ratings show what others enjoyed.</p></div></li>
              <li><b>02</b><div><h3>Download &amp; play</h3><p>You get a .zip for Windows. Unzip it and double-click the .exe. No account needed.</p></div></li>
              <li><b>03</b><div><h3>Share your own</h3><p><Link to="/get">Get the MyEngine editor</Link> (free), build your game, then <Link to="/new">post it</Link>: a title and a .zip is all it takes.</p></div></li>
            </ol>
          </div>
        </section>
      )}

      <div className="wrap">
        <div className="toolbar">
          <div className="tabs" role="tablist">
            {SORTS.map(([key, label]) => (
              <button key={key} className={sort === key ? 'on' : ''} onClick={() => update({ sort: key === 'new' ? null : key })}>{label}</button>
            ))}
          </div>
          {data && <span className="label">{data.total} game{data.total === 1 ? '' : 's'}{filtered ? ' found' : ''}</span>}
        </div>

        {tags.length > 0 && (
          <div className="tags" style={{ paddingTop: 12 }}>
            {tags.map(t => (
              <button key={t.name} className={`tag${tag === t.name ? ' on' : ''}`} onClick={() => update({ tag: tag === t.name ? null : t.name })}>
                {t.name} <em>{t.count}</em>
              </button>
            ))}
          </div>
        )}

        {filtered && (
          <div className="row" style={{ paddingTop: 16 }}>
            {q && <span>Results for <b>“{q}”</b></span>}
            {tag && <span>tagged <b>{tag}</b></span>}
            <button className="link-btn" onClick={() => update({ q: null, tag: null })}>Clear filters</button>
          </div>
        )}

        {error ? <Empty title="Couldn't load games"><p className="muted">{error}</p></Empty>
          : !data ? <GridSkeleton />
          : data.items.length === 0 ? (
            filtered
              ? <Empty title="No games match"><p className="muted">Try a different search or tag.</p></Empty>
              : <Empty title="No games yet"><p className="muted">Be the first — build a game in the MyEngine editor and post it here.</p><Link className="btn primary" to="/new">Post a game</Link></Empty>
          ) : (
            <div className="grid">{data.items.map(g => <GameCardView key={g.slug} game={g} />)}</div>
          )}

        {pages > 1 && (
          <div className="row" style={{ justifyContent: 'center', paddingBottom: 64 }}>
            <button className="btn small" disabled={page <= 1} onClick={() => update({ page: String(page - 1) })}>← Prev</button>
            <span className="label">Page {page} / {pages}</span>
            <button className="btn small" disabled={page >= pages} onClick={() => update({ page: String(page + 1) })}>Next →</button>
          </div>
        )}
      </div>
    </>
  )
}
