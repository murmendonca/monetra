import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { CategorySelect } from '@/components/ui/CategorySelect'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { currentMonth, formatAmountInput, onlyAmount, onlyDigits, parseCurrency } from '@/lib/format'
import { fromMonthInput, toMonthInput } from '@/lib/monthInput'
import type { Category, Group } from '@/models/month'
import type { Recurrence, TemplateData } from '@/models/templates'

export interface RecurrenceFormValues extends TemplateData {
  startYear: number
  startMonth: number
  applyToPendingEntries: boolean
  /** Só na criação: quantos meses lançar (nulo = até encerrar). */
  months: number | null
}

interface Props {
  groups: Group[]
  categories: Category[]
  recurrence?: Recurrence
  submitting: boolean
  error?: string
  onEnd?: () => void
  onSubmit: (values: RecurrenceFormValues) => void
}

export function RecurrenceForm({ groups, categories, recurrence, submitting, error, onSubmit, onEnd }: Props) {
  const now = currentMonth()
  const activeGroups = groups.filter((g) => g.active || g.id === recurrence?.groupId)
  const [groupId, setGroupId] = useState(recurrence?.groupId ?? activeGroups.find((g) => g.kind === 'Expense')?.id ?? 0)
  const [description, setDescription] = useState(recurrence?.description ?? '')
  const [amount, setAmount] = useState(recurrence ? formatAmountInput(recurrence.amount) : '')
  const [dueDay, setDueDay] = useState(recurrence?.dueDay?.toString() ?? '')
  const [notes, setNotes] = useState(recurrence?.notes ?? '')
  const [categoryId, setCategoryId] = useState<number | null>(recurrence?.categoryId ?? null)
  const [start, setStart] = useState(toMonthInput(recurrence?.startYear ?? now.year, recurrence?.startMonth ?? now.month))
  const [applyToPending, setApplyToPending] = useState(true)
  const [months, setMonths] = useState('')
  const [localError, setLocalError] = useState<string | null>(null)

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const parsed = parseCurrency(amount)
    const startMonth = fromMonthInput(start)
    if (parsed === null) return setLocalError('Informe um valor válido, por exemplo 1.234,56.')
    if (!startMonth) return setLocalError('Informe o mês de início.')
    const monthCount = months.trim() ? Number(months) : null
    if (monthCount !== null && (!Number.isInteger(monthCount) || monthCount < 1 || monthCount > 480)) return setLocalError('Informe de 1 a 480 meses, ou deixe vazio.')
    setLocalError(null)
    onSubmit({
      groupId,
      description: description.trim(),
      amount: parsed,
      dueDay: dueDay ? Number(dueDay) : null,
      notes: notes.trim() || null,
      categoryId,
      startYear: startMonth.year,
      startMonth: startMonth.month,
      applyToPendingEntries: applyToPending,
      months: recurrence ? null : monthCount,
    })
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {(localError || error) && <Alert>{localError ?? error}</Alert>}
      <SelectField label="Grupo" value={groupId} onChange={(e) => setGroupId(Number(e.target.value))}>
        {activeGroups.map((g) => (
          <option key={g.id} value={g.id}>
            {g.name} {g.kind === 'Income' ? '(entrada)' : ''}
          </option>
        ))}
      </SelectField>
      <CategorySelect categories={categories} value={categoryId} onChange={setCategoryId} />
      <TextField label="Descrição" required maxLength={120} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Ex.: Aluguel" />
      <div className="grid grid-cols-2 gap-3">
        <TextField label="Valor mensal (R$)" required inputMode="decimal" value={amount} onChange={(e) => setAmount(onlyAmount(e.target.value))} placeholder="0,00" />
        <TextField label="Vence dia" type="text" inputMode="numeric" pattern="[0-9]*" value={dueDay} onChange={(e) => setDueDay(onlyDigits(e.target.value))} placeholder="opcional" />
      </div>
      {!recurrence && (
        <TextField
          label="A partir de"
          type="month"
          required
          value={start}
          onChange={(e) => setStart(e.target.value)}
          hint="Também entra nos meses já abertos a partir deste."
        />
      )}
      {!recurrence && (
        <TextField
          label="Repetir por quantos meses"
          type="text"
          inputMode="numeric"
          pattern="[0-9]*"
          value={months}
          onChange={(e) => setMonths(onlyDigits(e.target.value))}
          placeholder="sem fim"
          hint="Deixe vazio para repetir até você encerrar."
        />
      )}
      <TextField label="Observação" maxLength={500} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="opcional" />
      {recurrence && (
        <label className="flex items-start gap-3 text-sm">
          <input type="checkbox" checked={applyToPending} onChange={(e) => setApplyToPending(e.target.checked)} className="mt-0.5 size-5 accent-brand-700" />
          <span>
            Atualizar também os lançamentos pendentes
            <span className="block text-slate-500">Meses abertos a partir do atual. Os já pagos não mudam.</span>
          </span>
        </label>
      )}
      <Button type="submit" loading={submitting} className="w-full">
        {recurrence ? 'Salvar alterações' : 'Criar fixo mensal'}
      </Button>
      {onEnd && (
        <Button type="button" variant="danger-ghost" onClick={onEnd} className="w-full">
          Encerrar este fixo
        </Button>
      )}
    </form>
  )
}
