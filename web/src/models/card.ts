export interface Card {
  id: number
  groupId: number
  name: string
  holder: string | null
  dueDay: number
  isThirdParty: boolean
  active: boolean
}

export interface CardInput {
  groupId: number
  name: string
  holder: string | null
  dueDay: number
  isThirdParty: boolean
}
