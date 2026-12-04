/** Situação do mês da planilha frente ao espaço. */
export type SpreadsheetMonthStatus = 'new' | 'exists' | 'closed' | 'empty'

export interface SpreadsheetMonthPreview {
  year: number
  month: number
  sheetName: string
  entries: number
  income: number
  expense: number
  sheetIncome: number | null
  sheetExpense: number | null
  status: SpreadsheetMonthStatus
  /** Mês depois do atual: fica de fora quando a importação vai só até o mês atual. */
  future: boolean
  warnings: string[]
}

export interface SpreadsheetImportPreview {
  months: SpreadsheetMonthPreview[]
  skippedSheets: { sheetName: string; reason: string }[]
  /** Grupos desativados que recebem lançamentos da planilha: entram mesmo assim, e o grupo continua desativado. */
  inactiveGroups: string[]
}

export interface SpreadsheetImportResult {
  imported: number
  replaced: number
  skipped: number
  months: { year: number; month: number; status: 'imported' | 'replaced' | 'skipped'; reason: string | null; entries: number }[]
}
