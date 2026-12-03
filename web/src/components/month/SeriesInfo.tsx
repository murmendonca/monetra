import { formatCurrency, monthLabel } from '@/lib/format'
import type { Entry } from '@/models/month'
import type { InstallmentPlan, Recurrence } from '@/models/templates'

interface Props {
  entry: Entry
  recurrences: Recurrence[] | undefined
  plans: InstallmentPlan[] | undefined
  readOnly: boolean
  onEndRecurrence: (recurrence: Recurrence) => void
  onEndPlan: (plan: InstallmentPlan) => void
}

/** Dentro da edição de um lançamento fixo ou parcelado: a série inteira, com o atalho para encerrá-la. */
export function SeriesInfo({ entry, recurrences, plans, readOnly, onEndRecurrence, onEndPlan }: Props) {
  const recurrence = entry.recurrenceId ? recurrences?.find((r) => r.id === entry.recurrenceId) : undefined
  const plan = entry.installmentPlanId ? plans?.find((p) => p.id === entry.installmentPlanId) : undefined

  if (recurrence) {
    const until = recurrence.endYear && recurrence.endMonth ? ` até ${monthLabel(recurrence.endYear, recurrence.endMonth).toLowerCase()}` : ''
    return (
      <div className="flex items-center gap-3 rounded-xl bg-sky-50 px-3.5 py-3">
        <div className="min-w-0 flex-1">
          <p className="text-sm font-semibold text-sky-950">Fixo mensal</p>
          <p className="text-xs text-sky-900">
            {formatCurrency(recurrence.amount)} por mês · desde {monthLabel(recurrence.startYear, recurrence.startMonth).toLowerCase()}
            {until}
          </p>
        </div>
        {!readOnly && recurrence.active && (
          <button
            type="button"
            onClick={() => onEndRecurrence(recurrence)}
            className="min-h-9 shrink-0 rounded-lg bg-white px-3 text-sm font-semibold text-sky-900 ring-1 ring-sky-200 hover:bg-sky-100"
          >
            Encerrar fixo
          </button>
        )}
      </div>
    )
  }

  if (plan) {
    const last = plan.paidInstallments + plan.remainingInstallments
    const percent = last > 0 ? Math.round((plan.paidInstallments / last) * 100) : 100
    const running = !plan.finished && !plan.endedEarly
    return (
      <div className="rounded-xl bg-indigo-50 px-3.5 py-3">
        <div className="flex items-center gap-3">
          <div className="min-w-0 flex-1">
            <p className="text-sm font-semibold text-indigo-950">
              Parcela {entry.installmentNumber ?? '—'} de {plan.totalInstallments}
            </p>
            <p className="text-xs text-indigo-900">
              {running ? `faltam ${formatCurrency(plan.remainingAmount)} · ` : ''}última em {monthLabel(plan.lastYear, plan.lastMonth).toLowerCase()}
              {plan.endedEarly && ' · encerrado antes'}
            </p>
          </div>
          {!readOnly && running && (
            <button
              type="button"
              onClick={() => onEndPlan(plan)}
              className="min-h-9 shrink-0 rounded-lg bg-white px-3 text-sm font-semibold text-indigo-900 ring-1 ring-indigo-200 hover:bg-indigo-100"
            >
              Quitar antes
            </button>
          )}
        </div>
        <div
          className="mt-2 h-1.5 overflow-hidden rounded-full bg-white"
          role="progressbar"
          aria-valuenow={percent}
          aria-valuemin={0}
          aria-valuemax={100}
          aria-label={`${plan.paidInstallments} de ${last} parcelas pagas`}
        >
          <div className="h-full rounded-full bg-indigo-500" style={{ width: `${percent}%` }} />
        </div>
      </div>
    )
  }

  return null
}
