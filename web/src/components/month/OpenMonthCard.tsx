import { useState } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import type { MonthActions } from '@/hooks/useMonth'
import { monthLabel, shiftMonth } from '@/lib/format'
import type { MonthView } from '@/models/month'

export function OpenMonthCard({ view, canEdit, actions }: { view: MonthView; canEdit: boolean; actions: MonthActions }) {
  const [copy, setCopy] = useState(view.previousOpened)
  const previous = shiftMonth(view.year, view.month, -1)

  if (!canEdit)
    return (
      <Card>
        <p className="text-sm text-slate-600">Este mês ainda não foi aberto.</p>
      </Card>
    )

  return (
    <Card title="Mês ainda não aberto">
      <p className="text-sm text-slate-600">Ao abrir, os fixos mensais e as parcelas do mês entram automaticamente.</p>
      {view.previousOpened && (
        <label className="mt-4 flex items-start gap-3 text-sm">
          <input type="checkbox" checked={copy} onChange={(e) => setCopy(e.target.checked)} className="mt-0.5 size-5 accent-brand-700" />
          <span>
            Copiar também os lançamentos avulsos de <strong>{monthLabel(previous.year, previous.month)}</strong>
            <span className="block text-slate-500">Vêm como pendentes, com os mesmos valores e vencimentos.</span>
          </span>
        </label>
      )}
      {actions.open.error && (
        <div className="mt-4">
          <Alert>{actions.open.error.message}</Alert>
        </div>
      )}
      <Button className="mt-5 w-full sm:w-auto" loading={actions.open.isPending} onClick={() => actions.open.mutate(copy)}>
        Abrir {monthLabel(view.year, view.month)}
      </Button>
    </Card>
  )
}
