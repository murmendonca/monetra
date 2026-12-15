import { useState } from 'react'
import { EndForm } from '@/components/templates/EndForm'
import { InstallmentForm } from '@/components/templates/InstallmentForm'
import { RecurrenceForm } from '@/components/templates/RecurrenceForm'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Dialog } from '@/components/ui/Dialog'
import { PlusIcon } from '@/components/ui/icons'
import { useGroups } from '@/hooks/useMonth'
import { useCategories } from '@/hooks/useCategories'
import { useInstallmentPlans, useRecurrences, useTemplateActions } from '@/hooks/useTemplates'
import { useWorkspace } from '@/hooks/useWorkspace'
import { formatCurrency, monthLabel } from '@/lib/format'
import type { InstallmentPlan, Recurrence } from '@/models/templates'

type DialogState =
  | { kind: 'recurrence'; item?: Recurrence }
  | { kind: 'plan'; item?: InstallmentPlan }
  | { kind: 'end-recurrence'; item: Recurrence }
  | { kind: 'end-plan'; item: InstallmentPlan }
  | null

const dialogTitles = {
  recurrence: (editing: boolean) => (editing ? 'Editar fixo mensal' : 'Novo fixo mensal'),
  plan: (editing: boolean) => (editing ? 'Editar parcelamento' : 'Novo parcelamento'),
  'end-recurrence': () => 'Encerrar fixo mensal',
  'end-plan': () => 'Encerrar parcelamento',
}

const FORM_ID = 'commitment-form'

/** Lista completa de fixos mensais e parcelamentos, com criar, editar e encerrar. Abre numa gaveta a partir do Início. */
export function CommitmentsPanel() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: groups = [] } = useGroups(active.id)
  const { data: categories = [] } = useCategories(active.id)
  const recurrences = useRecurrences(active.id)
  const plans = useInstallmentPlans(active.id)
  const actions = useTemplateActions(active.id)
  const [dialog, setDialog] = useState<DialogState>(null)
  const close = () => setDialog(null)
  const done = { onSuccess: close }

  const mutation =
    dialog?.kind === 'recurrence'
      ? dialog.item
        ? actions.updateRecurrence
        : actions.createRecurrence
      : dialog?.kind === 'plan'
        ? dialog.item
          ? actions.updatePlan
          : actions.createPlan
        : dialog?.kind === 'end-recurrence'
          ? actions.endRecurrence
          : actions.endPlan

  function openDialog(state: DialogState) {
    Object.values(actions).forEach((a) => a.reset())
    setDialog(state)
  }

  // Botões no rodapé fixo do modal: sempre à vista, sem rolar o formulário até o fim.
  const editing = dialog?.kind === 'recurrence' || dialog?.kind === 'plan' ? dialog.item : undefined
  const onEnd =
    dialog?.kind === 'recurrence' && dialog.item?.active
      ? () => openDialog({ kind: 'end-recurrence', item: dialog.item! })
      : dialog?.kind === 'plan' && dialog.item && !dialog.item.finished && !dialog.item.endedEarly
        ? () => openDialog({ kind: 'end-plan', item: dialog.item! })
        : undefined
  const footer = (dialog?.kind === 'recurrence' || dialog?.kind === 'plan') && (
    <>
      {onEnd && (
        <Button type="button" variant="danger-ghost" onClick={onEnd}>
          Encerrar
        </Button>
      )}
      <Button type="submit" form={FORM_ID} loading={mutation.isPending} className="flex-1">
        {editing ? 'Salvar alterações' : dialog.kind === 'recurrence' ? 'Criar fixo mensal' : 'Criar parcelamento'}
      </Button>
    </>
  )

  const activeRecurrences = recurrences.data?.filter((r) => r.active) ?? []
  const endedRecurrences = recurrences.data?.filter((r) => !r.active) ?? []
  const runningPlans = plans.data?.filter((p) => !p.finished && !p.endedEarly) ?? []
  const finishedPlans = plans.data?.filter((p) => p.finished || p.endedEarly) ?? []
  const monthlyFixed = activeRecurrences.filter((r) => r.kind === 'Expense').reduce((s, r) => s + r.amount, 0)
  const remainingDebt = runningPlans.filter((p) => p.kind === 'Expense').reduce((s, p) => s + p.remainingAmount, 0)

  return (
    <div className="space-y-5">
      <p className="text-sm text-slate-600">Entram sozinhos em cada mês que você abrir. Para mudar só um mês, edite o lançamento dentro dele.</p>

      <Card
        title="Fixos mensais"
        actions={
          canEdit && (
            <Button variant="soft" onClick={() => openDialog({ kind: 'recurrence' })}>
              <PlusIcon className="size-4" /> Novo
            </Button>
          )
        }
      >
        <p className="-mt-2 mb-2 text-sm text-slate-600">
          <strong className="tabular-nums">{formatCurrency(monthlyFixed)}</strong> em despesas fixas por mês
        </p>
        {recurrences.error && <Alert>{recurrences.error.message}</Alert>}
        {recurrences.data?.length === 0 && <p className="text-sm text-slate-500">Nenhum fixo cadastrado. Ex.: aluguel, escola, internet, salário.</p>}
        <ul className="divide-y divide-slate-100">
          {[...activeRecurrences, ...endedRecurrences].map((r) => (
            <li key={r.id} className={`flex items-center gap-3 py-3 ${r.active ? '' : 'opacity-60'}`}>
              <button className="min-w-0 flex-1 text-left disabled:cursor-default" disabled={!canEdit} onClick={() => openDialog({ kind: 'recurrence', item: r })}>
                <span className="line-clamp-2 font-medium leading-snug">{r.description}</span>
                <span className="line-clamp-2 text-xs text-slate-500">
                  {r.groupName}
                  {r.dueDay && ` · vence dia ${r.dueDay}`} · desde {monthLabel(r.startYear, r.startMonth)}
                  {r.endYear && r.endMonth && ` · até ${monthLabel(r.endYear, r.endMonth)}`}
                </span>
              </button>
              <span className="shrink-0 font-semibold tabular-nums">{formatCurrency(r.amount)}</span>
            </li>
          ))}
        </ul>
      </Card>

      <Card
        title="Parcelamentos"
        actions={
          canEdit && (
            <Button variant="soft" onClick={() => openDialog({ kind: 'plan' })}>
              <PlusIcon className="size-4" /> Novo
            </Button>
          )
        }
      >
        <p className="-mt-2 mb-2 text-sm text-slate-600">
          <strong className="tabular-nums">{formatCurrency(remainingDebt)}</strong> ainda a pagar
        </p>
        {plans.error && <Alert>{plans.error.message}</Alert>}
        {plans.data?.length === 0 && <p className="text-sm text-slate-500">Nenhum parcelamento. Ex.: compras parceladas, empréstimos, impostos.</p>}
        <ul className="divide-y divide-slate-100">
          {[...runningPlans, ...finishedPlans].map((p) => {
            const lastNumber = p.paidInstallments + p.remainingInstallments
            const percent = lastNumber > 0 ? Math.round((p.paidInstallments / lastNumber) * 100) : 100
            return (
              <li key={p.id} className={`py-3 ${p.finished || p.endedEarly ? 'opacity-60' : ''}`}>
                <div className="flex items-center gap-3">
                  <button className="min-w-0 flex-1 text-left disabled:cursor-default" disabled={!canEdit} onClick={() => openDialog({ kind: 'plan', item: p })}>
                    <span className="line-clamp-2 font-medium leading-snug">{p.description}</span>
                    <span className="line-clamp-2 text-xs text-slate-500">
                      {p.cardName ? `cartão ${p.cardName}` : p.groupName} ·{' '}
                      {p.installmentAmounts ? `${p.totalInstallments} parcelas de valores diferentes` : `${p.totalInstallments}× ${formatCurrency(p.installmentAmount)}`} · até{' '}
                      {monthLabel(p.lastYear, p.lastMonth)}
                      {p.endedEarly && ' · encerrado antes'}
                    </span>
                  </button>
                  <div className="shrink-0 text-right">
                    <span className="block font-semibold tabular-nums">
                      {p.paidInstallments}/{p.totalInstallments}
                    </span>
                    <span className="block text-xs text-slate-500 tabular-nums">faltam {formatCurrency(p.remainingAmount)}</span>
                  </div>
                </div>
                <div
                  className="mt-2 h-1.5 overflow-hidden rounded-full bg-slate-100"
                  role="progressbar"
                  aria-valuenow={percent}
                  aria-valuemin={0}
                  aria-valuemax={100}
                  aria-label={`${p.description}: ${percent}% pago`}
                >
                  <div className="h-full rounded-full bg-brand-600" style={{ width: `${percent}%` }} />
                </div>
              </li>
            )
          })}
        </ul>
      </Card>

      <Dialog open={dialog !== null} title={dialog ? dialogTitles[dialog.kind]('item' in dialog && !!dialog.item) : ''} onClose={close} footer={footer}>
        {dialog?.kind === 'recurrence' && (
          <RecurrenceForm
            groups={groups}
            categories={categories}
            recurrence={dialog.item}
            formId={FORM_ID}
            error={mutation.error?.message}
            onSubmit={(v) => (dialog.item ? actions.updateRecurrence.mutate({ id: dialog.item.id, data: v }, done) : actions.createRecurrence.mutate(v, done))}
          />
        )}
        {dialog?.kind === 'plan' && (
          <InstallmentForm
            groups={groups}
            categories={categories}
            plan={dialog.item}
            formId={FORM_ID}
            error={mutation.error?.message}
            onSubmit={(v) => (dialog.item ? actions.updatePlan.mutate({ id: dialog.item.id, data: v }, done) : actions.createPlan.mutate(v, done))}
          />
        )}
        {dialog?.kind === 'end-recurrence' && (
          <EndForm
            description={dialog.item.description}
            explanation="deixa de ser lançado depois do mês escolhido. Lançamentos não pagos dos meses seguintes já abertos são removidos."
            submitting={mutation.isPending}
            error={mutation.error?.message}
            onSubmit={(year, month) => actions.endRecurrence.mutate({ id: dialog.item.id, year, month }, done)}
          />
        )}
        {dialog?.kind === 'end-plan' && (
          <EndForm
            description={dialog.item.description}
            explanation="use para quitação antecipada. Parcelas não pagas dos meses seguintes já abertos são removidas."
            submitting={mutation.isPending}
            error={mutation.error?.message}
            onSubmit={(year, month) => actions.endPlan.mutate({ id: dialog.item.id, year, month }, done)}
          />
        )}
      </Dialog>
    </div>
  )
}
