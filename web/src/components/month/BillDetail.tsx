import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { CloseIcon } from '@/components/ui/icons'
import type { MonthActions } from '@/hooks/useMonth'
import { formatAmountInput, formatCurrency, formatDate, parseCurrency } from '@/lib/format'
import type { Entry } from '@/models/month'

interface Props {
  bill: Entry
  readOnly: boolean
  actions: MonthActions
  onDelete: () => void
}

/** Fatura do cartão: total informado manualmente ou detalhado por compras. */
export function BillDetail({ bill, readOnly, actions, onDelete }: Props) {
  const detailed = bill.purchases.length > 0

  return (
    <div className="space-y-5">
      <div className="rounded-lg bg-slate-50 p-3">
        <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Total da fatura</p>
        <p className="text-2xl font-bold tabular-nums">{formatCurrency(bill.amount)}</p>
        {detailed && bill.declaredAmount !== null && (
          <p className="text-sm text-slate-600">
            Informado: {formatCurrency(bill.declaredAmount)}
            {bill.undetailedAmount ? ` · faltam ${formatCurrency(bill.undetailedAmount)} detalhar` : ' · tudo detalhado'}
          </p>
        )}
      </div>

      {!detailed && !readOnly && <ManualTotal bill={bill} actions={actions} />}

      <section>
        <h3 className="mb-2 text-sm font-semibold text-slate-700">Compras {detailed && `(${bill.purchases.length})`}</h3>
        {!detailed && <p className="text-sm text-slate-500">Nenhuma compra detalhada. Adicione compras para o total ser a soma delas.</p>}
        <ul className="divide-y divide-slate-100">
          {bill.purchases.map((p) => (
            <li key={p.id} className="flex items-center gap-3 py-2">
              <div className="min-w-0 flex-1">
                <p className="flex items-center gap-1.5 text-sm font-medium">
                  <span className="truncate">{p.description}</span>
                  {p.installmentNumber && p.installmentTotal && (
                    <span className="shrink-0 rounded bg-indigo-50 px-1.5 text-[11px] font-semibold text-indigo-700 tabular-nums">
                      {p.installmentNumber}/{p.installmentTotal}
                    </span>
                  )}
                </p>
                {p.purchaseDate && <p className="text-xs text-slate-500">{formatDate(p.purchaseDate)}</p>}
              </div>
              <span className="shrink-0 text-sm font-semibold tabular-nums">{formatCurrency(p.amount)}</span>
              {!readOnly && (
                <button
                  onClick={() => actions.deletePurchase.mutate({ entryId: bill.id, purchaseId: p.id })}
                  disabled={actions.deletePurchase.isPending}
                  aria-label={`Remover ${p.description}`}
                  className="flex min-h-11 min-w-11 shrink-0 items-center justify-center rounded-lg text-slate-400 hover:bg-red-50 hover:text-red-700"
                >
                  <CloseIcon className="size-4" />
                </button>
              )}
            </li>
          ))}
        </ul>
        {actions.deletePurchase.error && <Alert>{actions.deletePurchase.error.message}</Alert>}
      </section>

      {!readOnly && <AddPurchaseForm bill={bill} actions={actions} />}

      {!readOnly && (
        <Button variant="ghost" loading={actions.deleteEntry.isPending} onClick={onDelete} className="w-full text-red-700 hover:bg-red-50">
          Excluir fatura deste mês
        </Button>
      )}
    </div>
  )
}

function ManualTotal({ bill, actions }: { bill: Entry; actions: MonthActions }) {
  const [value, setValue] = useState(bill.amount > 0 ? formatAmountInput(bill.amount) : '')
  const [error, setError] = useState<string | null>(null)

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const amount = parseCurrency(value)
    if (amount === null) return setError('Informe um valor válido, por exemplo 1.234,56.')
    setError(null)
    actions.updateEntry.mutate({
      entryId: bill.id,
      input: { groupId: bill.groupId, description: bill.description, amount, dueDay: bill.dueDay, notes: bill.notes },
    })
  }

  return (
    <form onSubmit={handleSubmit} className="flex items-end gap-2">
      <TextField label="Total sem detalhar (R$)" inputMode="decimal" value={value} onChange={(e) => setValue(e.target.value)} placeholder="0,00" className="flex-1" />
      <Button type="submit" variant="secondary" loading={actions.updateEntry.isPending}>
        Salvar
      </Button>
      {(error || actions.updateEntry.error) && <Alert>{error ?? actions.updateEntry.error?.message}</Alert>}
    </form>
  )
}

function AddPurchaseForm({ bill, actions }: { bill: Entry; actions: MonthActions }) {
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [date, setDate] = useState('')
  const [installments, setInstallments] = useState('1')
  const [error, setError] = useState<string | null>(null)
  const parcels = Number(installments) || 1

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const parsed = parseCurrency(amount)
    if (parsed === null || parsed <= 0) return setError('Informe um valor maior que zero.')
    setError(null)
    actions.addPurchase.mutate(
      { entryId: bill.id, input: { description: description.trim(), amount: parsed, purchaseDate: date || null, installments: parcels } },
      {
        onSuccess: () => {
          setDescription('')
          setAmount('')
          setDate('')
          setInstallments('1')
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-3 rounded-lg border border-dashed border-slate-300 p-3">
      <h3 className="text-sm font-semibold text-slate-700">Adicionar compra</h3>
      {(error || actions.addPurchase.error) && <Alert>{error ?? actions.addPurchase.error?.message}</Alert>}
      <TextField label="Descrição" required maxLength={120} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Ex.: Mercado" />
      <div className="grid grid-cols-2 gap-3">
        <TextField
          label={parcels > 1 ? 'Valor da parcela (R$)' : 'Valor (R$)'}
          required
          inputMode="decimal"
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
          placeholder="0,00"
        />
        <TextField label="Parcelas" type="number" min={1} max={480} inputMode="numeric" value={installments} onChange={(e) => setInstallments(e.target.value)} />
      </div>
      <TextField label="Data da compra" type="date" value={date} onChange={(e) => setDate(e.target.value)} hint="opcional" />
      {parcels > 1 && <p className="text-xs text-slate-500">As próximas parcelas entram nas faturas dos meses seguintes.</p>}
      <Button type="submit" variant="secondary" loading={actions.addPurchase.isPending} className="w-full">
        Adicionar compra
      </Button>
    </form>
  )
}
