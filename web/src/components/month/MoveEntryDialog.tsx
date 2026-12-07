import { useState } from 'react'
import { Alert } from '@/components/ui/Alert'
import { CardIcon } from '@/components/ui/icons'
import { GroupDot } from '@/components/ui/GroupDot'
import { formatCurrency } from '@/lib/format'
import type { Entry, Group } from '@/models/month'

export type MoveTarget = { type: 'group'; groupId: number; scope: 'this' | 'following' } | { type: 'bill'; billId: number }

interface Props {
  entry: Entry
  groups: Group[]
  /** Faturas de cartão do mês. */
  bills: Entry[]
  busy: boolean
  error?: string
  onMove: (target: MoveTarget) => void
}

/**
 * "Mudar de grupo": troca o lançamento de grupo, ou leva uma despesa avulsa para a fatura de um cartão
 * (vira compra na fatura e sai do grupo). Para fixo/parcela, pergunta se vale também para os próximos meses.
 */
export function MoveEntryDialog({ entry, groups, bills, busy, error, onMove }: Props) {
  const series = entry.recurrenceId ? 'fixo' : entry.installmentPlanId ? 'parcelamento' : null
  const [scope, setScope] = useState<'this' | 'following'>('this')
  const targets = groups.filter((g) => g.active && g.kind === entry.kind && g.id !== entry.groupId)
  const canGoToBill = entry.kind === 'Expense' && series === null
  const paid = entry.status === 'Paid'

  const optionClass =
    'flex min-h-12 w-full items-center gap-3 rounded-lg bg-white px-3 text-left text-sm font-medium text-slate-800 ring-1 ring-slate-200 transition-colors hover:bg-slate-50 hover:ring-slate-300 disabled:cursor-not-allowed disabled:opacity-60'

  return (
    <div className="space-y-4">
      <p className="text-sm text-slate-600">
        <strong className="text-slate-900">{entry.description}</strong> · {formatCurrency(entry.amount)}
      </p>
      {error && <Alert>{error}</Alert>}

      {series && (
        <div className="space-y-1.5">
          <p className="text-sm font-medium text-slate-700">Este lançamento é um {series}. Mudar o grupo em:</p>
          <div role="radiogroup" aria-label="Mudar o grupo em" className="grid grid-cols-2 gap-2">
            {(
              [
                ['this', 'Só este mês'],
                ['following', 'Este e os próximos'],
              ] as const
            ).map(([key, text]) => (
              <button
                key={key}
                type="button"
                role="radio"
                aria-checked={scope === key}
                onClick={() => setScope(key)}
                className={`min-h-11 rounded-lg px-2 text-sm font-semibold ${
                  scope === key ? 'bg-brand-50 text-brand-800 ring-2 ring-brand-600' : 'bg-white text-slate-800 shadow-sm ring-1 ring-slate-300 hover:bg-slate-50'
                }`}
              >
                {text}
              </button>
            ))}
          </div>
        </div>
      )}

      <div className="space-y-2">
        <h3 className="text-sm font-semibold text-slate-700">Para o grupo</h3>
        {targets.length === 0 ? (
          <p className="text-sm text-slate-500">Não há outro grupo de {entry.kind === 'Income' ? 'entrada' : 'despesa'} ativo.</p>
        ) : (
          <ul className="space-y-1.5">
            {targets.map((g) => (
              <li key={g.id}>
                <button type="button" disabled={busy} onClick={() => onMove({ type: 'group', groupId: g.id, scope })} className={optionClass}>
                  <GroupDot groupId={g.id} />
                  {g.name}
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {canGoToBill && bills.length > 0 && (
        <div className="space-y-2">
          <h3 className="text-sm font-semibold text-slate-700">Para a fatura do cartão</h3>
          <p className="text-xs text-slate-500">Vira uma compra dentro da fatura e sai do grupo. Use quando a despesa foi paga no cartão.</p>
          {paid && <p className="text-xs font-medium text-amber-800">Já está marcado como pago: desmarque antes de levar para a fatura.</p>}
          <ul className="space-y-1.5">
            {bills.map((b) => (
              <li key={b.id}>
                <button type="button" disabled={busy || paid} onClick={() => onMove({ type: 'bill', billId: b.id })} className={optionClass}>
                  <CardIcon className="size-4 text-violet-600" />
                  Fatura {b.description}
                </button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  )
}
