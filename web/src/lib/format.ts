const currency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' })

export function formatCurrency(value: number) {
  return currency.format(value)
}

/** Aceita "1.234,56", "1234,56", "1234.56" ou "R$ 1.234,56". Retorna null se não for um número válido. */
export function parseCurrency(input: string): number | null {
  const clean = input.replace(/[R$\s]/g, '')
  if (!clean) return null
  const normalized = clean.includes(',') ? clean.replace(/\./g, '').replace(',', '.') : clean
  if (!/^\d+(\.\d{1,2})?$/.test(normalized)) return null
  return Number(normalized)
}

export function formatAmountInput(value: number) {
  return value.toFixed(2).replace('.', ',')
}

const monthNames = ['Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho', 'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro']

export function monthLabel(year: number, month: number) {
  return `${monthNames[month - 1]} ${year}`
}

export function shiftMonth(year: number, month: number, delta: number) {
  const index = year * 12 + (month - 1) + delta
  return { year: Math.floor(index / 12), month: (index % 12) + 1 }
}

/** Mês atual no fuso de São Paulo. */
export function currentMonth() {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Sao_Paulo', year: 'numeric', month: '2-digit' })
    .formatToParts(new Date())
  return {
    year: Number(parts.find((p) => p.type === 'year')!.value),
    month: Number(parts.find((p) => p.type === 'month')!.value),
  }
}

export function formatDate(isoDate: string) {
  const [y, m, d] = isoDate.split('-')
  return `${d}/${m}/${y}`
}

/** "2026-11-05" → "05/11" (o ano é óbvio dentro do mês). */
export function formatDayMonth(isoDate: string) {
  const [, m, d] = isoDate.split('-')
  return `${d}/${m}`
}
