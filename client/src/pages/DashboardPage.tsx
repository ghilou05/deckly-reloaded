import { useState, useEffect } from 'react'

const LANGUAGES = [
  'Arabic', 'Chinese', 'Czech', 'Danish', 'Dutch', 'English', 'Finnish',
  'French', 'German', 'Greek', 'Hebrew', 'Hindi', 'Hungarian', 'Italian',
  'Japanese', 'Korean', 'Norwegian', 'Polish', 'Portuguese', 'Romanian',
  'Russian', 'Spanish', 'Swedish', 'Turkish', 'Ukrainian',
]
import { Link } from 'react-router-dom'
import api from '../api/axios'
import type { Deck } from '../types'

export default function DashboardPage() {
  const [decks, setDecks] = useState<Deck[]>([])
  const [loading, setLoading] = useState(true)
  const [creating, setCreating] = useState(false)
  const [showForm, setShowForm] = useState(false)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [isAutomatic, setIsAutomatic] = useState(false)
  const [language, setLanguage] = useState('')
  const [sourceLanguage, setSourceLanguage] = useState('English')
  const [error, setError] = useState('')

  const fetchDecks = async () => {
    try {
      const res = await api.get<Deck[]>('/api/decks')
      setDecks(Array.isArray(res.data) ? res.data : [])
    } catch {
      setError('Failed to load decks.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { void fetchDecks() }, [])

  const resetForm = () => {
    setName('')
    setDescription('')
    setIsAutomatic(false)
    setLanguage('')
    setSourceLanguage('English')
    setShowForm(false)
  }

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!name.trim()) return
    setCreating(true)
    try {
      await api.post('/api/decks', {
        name: name.trim(),
        description: description.trim(),
        isAutomatic,
        language: language.trim(),
        sourceLanguage: sourceLanguage.trim() || 'English',
      })
      resetForm()
      void fetchDecks()
    } catch {
      setError('Failed to create deck.')
    } finally {
      setCreating(false)
    }
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="text-slate-500 text-sm">Loading decks...</div>
      </div>
    )
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-8">
        <div>
          <h1 className="text-2xl font-bold text-white">My Decks</h1>
          <p className="text-slate-500 text-sm mt-1">
            {decks.length} {decks.length === 1 ? 'deck' : 'decks'}
          </p>
        </div>
        <button
          onClick={() => setShowForm(!showForm)}
          className="bg-blue-600 hover:bg-blue-500 text-white px-4 py-2 rounded-xl text-sm font-medium transition-colors shadow-lg shadow-blue-900/30"
        >
          + New Deck
        </button>
      </div>

      {showForm && (
        <form
          onSubmit={handleCreate}
          className="bg-slate-900 border border-slate-800 rounded-2xl p-6 mb-6"
        >
          <h2 className="text-xs font-medium text-slate-500 uppercase tracking-wider mb-4">
            New Deck
          </h2>
          <div className="space-y-4">
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Deck name"
              required
              autoFocus
              className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white placeholder-slate-500 focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm"
            />
            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Description (optional)"
              className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white placeholder-slate-500 focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm"
            />

            {/* Auto / Manual toggle */}
            <div className="flex bg-slate-800 rounded-xl p-1 gap-1">
              <button
                type="button"
                onClick={() => setIsAutomatic(false)}
                className={`flex-1 py-2 rounded-lg text-sm font-medium transition-all ${
                  !isAutomatic
                    ? 'bg-blue-600 text-white shadow-md shadow-blue-900/40'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                Manual
              </button>
              <button
                type="button"
                onClick={() => setIsAutomatic(true)}
                className={`flex-1 py-2 rounded-lg text-sm font-medium transition-all ${
                  isAutomatic
                    ? 'bg-blue-600 text-white shadow-md shadow-blue-900/40'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                Automatic
              </button>
            </div>

            {isAutomatic && (
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs text-slate-400 mb-1.5 uppercase tracking-wider">
                    Target Language
                  </label>
                  <select
                    value={language}
                    onChange={(e) => setLanguage(e.target.value)}
                    required={isAutomatic}
                    className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm"
                  >
                    <option value="" disabled>Select language</option>
                    {LANGUAGES.map((lang) => (
                      <option key={lang} value={lang}>{lang}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs text-slate-400 mb-1.5 uppercase tracking-wider">
                    Source Language
                  </label>
                  <select
                    value={sourceLanguage}
                    onChange={(e) => setSourceLanguage(e.target.value)}
                    className="w-full bg-slate-800 border border-slate-700 rounded-xl px-4 py-3 text-white focus:outline-none focus:border-blue-500 focus:ring-1 focus:ring-blue-500/30 transition-all text-sm"
                  >
                    {LANGUAGES.map((lang) => (
                      <option key={lang} value={lang}>{lang}</option>
                    ))}
                  </select>
                </div>
              </div>
            )}

            <div className="flex gap-3 pt-1">
              <button
                type="submit"
                disabled={creating}
                className="bg-blue-600 hover:bg-blue-500 disabled:opacity-50 text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
              >
                {creating ? 'Creating...' : 'Create Deck'}
              </button>
              <button
                type="button"
                onClick={resetForm}
                className="bg-slate-800 hover:bg-slate-700 text-slate-400 hover:text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
              >
                Cancel
              </button>
            </div>
          </div>
        </form>
      )}

      {error && (
        <div className="bg-red-950/50 border border-red-800/60 rounded-xl px-4 py-3 text-red-400 text-sm mb-6">
          {error}
        </div>
      )}

      {decks.length === 0 && !showForm ? (
        <div className="text-center py-20 border border-dashed border-slate-800 rounded-2xl">
          <p className="text-slate-400 text-sm">No decks yet.</p>
          <p className="text-slate-600 text-xs mt-1">Click "+ New Deck" to get started.</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          {decks.map((deck) => (
            <div
              key={deck.id}
              className="bg-slate-900 border border-slate-800 rounded-2xl p-5 hover:border-slate-700 transition-all hover:shadow-lg hover:shadow-slate-900/50 flex flex-col"
            >
              <div className="flex-1">
                <div className="flex items-start justify-between gap-2">
                  <h3 className="text-white font-semibold truncate">{deck.name}</h3>
                  <span className={`text-xs px-2 py-0.5 rounded-full flex-shrink-0 ${
                    deck.isAutomatic
                      ? 'bg-blue-900/50 text-blue-400'
                      : 'bg-slate-800 text-slate-500'
                  }`}>
                    {deck.isAutomatic ? 'Auto' : 'Manual'}
                  </span>
                </div>
                {deck.description && (
                  <p className="text-slate-500 text-sm mt-1 truncate">{deck.description}</p>
                )}
                {deck.isAutomatic && deck.language && (
                  <p className="text-slate-600 text-xs mt-1">
                    {deck.sourceLanguage} → {deck.language}
                  </p>
                )}
              </div>
              <div className="flex gap-2 mt-5">
                <Link
                  to={`/deck/${deck.id}`}
                  className="flex-1 text-center bg-slate-800 hover:bg-slate-700 text-slate-300 hover:text-white px-3 py-2 rounded-xl text-sm font-medium transition-colors"
                >
                  Manage
                </Link>
                <Link
                  to={`/study/${deck.id}`}
                  className="flex-1 text-center bg-blue-600 hover:bg-blue-500 text-white px-3 py-2 rounded-xl text-sm font-medium transition-colors shadow-md shadow-blue-900/30"
                >
                  Study
                </Link>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
