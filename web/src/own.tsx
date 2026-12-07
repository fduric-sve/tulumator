import type { HubConnection } from '@microsoft/signalr'
import { Fragment, useEffect, useState, type FormEvent } from 'react'
import { tint } from './art'

// Settings → "Moja pitanja": the owner's own questions for the games that can take them. Laptop UI: mouse and keyboard.

type Question = { id?: string; prompt?: string | null; answer?: string | number | null; options?: string[] | null; accepted?: string[] | null; unit?: string | null }
/** form: choice | text | number | prompt | word, which decides the fields a question of that game has. */
type Game = { id: string; title: string; group: string; form: string; questions: Question[] }
type Draft = { id?: string; prompt: string; answer: string; options: string[]; right: number; accepted: string; unit: string }

const BLANK: Draft = { prompt: '', answer: '', options: ['', '', '', ''], right: 0, accepted: '', unit: '' }

export function OwnQuestions({ conn }: { conn: HubConnection | null }) {
  const [games, setGames] = useState<Game[] | null>(null)
  const [gameId, setGameId] = useState('')
  const [draft, setDraft] = useState<Draft>(BLANK)
  const [error, setError] = useState('')
  // Deleting takes two clicks, like resetting a game: the first one only arms the button for a few seconds.
  const [armed, setArmed] = useState('')
  useEffect(() => {
    if (!armed) return
    const id = setTimeout(() => setArmed(''), 4000)
    return () => clearTimeout(id)
  }, [armed])

  const load = () =>
    void conn?.invoke<{ games: Game[] }>('OwnQuestions').then(
      answer => setGames(answer.games),
      () => setError('Nema veze sa serverom.'),
    )
  useEffect(load, [conn])

  const game = games?.find(g => g.id === gameId)
  const open = (id: string) => {
    setGameId(id)
    setDraft(BLANK)
    setError('')
  }
  const edit = (q: Question) => {
    const options = [...(q.options ?? [])]
    while (options.length < 2) options.push('')
    setDraft({ id: q.id, prompt: q.prompt ?? '', answer: String(q.answer ?? ''), options: q.options ? options : BLANK.options, right: Math.max(0, options.indexOf(String(q.answer))), accepted: (q.accepted ?? []).join(', '), unit: q.unit ?? '' })
    setError('')
  }
  const save = async (e: FormEvent) => {
    e.preventDefault()
    if (!game) return
    const { form } = game
    const options = draft.options.map(option => option.trim())
    const question: Question = {
      id: draft.id,
      prompt: form === 'word' ? null : draft.prompt.trim(),
      answer: form === 'choice' ? options[draft.right] : form === 'number' ? Number(draft.answer.replace(',', '.')) : form === 'prompt' ? null : draft.answer.trim(),
      options: form === 'choice' ? options.filter(Boolean) : null,
      accepted: form === 'text' ? draft.accepted.split(',').map(word => word.trim()).filter(Boolean) : null,
      unit: form === 'number' ? draft.unit.trim() || null : null,
    }
    const result = await conn!.invoke<{ ok: boolean; error?: string | null }>('SaveOwnQuestion', game.id, question).catch(() => ({ ok: false, error: 'Nema veze sa serverom.' }))
    if (!result.ok) return setError(result.error ?? 'Nije spremljeno.')
    setDraft(BLANK)
    setError('')
    load()
  }
  const remove = async (id: string) => {
    if (armed !== id) return setArmed(id)
    setArmed('')
    await conn!.invoke('DeleteOwnQuestion', gameId, id).catch(() => setError('Nema veze sa serverom.'))
    if (draft.id === id) setDraft(BLANK)
    load()
  }
  const text = (key: 'prompt' | 'answer' | 'accepted' | 'unit', label: string, hint?: string) => (
    <label className="row">
      <span>
        <b>{label}</b>
        {hint && <small>{hint}</small>}
      </span>
      <input type="text" maxLength={200} autoComplete="off" value={draft[key]} onChange={e => setDraft({ ...draft, [key]: e.target.value })} />
    </label>
  )

  if (!games) return <p className="lead">{error || 'Učitavam…'}</p>
  return (
    <div className="own">
      {/* The games that take own questions, shelf by shelf, each with how many it has. */}
      <div className="shelves">
        {games.map((g, i) => (
          <Fragment key={g.id}>
            {g.group !== games[i - 1]?.group && <small>{g.group}</small>}
            <button className={g.id === gameId ? 'on' : ''} aria-pressed={g.id === gameId} style={tint(g.id, g.group)} onClick={() => open(g.id)}>
              <span>{g.title}</span>
              {g.questions.length > 0 && <i>{g.questions.length}</i>}
            </button>
          </Fragment>
        ))}
      </div>
      {!game ? (
        <p className="lead">Odaberi igru lijevo. Vlastita pitanja dolaze prva na red.</p>
      ) : (
        <div className="desk">
          <p className="lead">Vlastita pitanja dolaze prva na red.</p>
          <form onSubmit={save}>
            {game.form !== 'word' && text('prompt', 'Pitanje')}
            {game.form === 'choice' && (
              <>
                {draft.options.map((option, i) => (
                  <label key={i} className="row">
                    <input type="radio" name="right" aria-label={`Točna je opcija ${i + 1}`} checked={draft.right === i} onChange={() => setDraft({ ...draft, right: i })} />
                    <input type="text" maxLength={100} autoComplete="off" placeholder={`Opcija ${i + 1}`} value={option} onChange={e => setDraft({ ...draft, options: draft.options.map((o, j) => (j === i ? e.target.value : o)) })} />
                  </label>
                ))}
                <span className="seg">
                  <button type="button" disabled={draft.options.length >= 6} onClick={() => setDraft({ ...draft, options: [...draft.options, ''] })}>
                    + opcija
                  </button>
                  <button type="button" disabled={draft.options.length <= 2} onClick={() => setDraft({ ...draft, options: draft.options.slice(0, -1), right: Math.min(draft.right, draft.options.length - 2) })}>
                    − opcija
                  </button>
                </span>
              </>
            )}
            {(game.form === 'text' || game.form === 'number') && text('answer', 'Točan odgovor')}
            {game.form === 'word' && text('answer', 'Pojam')}
            {game.form === 'text' && text('accepted', 'Priznaje se i', 'Odvoji zarezom.')}
            {game.form === 'number' && text('unit', 'Jedinica', 'npr. km, kg, godina')}
            {error && (
              <p className="error" role="alert">
                {error}
              </p>
            )}
            <span className="seg">
              <button className="on">{draft.id ? 'Spremi izmjenu' : 'Spremi'}</button>
              {draft.id && (
                <button type="button" onClick={() => setDraft(BLANK)}>
                  Odustani
                </button>
              )}
            </span>
          </form>
          {game.questions.length === 0 && <p className="lead">Još nema vlastitih pitanja.</p>}
          {game.questions.map(q => (
            <div key={q.id} className="row">
              <span>
                <b>{q.prompt || q.answer}</b>
                {q.prompt && q.answer != null && (
                  <small>
                    {q.answer} {q.unit}
                  </small>
                )}
              </span>
              <span className="seg">
                <button onClick={() => edit(q)}>Uredi</button>
                <button onClick={() => void remove(q.id!)}>{armed === q.id ? 'Sigurno?' : 'Obriši'}</button>
              </span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
