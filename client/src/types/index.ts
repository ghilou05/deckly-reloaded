export interface Deck {
  id: number
  name: string
  description?: string
  isAutomatic: boolean
  language: string
  sourceLanguage: string
}

export interface Card {
  id: number
  front: string
  back: string
  deckId: number
}

export interface ReviewRequest {
  cardId: number
  outcome: 0 | 1
}

export interface AuthResponse {
  token: string
  username: string
}
