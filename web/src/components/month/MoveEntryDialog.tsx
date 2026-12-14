import { Alert } from '@/components/ui/Alert'
import { CardIcon } from '@/components/ui/icons'
import { formatCurrency } from '@/lib/format'
import type { Entry, Group } from '@/models/month'

export type MoveTarget = { type: 'group'; groupId: number } | { type: 'bill'; billId: number }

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
 * (vira compra na fatura e sai do grupo). A troca de grupo vale também para os meses abertos seguintes.
 */
export function MoveEntryDialog({ entry, groups, bills, busy, error, onMove }: Props) {
  const series = entry.recurrenceId ? 'fixo' : entry.installmentPlanId ? 'parcelamento' : null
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

      <div className="space-y-2">
        <div>
          <h3 className="text-sm font-semibold text-slate-700">Para o grupo</h3>
          <p className="text-xs text-slate-500">
            {series ? `Vale para este mês e os próximos: o ${series} inteiro muda de grupo.` : 'Vale para este mês e para as cópias dele nos próximos meses.'}
          </p>
        </div>
        {targets.length === 0 ? (
          <p className="text-sm text-slate-500">Não há outro grupo de {entry.kind === 'Income' ? 'entrada' : 'despesa'} ativo.</p>
        ) : (
          <ul className="space-y-1.5">
            {targets.map((g) => (
              <li key={g.id}>
                <button type="button" disabled={busy} onClick={() => onMove({ type: 'group', groupId: g.id })} className={optionClass}>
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
