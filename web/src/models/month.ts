/** Reserve: dinheiro guardado (reserva de emergência, poupança). Não é gasto, mas sai do saldo do mês. */
export type EntryKind = 'Income' | 'Expense' | 'Reserve'
export type EntryStatus = 'Pending' | 'Paid' | 'Overdue'

export interface Group {
  id: number
  name: string
  kind: EntryKind
  sortOrder: number
  active: boolean
}

export interface Entry {
  id: number
  groupId: number
  kind: EntryKind
  description: string
  amount: number
  dueDay: number | null
  dueDate: string | null
  status: EntryStatus
  paidOn: string | null
  notes: string | null
  recurrenceId: number | null
  installmentPlanId: number | null
  installmentNumber: number | null
  installmentTotal: number | null
  cardId: number | null
  declaredAmount: number | null
  undetailedAmount: number | null
  purchases: CardPurchase[]
  categoryId: number | null
  paidBy: string | null
  audit: Audit
}

/** Quem criou e quem fez a última alteração (ids de usuário; nulos em registros antigos). */
export interface Audit {
  createdBy: string | null
  createdAt: string
  updatedBy: string | null
  updatedAt: string
}

export interface CardPurchase {
  id: number
  audit: Audit
  description: string
  amount: number
  purchaseDate: string | null
  installmentPlanId: number | null
  installmentNumber: number | null
  installmentTotal: number | null
  categoryId: number | null
}

/** Compra nova na fatura. `replacesEntryId`: avulso do mesmo mês que ela substitui (é excluído junto). */
/** currentInstallment: parcela que cai nesta fatura (compra já em andamento começa na 3 de 10, por exemplo). */
export type NewPurchaseInput = PurchaseInput & { installments: number; currentInstallment?: number; replacesEntryId?: number | null }

export interface PurchaseInput {
  description: string
  amount: number
  purchaseDate: string | null
  categoryId: number | null
}

/** Categoria opcional (Mercado, Saúde...): com o quê o dinheiro foi gasto. Independe do grupo. */
export interface Category {
  id: number
  name: string
  active: boolean
}

export interface GroupTotal {
  groupId: number
  name: string
  kind: EntryKind
  total: number
  paid: number
}

export interface MonthSummary {
  totalIncome: number
  receivedIncome: number
  totalExpense: number
  paidExpense: number
  pendingExpense: number
  overdueExpense: number
  overdueCount: number
  /** Entradas menos saídas menos o que vai para a reserva. */
  balance: number
  groups: GroupTotal[]
  /** Quanto vai para a reserva este mês, e quanto disso já foi guardado. */
  totalReserve: number
  savedReserve: number
}

export interface MonthNote {
  id: number
  title: string | null
  content: string
  updatedAt: string
}

export interface MonthNoteInput {
  title: string | null
  content: string
}

export interface MonthDetail {
  id: number
  year: number
  month: number
  notes: MonthNote[]
  closedAt: string | null
  entries: Entry[]
  summary: MonthSummary
}

export interface MonthView {
  year: number
  month: number
  opened: boolean
  previousOpened: boolean
  detail: MonthDetail | null
}

export interface EntryInput {
  groupId: number
  description: string
  amount: number
  dueDay: number | null
  notes: string | null
  categoryId: number | null
  /** Só ao editar um lançamento avulso: vira a parcela atual de um parcelamento novo. */
  currentInstallment?: number | null
  totalInstallments?: number | null
  /** Com totalInstallments: valor de cada parcela, da 1 até o total (parcelas com valores diferentes). */
  installmentAmounts?: number[]
  /** Só ao editar um lançamento avulso: o novo valor vale também para as cópias dos meses seguintes. */
  applyAmountToFollowing?: boolean
  /** Só ao editar um lançamento avulso: vira um fixo a partir deste mês. */
  makeRecurring?: boolean
  /** Com makeRecurring: repete por estes meses, contando este (nulo = até encerrar). */
  recurringMonths?: number | null
}

/** Cópia avulsa de um lançamento num mês aberto seguinte (mesmo grupo e descrição, ainda não paga). */
export interface FollowingCopy {
  entryId: number
  year: number
  month: number
  amount: number
}
