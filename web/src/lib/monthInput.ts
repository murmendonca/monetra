/** Converte entre o valor de <input type="month"> ("2026-11") e ano/mês. */
export function toMonthInput(year: number, month: number) {
  return `${year}-${String(month).padStart(2, '0')}`
}

export function fromMonthInput(value: string): { year: number; month: number } | null {
  const match = /^(\d{4})-(\d{2})$/.exec(value)
  if (!match) return null
  return { year: Number(match[1]), month: Number(match[2]) }
}
