import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { CategorySelect } from '@/components/ui/CategorySelect'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { currentMonth, formatAmountInput, formatCurrency, maskAmount, onlyDigits, parseCurrency } from '@/lib/format'
import { fromMonthInput, toMonthInput } from '@/lib/monthInput'
import type { Category, Group } from '@/models/month'
import type { InstallmentPlan } from '@/models/templates'
import { InstallmentAmountsField } from './InstallmentAmountsField'
import { amountsToInputs, parseAmounts, resizeAmounts } from '@/lib/installmentAmounts'

export interface InstallmentFormValues {
  groupId: number
  description: string
  installmentAmount: number
  /** Valores diferentes por parcela (um por parcela, da 1 até o total); vazio = voltar a um valor só. */
  installmentAmounts?: number[]
  totalInstallments: number
  firstInstallmentNumber: number
  firstYear: number
  firstMonth: number
  dueDay: number | null
  notes: string | null
  categoryId: number | null
  applyToPendingEntries: boolean
}

interface Props {
  groups: Group[]
  categories: Category[]
  plan?: InstallmentPlan
  /** id do <form>: os botões ficam no rodapé fixo do modal. */
  formId: string
  error?: string
  onSubmit: (values: InstallmentFormValues) => void
}

export function InstallmentForm({ groups, categories, plan, formId, error, onSubmit }: Props) {
  const now = currentMonth()
  const activeGroups = groups.filter((g) => g.active || g.id === plan?.groupId)
  const [groupId, setGroupId] = useState(
    plan?.groupId ??
      activeGroups.find((g) => g.kind === 'Expense' && ['Lançamentos variáveis', 'Demais Despesas'].includes(g.name))?.id ??
      activeGroups.find((g) => g.kind === 'Expense')?.id ??
      0,
  )
  const [description, setDescription] = useState(plan?.description ?? '')
  const [amount, setAmount] = useState(plan ? formatAmountInput(plan.installmentAmount) : '')
  const [total, setTotal] = useState(plan?.totalInstallments.toString() ?? '')
  const [firstNumber, setFirstNumber] = useState(plan?.firstInstallmentNumber.toString() ?? '1')
  const [first, setFirst] = useState(toMonthInput(plan?.firstYear ?? now.year, plan?.firstMonth ?? now.month))
  const [dueDay, setDueDay] = useState(plan?.dueDay?.toString() ?? '')
  const [notes, setNotes] = useState(plan?.notes ?? '')
  const [categoryId, setCategoryId] = useState<number | null>(plan?.categoryId ?? null)
  const [applyToPending, setApplyToPending] = useState(true)
  const [variable, setVariable] = useState(!!plan?.installmentAmounts)
  const [amountValues, setAmountValues] = useState(amountsToInputs(plan?.installmentAmounts))
  const [localError, setLocalError] = useState<string | null>(null)

  const parsedAmount = parseCurrency(amount)
  const totalNumber = Number(total)
  const firstNumberValue = plan?.firstInstallmentNumber ?? Math.max(1, Number(firstNumber) || 1)
  const firstMonthValue = fromMonthInput(first)
  const shownValues = resizeAmounts(amountValues, totalNumber > 0 && totalNumber <= 480 ? totalNumber : 0, amount)
  // Parcelas antes da primeira cadastrada não aparecem; levam o valor da primeira, só para a lista ficar completa.
  const fullValues = shownValues.map((v, i) => (i < firstNumberValue - 1 ? (shownValues[firstNumberValue - 1] ?? v) : v))
  const variableAmounts = variable ? parseAmounts(fullValues) : null
  const preview = !variable && parsedAmount !== null && totalNumber > 0 ? formatCurrency(parsedAmount * totalNumber) : null

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const firstMonth = fromMonthInput(first)
    if (!Number.isInteger(totalNumber) || totalNumber < 1 || totalNumber > 480) return setLocalError('Informe o total de parcelas, de 1 a 480.')
    if (variable && !variableAmounts) return setLocalError('Informe o valor de cada parcela, por exemplo 1.234,56.')
    const installmentAmount = variableAmounts ? variableAmounts[firstNumberValue - 1] : parsedAmount
    if (installmentAmount === null || installmentAmount === undefined) return setLocalError('Informe um valor válido, por exemplo 1.234,56.')
    if (plan && totalNumber < plan.firstInstallmentNumber)
      return setLocalError(`O parcelamento começa na parcela ${plan.firstInstallmentNumber}: o total não pode ser menor que isso.`)
    if (!firstMonth) return setLocalError('Informe o mês da primeira parcela.')
    setLocalError(null)
    onSubmit({
      groupId,
      description: description.trim(),
      installmentAmount,
      installmentAmounts: variableAmounts ?? (plan?.installmentAmounts ? [] : undefined),
      totalInstallments: totalNumber,
      firstInstallmentNumber: Number(firstNumber) || 1,
      firstYear: firstMonth.year,
      firstMonth: firstMonth.month,
      dueDay: dueDay ? Number(dueDay) : null,
      notes: notes.trim() || null,
      categoryId,
      applyToPendingEntries: applyToPending,
    })
  }

  return (
    <form id={formId} onSubmit={handleSubmit} className="space-y-4">
      {(localError || error) && <Alert>{localError ?? error}</Alert>}
      <SelectField label="Grupo" value={groupId} onChange={(e) => setGroupId(Number(e.target.value))}>
        {activeGroups.map((g) => (
          <option key={g.id} value={g.id}>
            {g.name} {g.kind === 'Income' ? '(entrada)' : ''}
          </option>
        ))}
      </SelectField>
      <CategorySelect categories={categories} value={categoryId} onChange={setCategoryId} />
      <TextField label="Descrição" required maxLength={120} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Ex.: Geladeira" />
      <div className="grid grid-cols-2 gap-3">
        {variable ? (
          <p className="self-end pb-2.5 text-sm text-slate-500">Valores na lista abaixo.</p>
        ) : (
          <TextField label="Valor da parcela (R$)" required inputMode="numeric" value={amount} onChange={(e) => setAmount(maskAmount(e.target.value))} placeholder="0,00" />
        )}
        <TextField
          label="Vence dia"
          type="text"
          inputMode="numeric"
          pattern="[0-9]*"
          value={dueDay}
          onChange={(e) => setDueDay(onlyDigits(e.target.value))}
          placeholder="opcional"
        />
      </div>
      {!plan && (
        <>
          <div className="grid grid-cols-2 gap-3">
            <TextField label="Total de parcelas" type="text" inputMode="numeric" pattern="[0-9]*" required value={total} onChange={(e) => setTotal(onlyDigits(e.target.value))} />
            <TextField
              label="Parcela atual"
              type="text"
              inputMode="numeric"
              pattern="[0-9]*"
              required
              value={firstNumber}
              onChange={(e) => setFirstNumber(onlyDigits(e.target.value))}
              hint="Já em andamento? Ex.: 3"
            />
          </div>
          <TextField label="Mês da parcela atual" type="month" required value={first} onChange={(e) => setFirst(e.target.value)} />
          {preview && (
            <p className="text-sm text-slate-600">
              Total do parcelamento: <strong>{preview}</strong>
            </p>
          )}
        </>
      )}
      {plan && (
        <TextField
          label="Total de parcelas"
          type="text"
          inputMode="numeric"
          pattern="[0-9]*"
          required
          value={total}
          onChange={(e) => setTotal(onlyDigits(e.target.value))}
          hint={
            totalNumber > plan.totalInstallments
              ? `Entram as parcelas ${plan.totalInstallments + 1} a ${totalNumber} nos meses seguintes.`
              : totalNumber > 0 && totalNumber < plan.totalInstallments
                ? `As parcelas depois da ${totalNumber} saem dos meses em aberto. Não dá para ficar abaixo de uma já paga.`
                : 'Aumentar lança as parcelas que faltam; diminuir tira as do fim.'
          }
        />
      )}
      {totalNumber >= 2 && totalNumber <= 480 && firstMonthValue && (
        <InstallmentAmountsField
          enabled={variable}
          onToggle={(on) => {
            setVariable(on)
            if (on) setAmountValues(resizeAmounts(amountValues.length ? amountValues : [amount], totalNumber, amount))
            else if (variableAmounts) setAmount(formatAmountInput(variableAmounts[firstNumberValue - 1]))
          }}
          values={shownValues}
          onChange={setAmountValues}
          firstNumber={firstNumberValue}
          firstYear={plan?.firstYear ?? firstMonthValue.year}
          firstMonth={plan?.firstMonth ?? firstMonthValue.month}
        />
      )}
      <TextField label="Observação" maxLength={500} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="opcional" />
      {plan && (
        <label className="flex items-start gap-3 text-sm">
          <input type="checkbox" checked={applyToPending} onChange={(e) => setApplyToPending(e.target.checked)} className="mt-0.5 size-5 accent-brand-700" />
          <span>
            Atualizar também as parcelas pendentes
            <span className="block text-slate-500">Meses abertos a partir do atual. As já pagas não mudam.</span>
          </span>
        </label>
      )}
    </form>
  )
}
