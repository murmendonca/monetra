export interface DashboardMonth {
  year: number
  month: number
  hasData: boolean
  income: number
  expense: number
  balance: number
  paidExpense: number
  reserve: number
}

export interface DashboardGroup {
  groupId: number
  name: string
  total: number
  share: number
  monthlyAverage: number
}

export interface DashboardTopExpense {
  description: string
  groupName: string
  total: number
  months: number
}

export interface DashboardTotals {
  income: number
  expense: number
  balance: number
  averageIncome: number
  averageExpense: number
  monthsWithData: number
  reserve: number
}

/** A reserva acumulada: o que já foi guardado até cada mês do período. */
export interface DashboardReserve {
  total: number
  months: { year: number; month: number; saved: number; accumulated: number }[]
}

export interface DashboardCategory {
  /** null = sem categoria */
  categoryId: number | null
  name: string
  total: number
  share: number
}

export interface Dashboard {
  fromYear: number
  fromMonth: number
  toYear: number
  toMonth: number
  firstYear: number | null
  firstMonth: number | null
  lastYear: number | null
  lastMonth: number | null
  totals: DashboardTotals
  months: DashboardMonth[]
  groups: DashboardGroup[]
  topExpenses: DashboardTopExpense[]
  categories: DashboardCategory[]
  /** null quando o espaço não usa reserva. */
  reserve: DashboardReserve | null
}

export interface Period {
  fromYear: number
  fromMonth: number
  toYear: number
  toMonth: number
}

export interface InstallmentOutlookItem {
  description: string
  groupName: string
  installmentAmount: number
  variableAmounts: boolean
  remainingInstallments: number
  remainingAmount: number
  lastYear: number
  lastMonth: number
  fromNotes: boolean
}

export interface InstallmentOutlook {
  totalRemaining: number
  currentMonthAmount: number
  endYear: number | null
  endMonth: number | null
  items: InstallmentOutlookItem[]
  months: { year: number; month: number; amount: number }[]
}
