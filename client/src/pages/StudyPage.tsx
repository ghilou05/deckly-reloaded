import { useState, useEffect, useCallback } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import api from '../api/axios'
import type { Card } from '../types'

type StudyState = 'loading' | 'question' | 'answer' | 'done' | 'error'

export default function StudyPage() {
  const { deckId } = useParams<{ deckId: string }>()
  const navigate = useNavigate()
  const [studyState, setStudyState] = useState<StudyState>('loading')
  const [card, setCard] = useState<Card | null>(null)
  const [sessionCorrect, setSessionCorrect] = useState(0)
  const [sessionTotal, setSessionTotal] = useState(0)
  const [submitting, setSubmitting] = useState(false)

  const fetchNext = useCallback(async () => {
    setStudyState('loading')
    try {
      const res = await api.get<Card>(`/api/reviews/deck/${deckId}/next`)
      if (!res.data?.id) {
        setStudyState('done')
        return
      }
      setCard(res.data)
      setStudyState('question')
    } catch (err: unknown) {
      const status =
        err && typeof err === 'object' && 'response' in err
          ? (err as { response?: { status?: number } }).response?.status
          : null
      setStudyState(status === 404 ? 'done' : 'error')
    }
  }, [deckId])

  useEffect(() => { void fetchNext() }, [fetchNext])

  const handleReveal = () => setStudyState('answer')

  const handleOutcome = async (outcome: 0 | 1) => {
    if (!card) return
    setSubmitting(true)
    try {
      await api.post('/api/reviews', { cardId: card.id, outcome })
      setSessionTotal((t) => t + 1)
      if (outcome === 0) setSessionCorrect((c) => c + 1)
    } catch {
      // submit silently — still advance
    } finally {
      setSubmitting(false)
      void fetchNext()
    }
  }

  const accuracy = sessionTotal > 0 ? Math.round((sessionCorrect / sessionTotal) * 100) : null

  return (
    <div>
      <div className="flex items-center justify-between mb-10">
        <button
          onClick={() => navigate(`/deck/${deckId}`)}
          className="text-slate-500 hover:text-slate-300 text-sm transition-colors flex items-center gap-1"
        >
          ← Back to Deck
        </button>
        {sessionTotal > 0 && (
          <div className="flex items-center gap-3 text-sm">
            <span className="text-green-400 font-medium">{sessionCorrect} correct</span>
            <span className="text-slate-700">|</span>
            <span className="text-slate-400">{sessionTotal} reviewed</span>
            {accuracy !== null && (
              <span className="bg-slate-800 text-slate-300 px-2.5 py-1 rounded-lg text-xs font-medium">
                {accuracy}%
              </span>
            )}
          </div>
        )}
      </div>

      <div className="max-w-2xl mx-auto">
        {studyState === 'loading' && (
          <div className="flex items-center justify-center h-64">
            <div className="text-slate-500 text-sm">Loading next card...</div>
          </div>
        )}

        {studyState === 'error' && (
          <div className="text-center py-20 bg-slate-900 border border-slate-800 rounded-2xl">
            <p className="text-red-400 mb-4 text-sm">Something went wrong loading the next card.</p>
            <button
              onClick={() => void fetchNext()}
              className="bg-slate-800 hover:bg-slate-700 text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
            >
              Try Again
            </button>
          </div>
        )}

        {studyState === 'done' && (
          <div className="text-center py-16 bg-slate-900 border border-slate-800 rounded-2xl">
            <div className="w-14 h-14 bg-blue-600/20 rounded-full flex items-center justify-center mx-auto mb-4">
              <svg className="w-7 h-7 text-blue-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
              </svg>
            </div>
            <h2 className="text-white text-xl font-semibold mb-2">All caught up!</h2>
            <p className="text-slate-500 text-sm mb-2">No more cards due for review.</p>
            {sessionTotal > 0 && (
              <p className="text-slate-600 text-sm mb-8">
                Session: {sessionCorrect}/{sessionTotal} correct
                {accuracy !== null && ` (${accuracy}%)`}
              </p>
            )}
            <div className="flex gap-3 justify-center">
              <button
                onClick={() => void fetchNext()}
                className="bg-slate-800 hover:bg-slate-700 text-slate-300 px-5 py-2 rounded-xl text-sm font-medium transition-colors"
              >
                Refresh
              </button>
              <button
                onClick={() => navigate(`/deck/${deckId}`)}
                className="bg-blue-600 hover:bg-blue-500 text-white px-5 py-2 rounded-xl text-sm font-medium transition-colors"
              >
                Back to Deck
              </button>
            </div>
          </div>
        )}

        {(studyState === 'question' || studyState === 'answer') && card && (
          <div className="space-y-4">
            <div className="bg-slate-900 border border-slate-800 rounded-2xl overflow-hidden">
              <div className="p-8">
                <p className="text-xs font-medium text-slate-600 uppercase tracking-wider mb-5">Question</p>
                <p className="text-white text-lg leading-relaxed">{card.front}</p>
              </div>

              {studyState === 'answer' && (
                <div className="border-t border-slate-800 p-8 bg-slate-900/50">
                  <p className="text-xs font-medium text-blue-500 uppercase tracking-wider mb-5">Answer</p>
                  <p className="text-slate-200 text-lg leading-relaxed">{card.back}</p>
                </div>
              )}
            </div>

            {studyState === 'question' && (
              <div className="text-center pt-2">
                <button
                  onClick={handleReveal}
                  className="bg-slate-800 hover:bg-slate-700 border border-slate-700 text-white px-10 py-3 rounded-xl text-sm font-medium transition-colors"
                >
                  Reveal Answer
                </button>
              </div>
            )}

            {studyState === 'answer' && (
              <div className="flex gap-3 pt-2">
                <button
                  onClick={() => void handleOutcome(1)}
                  disabled={submitting}
                  className="flex-1 flex items-center justify-center gap-2 bg-red-950/40 hover:bg-red-950/70 border border-red-900/50 hover:border-red-800 text-red-400 hover:text-red-300 py-4 rounded-2xl text-sm font-medium transition-all disabled:opacity-40"
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M6 18L18 6M6 6l12 12" />
                  </svg>
                  Incorrect
                </button>
                <button
                  onClick={() => void handleOutcome(0)}
                  disabled={submitting}
                  className="flex-1 flex items-center justify-center gap-2 bg-green-950/40 hover:bg-green-950/70 border border-green-900/50 hover:border-green-800 text-green-400 hover:text-green-300 py-4 rounded-2xl text-sm font-medium transition-all disabled:opacity-40"
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M5 13l4 4L19 7" />
                  </svg>
                  Correct
                </button>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  )
}
