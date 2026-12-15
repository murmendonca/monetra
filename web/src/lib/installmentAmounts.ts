import { formatAmountInput, parseCurrency } from './format'

/**
 * Ajusta a lista ao total de parcelas: as novas repetem o valor da última (ou o padrão, se a lista estiver vazia);
 * as que sobram saem.
 */
export function resizeAmounts(values: string[], total: number, fallback: string): string[] {
  if (total < 1) return []
  return Array.from({ length: total }, (_, i) => values[i] ?? values[values.length - 1] ?? fallback)
}

/** Converte a lista digitada em números; nulo se alguma parcela estiver vazia ou inválida. */
export function parseAmounts(values: string[]): number[] | null {
  const parsed = values.map(parseCurrency)
  return parsed.every((v): v is number => v !== null && v > 0) ? parsed : null
}

/** Lista que vem do servidor (números) para os campos do formulário. */
export function amountsToInputs(amounts: number[] | null | undefined): string[] {
  return amounts?.map(formatAmountInput) ?? []
}
