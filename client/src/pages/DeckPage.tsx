import { useState, useEffect } from 'react'
import { useParams, Link, useNavigate } from 'react-router-dom'
import api from '../api/axios'
import type { Card, Deck } from '../types'

export default function DeckPage() {
  const { deckId } = useParams<{ deckId: string }>()
  const navigate = useNavigate()
  const [deck, setDeck] = useState<Deck | null>(null)
  const [cards, setCards] = useState<Card[]>([])
  const [loading, setLoading] = useState(true)
  const [showForm, setShowForm] = useState(false)
  const [front, setFront] = useState('')
  const [back, setBack] = useState('')
  const [adding, setAdding] = useState(false)
  const [deletingId, setDeletingId] = useState<number | null>(null)
  const [error, setError] = useState('')

  const fetchData = async () => {
    try {
      const [decksRes, cardsRes] = await Promise.all([
        api.get<Deck[]>('/api/decks'),
        api.get<Card[]>(`/api/cards/deck/${deckId}`),
      ])
      const found = decksRes.data.find((d) => d.id === Number(deckId))
      setDeck(found ?? null)
      setCards(cardsRes.data)
    } catch {
      setError('Failed to load data.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { void fetchData() }, [deckId])

  const handleAddCard = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!front.trim()) return
    if (!deck?.isAutomatic && !back.trim()) return
    setAdding(true)
    try {
      await api.post('/api/cards', { front: front.trim(), back: back.trim(), deckId: Number(deckId) })
      setFront('')
      setBack('')
      setShowForm(false)
      void fetchData()
    } catch {
      setError('Failed to add card.')
    } finally {
      setAdding(false)
    }
  }

  const handleDelete = async (cardId: number) => {
    setDeletingId(cardId)
    try {
      await api.delete(`/api/cards/${cardId}`)
      setCards((prev) => prev.filter((c) => c.id !== cardId))
    } catch {
      setError('Failed to delete card.')
    } finally {
      setDeletingId(null)
    }
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="text-slate-500 text-sm">Loading...</div>
      </div>
    )
  }

  return (
    <div>
      <button
        onClick={() => navigate('/dashboard')}
        className="text-slate-500 hover:text-slate-300 text-sm transition-colors mb-6 flex items-center gap-1"
      >
        ← Dashboard
      </button>

      <div className="flex items-start justify-between mb-8 gap-4">
        <div>
          <h1 className="text-2xl font-bold text-white">{deck?.name ?? 'Deck'}</h1>
          {deck?.description && (
            <p className="text-slate-500 text-sm mt-1">{deck.description}</p>
          )}
          <p className="text-slate-600 text-xs mt-2">
            {cards.length} {cards.length === 1 ? 'card' : 'cards'}
          </p>
        </div>
        <div className="flex gap-2 flex-shrink-0">
          <Link
            to={`/study/${deckId}`}
            className="bg-blue-600 hover:bg-blue-500 text-white px-4 py-2 rounded-xl text-sm font-medium transition-colors shadow-md shadow-blue-900/30"
          >
            Study
          </Link>
          <button
            onClick={() => setShowForm(!showForm)}
            className="bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white px-4 py-2 rounded-xl text-sm font-medium transition-colors"
          >
            + Add Card
          </button>
        </div>
      </div>

      {showForm && (
        <form
          onSubmit={handleAddCard}
          className="bg-slate-900 border border-slate-800 rounded-2xl p-6 mb-6"
        >
          <h2 className="text-xs font-medium text-slate-500 uppercase tracking-wider mb-4">
            New Card
          </h2>
          <div className={`grid gap-4 mb-4 ${deck?.isAutomatic ? 'grid-cols-1' : 'grid-cols-1 md:grid-cols-2'}`}>
            <div>
              <label className="block text-xs text-slate-400 mb-1.5 uppercase tracking-wider">
                {deck?.isAutomatic ? deck.sourceLanguage || 'Source' : 'Front'}
              </label>
              <textarea
                value={front}
                onChange={(e) => setFront(e.target.value)}
                placeholder={deck?.isAutomatic ? `Enter word in ${deck.sourceLanguage || 'source language'}...` : 'Question or term...'}
                required
                rows={4}
                autoFocus
                className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white placeholder-slate-500 focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm resize-none"
              />
            </div>
            {deck?.isAutomatic ? (
              <p className="text-xs text-slate-500">
                Will be automatically translated to <span className="text-slate-400">{deck.language}</span>.
              </p>
            ) : (
              <div>
                <label className="block text-xs text-slate-400 mb-1.5 uppercase tracking-wider">Back</label>
                <textarea
                  value={back}
                  onChange={(e) => setBack(e.target.value)}
                  placeholder="Answer or definition..."
                  required
                  rows={4}
                  className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white placeholder-slate-500 focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm resize-none"
                />
              </div>
            )}
          </div>
          <div className="flex gap-3">
            <button
              type="submit"
              disabled={adding}
              className="bg-blue-600 hover:bg-blue-500 disabled:opacity-50 text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
            >
              {adding ? 'Adding...' : 'Add Card'}
            </button>
            <button
              type="button"
              onClick={() => { setShowForm(false); setFront(''); setBack('') }}
              className="bg-slate-800 hover:bg-slate-700 text-slate-400 hover:text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
            >
              Cancel
            </button>
          </div>
        </form>
      )}

      {error && (
        <div className="bg-red-950/50 border border-red-800/60 rounded-xl px-4 py-3 text-red-400 text-sm mb-6">
          {error}
        </div>
      )}

      {cards.length === 0 && !showForm ? (
        <div className="text-center py-20 border border-dashed border-slate-800 rounded-2xl">
          <p className="text-slate-400 text-sm">No cards yet.</p>
          <p className="text-slate-600 text-xs mt-1">Click "+ Add Card" to start building this deck.</p>
        </div>
      ) : (
        <div className="space-y-3">
          {cards.map((card) => (
            <div
              key={card.id}
              className="bg-slate-900 border border-slate-800 rounded-2xl p-5 flex items-start gap-4 hover:border-slate-700 transition-colors group"
            >
              <div className="flex-1 grid grid-cols-1 md:grid-cols-2 gap-4 min-w-0">
                <div>
                  <span className="text-xs font-medium text-slate-600 uppercase tracking-wider">Front</span>
                  <p className="text-white text-sm mt-1.5 leading-relaxed">{card.front}</p>
                </div>
                <div>
                  <span className="text-xs font-medium text-slate-600 uppercase tracking-wider">Back</span>
                  <p className="text-slate-300 text-sm mt-1.5 leading-relaxed">{card.back}</p>
                </div>
              </div>
              <button
                onClick={() => void handleDelete(card.id)}
                disabled={deletingId === card.id}
                className="text-slate-700 hover:text-red-400 disabled:opacity-40 transition-colors flex-shrink-0 p-1 opacity-0 group-hover:opacity-100"
                title="Delete card"
              >
                {deletingId === card.id ? (
                  <span className="text-xs">...</span>
                ) : (
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                  </svg>
                )}
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
