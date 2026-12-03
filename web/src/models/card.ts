export interface Card {
  id: number
  groupId: number
  name: string
  holder: string | null
  dueDay: number
  /** Dia em que a fatura fecha (opcional). */
  closingDay: number | null
  isThirdParty: boolean
  active: boolean
}

export interface CardInput {
  groupId: number
  name: string
  holder: string | null
  dueDay: number
  closingDay: number | null
  isThirdParty: boolean
}
