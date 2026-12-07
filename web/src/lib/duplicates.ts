import type { CardPurchase, Entry, EntryKind } from '@/models/month'

/**
 * Possíveis lançamentos repetidos no mês. A ideia é pegar o caso "lancei de novo como compra no cartão e
 * esqueci de apagar o avulso": compara o que está sendo lançado com os lançamentos e com as compras das faturas.
 */

/** Algo que já existe no mês: um lançamento, uma fatura de cartão (pelo nome do cartão e o total) ou uma compra dentro de uma fatura. */
export interface MonthItem {
  key: string
  entry: Entry
  /** Preenchido quando o item é uma compra da fatura `entry`. */
  purchase?: CardPurchase
  /** A própria fatura do cartão (com o total, detalhado ou não). */
  bill?: boolean
  kind: EntryKind
  description: string
  amount: number
  /** Onde está: nome do grupo ou "Fatura Nubank". */
  where: string
}

/** name: mesmo nome · similar: um nome contém o outro · amount: só o valor é igual. */
export type MatchReason = 'name' | 'similar' | 'amount'

export interface Match {
  item: MonthItem
  reason: MatchReason
}

/** Sem acento, maiúscula, pontuação e "parcela 3/10": "Netflix." e "netflix" viram a mesma coisa. */
export function normalizeName(text: string) {
  return text
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/parcela\s*\d+\s*\/+\s*\d+/g, ' ')
    .replace(/[^a-z0-9]+/g, ' ')
    .trim()
}

export function monthItems(entries: Entry[], groupName: (groupId: number) => string): MonthItem[] {
  return entries.flatMap((entry): MonthItem[] =>
    entry.cardId !== null
      ? [
          // A fatura em si: pega "lancei Samsung avulso e esqueci que a fatura do Samsung já tem o valor cheio".
          { key: `e${entry.id}`, entry, bill: true, kind: 'Expense', description: entry.description, amount: entry.amount, where: 'Fatura do cartão' },
          ...entry.purchases.map((purchase): MonthItem => ({
            key: `p${purchase.id}`,
            entry,
            purchase,
            kind: 'Expense',
            description: purchase.description,
            amount: purchase.amount,
            where: `Fatura ${entry.description}`,
          })),
        ]
      : [{ key: `e${entry.id}`, entry, kind: entry.kind, description: entry.description, amount: entry.amount, where: groupName(entry.groupId) }],
  )
}

function nameReason(a: string, b: string): MatchReason | null {
  if (!a || !b) return null
  if (a === b) return 'name'
  const [short, long] = a.length <= b.length ? [a, b] : [b, a]
  if (short.length < 4) return null
  // Um nome inteiro dentro do outro, como palavra(s): "netflix" em "netflix familia".
  return ` ${long} `.includes(` ${short} `) ? 'similar' : null
}

const order: Record<MatchReason, number> = { name: 0, similar: 1, amount: 2 }

/**
 * O que já existe no mês parecido com `candidate` (mesmo tipo: despesa com despesa, entrada com entrada).
 * `except`: chaves que não contam (o próprio lançamento em edição, a fatura onde a compra vai entrar).
 */
export function findSimilar(items: MonthItem[], candidate: { kind: EntryKind; description: string; amount: number | null }, except: string[] = []): Match[] {
  const name = normalizeName(candidate.description)
  const matches: Match[] = []
  for (const item of items) {
    if (except.includes(item.key) || item.kind !== candidate.kind) continue
    const reason = nameReason(name, normalizeName(item.description)) ?? (candidate.amount !== null && candidate.amount > 0 && item.amount === candidate.amount ? 'amount' : null)
    if (reason) matches.push({ item, reason })
  }
  return matches.sort((a, b) => order[a.reason] - order[b.reason])
}

/** Chave do par de nomes ("não é repetido" vale para o par, em qualquer mês): nomes normalizados, em ordem. */
export function pairKey(a: string, b: string) {
  return [normalizeName(a), normalizeName(b)].sort().join('|')
}

/** O outro lançamento que parece repetir este: onde está ("Netflix · Fatura Nubank") e a chave do par. */
export interface DuplicateOf {
  label: string
  key: string
}

/**
 * Lançamentos da lista que provavelmente se repetem no mês: mesmo nome, ou nome parecido com o mesmo valor
 * (só o valor igual não basta aqui, porque contas diferentes de R$ 100 são comuns). Pares marcados como
 * "não é repetido" (`dismissed`) ficam de fora. Devolve entryId → o outro.
 */
export function likelyDuplicates(items: MonthItem[], dismissed: ReadonlySet<string> = new Set()): Map<number, DuplicateOf> {
  const result = new Map<number, DuplicateOf>()
  for (const item of items) {
    if (item.purchase) continue
    // Uma fatura não conta como repetida das próprias compras.
    const other = findSimilar(items, item, [item.key]).find(
      (m) =>
        m.item.entry.id !== item.entry.id &&
        (m.reason === 'name' || (m.reason === 'similar' && m.item.amount === item.amount)) &&
        !dismissed.has(pairKey(item.description, m.item.description)),
    )
    if (other) result.set(item.entry.id, { label: `${other.item.description} · ${other.item.where}`, key: pairKey(item.description, other.item.description) })
  }
  return result
}

/** Até 3 itens: nome igual ou parecido primeiro; só o valor igual aparece quando não há nome parecido. */
export function visibleMatches(matches: Match[], creating: boolean) {
  const strong = matches.filter((m) => m.reason !== 'amount')
  if (strong.length > 0) return strong.slice(0, 3)
  return creating ? matches.slice(0, 2) : []
}
