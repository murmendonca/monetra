import type { EntryKind } from './month'

export interface Recurrence {
  id: number
  groupId: number
  groupName: string
  kind: EntryKind
  description: string
  amount: number
  dueDay: number | null
  notes: string | null
  startYear: number
  startMonth: number
  endYear: number | null
  endMonth: number | null
  active: boolean
  categoryId: number | null
}

export interface InstallmentPlan {
  id: number
  groupId: number
  groupName: string
  kind: EntryKind
  description: string
  installmentAmount: number
  /** Parcelas com valores diferentes: o valor de cada uma, da 1 até o total (nulo = todas iguais). */
  installmentAmounts: number[] | null
  totalInstallments: number
  firstInstallmentNumber: number
  firstYear: number
  firstMonth: number
  lastYear: number
  lastMonth: number
  dueDay: number | null
  notes: string | null
  paidInstallments: number
  remainingInstallments: number
  remainingAmount: number
  endedEarly: boolean
  finished: boolean
  cardId: number | null
  cardName: string | null
  categoryId: number | null
}

export interface TemplateData {
  groupId: number
  description: string
  amount: number
  dueDay: number | null
  notes: string | null
  categoryId: number | null
}
