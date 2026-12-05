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

/** Valor salvo no formato do campo mascarado (ex.: 1234.5 → "1.234,50"). */
export function formatAmountInput(value: number) {
  return amountFormat.format(value)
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



/** 0.3971 → "39,7%". */
export function formatPercent(value: number) {
  return new Intl.NumberFormat('pt-BR', { style: 'percent', maximumFractionDigits: 1 }).format(value)
}

/** Data de hoje no fuso de São Paulo, como "2026-12-14". */
export function todayIso() {
  return new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Sao_Paulo', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
}

/** Dias corridos de `from` até `to` (datas ISO "aaaa-mm-dd"); negativo se `to` já passou. */
export function daysBetween(from: string, to: string) {
  const utc = (iso: string) => {
    const [y, m, d] = iso.split('-').map(Number)
    return Date.UTC(y, m - 1, d)
  }
  return Math.round((utc(to) - utc(from)) / 86_400_000)
}

const amountFormat = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

/**
 * Máscara de dinheiro "de caixa registradora": só os dígitos contam e entram pela direita, sempre com
 * centavos e ponto de milhar (1 → 0,01; 1234 → 12,34; 123456 → 1.234,56). Zerado volta a ficar vazio.
 */
export function maskAmount(value: string) {
  const digits = value.replace(/\D/g, '').replace(/^0+/, '').slice(0, 11)
  return digits ? amountFormat.format(Number(digits) / 100) : ''
}

/** Campo de número inteiro (dia, parcelas, meses): só dígitos. */
export const onlyDigits = (value: string) => value.replace(/\D/g, '')
