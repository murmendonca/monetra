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

const shortMonthNames = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez']

/** "dez/25": rótulo curto para eixos de gráfico. */
export function shortMonthLabel(year: number, month: number) {
  return `${shortMonthNames[month - 1]}/${String(year).slice(2)}`
}

const compact = new Intl.NumberFormat('pt-BR', { notation: 'compact', maximumFractionDigits: 1 })

/** "25 mil": valores de eixo (o título do gráfico já diz que é em reais e o centavo só atrapalha). */
export function formatAxisAmount(value: number) {
  return `${value < 0 ? '-' : ''}${compact.format(Math.abs(value))}`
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

/** Campo de valor: só dígitos, vírgula e ponto (ex.: "1.234,56"). Letras e outros símbolos são descartados ao digitar. */
export const onlyAmount = (value: string) => value.replace(/[^\d.,]/g, '')

/** Campo de número inteiro (dia, parcelas, meses): só dígitos. */
export const onlyDigits = (value: string) => value.replace(/\D/g, '')
