import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { CloseIcon } from '@/components/ui/icons'
import { DuplicateWarning, type DuplicateAction } from '@/components/month/DuplicateWarning'
import { findSimilar, visibleMatches, type Match, type MonthItem } from '@/lib/duplicates'
import type { MonthActions } from '@/hooks/useMonth'
import { formatAmountInput, formatCurrency, formatDate, maskAmount, onlyDigits, parseCurrency } from '@/lib/format'
import type { Category, Entry } from '@/models/month'
import { CategorySelect } from '@/components/ui/CategorySelect'

interface Props {
  bill: Entry
  categories: Category[]
  readOnly: boolean
  actions: MonthActions
  onDelete: () => void
  /** Lançamentos e compras do mês, para avisar quando a compra parece já estar lançada. */
  monthItems?: MonthItem[]
  onOpenExisting?: (entry: Entry) => void
}

/** Fatura do cartão: total informado manualmente ou detalhado por compras. */
export function BillDetail({ bill, categories, readOnly, actions, onDelete, monthItems, onOpenExisting }: Props) {
  const categoryName = new Map(categories.map((c) => [c.id, c.name]))
  const detailed = bill.purchases.length > 0
  const purchasesTotal = bill.purchases.reduce((sum, p) => sum + p.amount, 0)
  // Quanto da fatura foi para cada categoria (só compras detalhadas; "Sem categoria" por último).
  const byCategory = [...bill.purchases.reduce((map, p) => map.set(p.categoryId, (map.get(p.categoryId) ?? 0) + p.amount), new Map<number | null, number>())]
    .map(([id, total]) => ({ id, name: id !== null ? (categoryName.get(id) ?? 'Sem categoria') : 'Sem categoria', total }))
    .sort((a, b) => Number(a.id === null) - Number(b.id === null) || b.total - a.total)

  return (
    <div className="space-y-5">
      <div className="rounded-lg bg-slate-50 p-3">
        <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Total da fatura</p>
        <p className="text-2xl font-bold tabular-nums">{formatCurrency(bill.amount)}</p>
        {detailed && bill.declaredAmount !== null && (
          <>
            {/* Quanto da fatura informada já está explicado por compras. */}
            <div
              className="mt-2 h-1.5 overflow-hidden rounded-full bg-slate-200"
              role="img"
              aria-label={`${formatCurrency(purchasesTotal)} detalhado de ${formatCurrency(bill.declaredAmount)}`}
            >
              <div
                className={`h-full ${bill.undetailedAmount ? 'bg-brand-600' : 'bg-emerald-500'}`}
                style={{ width: `${bill.declaredAmount > 0 ? Math.min(100, (purchasesTotal / bill.declaredAmount) * 100) : 100}%` }}
              />
            </div>
            <p className="mt-1.5 flex flex-wrap justify-between gap-x-3 text-sm text-slate-600">
              <span>
                {formatCurrency(purchasesTotal)} detalhado de {formatCurrency(bill.declaredAmount)}
              </span>
              {bill.undetailedAmount ? (
                <span className="font-semibold text-amber-800">faltam {formatCurrency(bill.undetailedAmount)}</span>
              ) : (
                <span className="font-semibold text-emerald-700">tudo detalhado</span>
              )}
            </p>
          </>
        )}
      </div>

      {!detailed && !readOnly && <ManualTotal bill={bill} actions={actions} />}

      {byCategory.length > 1 || (byCategory.length === 1 && byCategory[0].id !== null) ? (
        <section>
          <h3 className="mb-2 text-sm font-semibold text-slate-700">Por categoria</h3>
          <ul className="space-y-2">
            {byCategory.map((c) => (
              <li key={c.id ?? 'none'}>
                <div className="flex items-baseline justify-between gap-3 text-sm">
                  <span className={`truncate ${c.id === null ? 'text-slate-500' : 'font-medium text-slate-800'}`}>{c.name}</span>
                  <span className="shrink-0 font-semibold tabular-nums">{formatCurrency(c.total)}</span>
                </div>
                <div className="mt-1 h-1.5 rounded-full bg-slate-100">
                  <div
                    className={`h-full rounded-full ${c.id === null ? 'bg-slate-300' : 'bg-teal-500'}`}
                    style={{ width: `${purchasesTotal > 0 ? (c.total / purchasesTotal) * 100 : 0}%` }}
                  />
                </div>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <section>
        <h3 className="mb-2 text-sm font-semibold text-slate-700">Compras {detailed && `(${bill.purchases.length})`}</h3>
        {!detailed && <p className="text-sm text-slate-500">Nenhuma compra detalhada. Adicione compras para o total ser a soma delas.</p>}
        <ul className="divide-y divide-slate-100">
          {bill.purchases.map((p) => (
            <li key={p.id} id={`purchase-${p.id}`} className="flex items-center gap-3 py-2">
              <div className="min-w-0 flex-1">
                <p className="flex min-w-0 items-center gap-1.5 text-sm font-medium">
                  <span className="truncate">{p.description}</span>
                  {p.installmentNumber && p.installmentTotal && (
                    <span className="shrink-0 rounded bg-indigo-50 px-1.5 text-[11px] font-semibold text-indigo-700 tabular-nums">
                      {p.installmentNumber}/{p.installmentTotal}
                    </span>
                  )}
                </p>
                {(p.purchaseDate || p.categoryId) && (
                  <p className="flex items-center gap-1.5 text-xs text-slate-500">
                    {p.categoryId && categoryName.has(p.categoryId) && (
                      <span className="rounded bg-teal-50 px-1.5 font-semibold text-teal-800">{categoryName.get(p.categoryId)}</span>
                    )}
                    {p.purchaseDate && formatDate(p.purchaseDate)}
                  </p>
                )}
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

      {!readOnly && <AddPurchaseForm bill={bill} categories={categories} actions={actions} monthItems={monthItems} onOpenExisting={onOpenExisting} />}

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
      input: { groupId: bill.groupId, description: bill.description, amount, dueDay: bill.dueDay, notes: bill.notes, categoryId: bill.categoryId },
    })
  }

  return (
    <form onSubmit={handleSubmit} className="flex items-end gap-2">
      <TextField label="Total sem detalhar (R$)" inputMode="numeric" value={value} onChange={(e) => setValue(maskAmount(e.target.value))} placeholder="0,00" className="flex-1" />
      <Button type="submit" variant="secondary" loading={actions.updateEntry.isPending}>
        Salvar
      </Button>
      {(error || actions.updateEntry.error) && <Alert>{error ?? actions.updateEntry.error?.message}</Alert>}
    </form>
  )
}

interface AddPurchaseProps {
  bill: Entry
  categories: Category[]
  actions: MonthActions
  monthItems?: MonthItem[]
  onOpenExisting?: (entry: Entry) => void
}

function AddPurchaseForm({ bill, categories, actions, monthItems, onOpenExisting }: AddPurchaseProps) {
  const [categoryId, setCategoryId] = useState<number | null>(null)
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [date, setDate] = useState('')
  const [installments, setInstallments] = useState('1')
  const [error, setError] = useState<string | null>(null)
  const [ackKey, setAckKey] = useState('')
  const [duplicateMissing, setDuplicateMissing] = useState(false)
  const [replacing, setReplacing] = useState<MonthItem | null>(null)
  const parcels = Number(installments) || 1

  // Mesmo aviso do "Novo lançamento": a compra parece já estar no mês (avulsa ou em alguma fatura)?
  const matches: Match[] = monthItems ? findSimilar(monthItems, { kind: 'Expense', description, amount: parseCurrency(amount) }, [`e${bill.id}`]) : []
  const strongKey = visibleMatches(matches, true)
    .filter((m) => m.reason !== 'amount')
    .map((m) => m.item.key)
    .join(',')
  const needsDuplicateAnswer = strongKey !== '' && ackKey !== strongKey && replacing === null

  function handleDuplicate(action: DuplicateAction, match: Match) {
    if (action === 'replace') {
      setReplacing(match.item)
      setDuplicateMissing(false)
      setError(null)
    } else if (action === 'open' && match.item.entry.id !== bill.id) {
      onOpenExisting?.(match.item.entry)
    } else if (action === 'open') {
      // A compra parecida já está nesta fatura: na lista "Compras", logo acima.
      document.getElementById(`purchase-${match.item.purchase?.id}`)?.scrollIntoView({ block: 'center', behavior: 'smooth' })
    }
  }

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const parsed = parseCurrency(amount)
    if (parsed === null || parsed <= 0) return setError('Informe um valor maior que zero.')
    if (needsDuplicateAnswer) {
      setDuplicateMissing(true)
      return setError('Parece que esta compra já está lançada. Escolha uma opção no aviso abaixo da descrição.')
    }
    setError(null)
    actions.addPurchase.mutate(
      {
        entryId: bill.id,
        input: { description: description.trim(), amount: parsed, purchaseDate: date || null, installments: parcels, categoryId, replacesEntryId: replacing?.entry.id ?? null },
      },
      {
        onSuccess: () => {
          setDescription('')
          setAmount('')
          setDate('')
          setInstallments('1')
          setAckKey('')
          setDuplicateMissing(false)
          setReplacing(null)
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-3 rounded-lg border border-dashed border-slate-300 p-3">
      <h3 className="text-sm font-semibold text-slate-700">Adicionar compra</h3>
      {(error || actions.addPurchase.error) && <Alert>{error ?? actions.addPurchase.error?.message}</Alert>}
      <TextField label="Descrição" required maxLength={120} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Ex.: Mercado" />
      {replacing ? (
        <div className="flex items-start justify-between gap-3 rounded-xl bg-violet-50 p-3 text-sm text-violet-950 ring-1 ring-violet-200">
          <p>
            Ao adicionar, <strong>“{replacing.description}”</strong> ({replacing.where}, {formatCurrency(replacing.amount)}) sai do mês e entra esta compra na fatura.
          </p>
          <button type="button" onClick={() => setReplacing(null)} className="min-h-9 shrink-0 rounded-lg px-2 text-sm font-semibold text-violet-800 hover:bg-violet-100">
            Desfazer
          </button>
        </div>
      ) : (
        <DuplicateWarning
          matches={matches}
          creating
          card
          acknowledged={strongKey !== '' && ackKey === strongKey}
          missing={duplicateMissing && needsDuplicateAnswer}
          onAcknowledge={() => {
            setAckKey(strongKey)
            setDuplicateMissing(false)
            setError(null)
          }}
          onAction={handleDuplicate}
        />
      )}
      <div className="grid grid-cols-2 gap-3">
        <TextField
          label={parcels > 1 ? 'Valor da parcela (R$)' : 'Valor (R$)'}
          required
          inputMode="numeric"
          value={amount}
          onChange={(e) => setAmount(maskAmount(e.target.value))}
          placeholder="0,00"
        />
        <TextField label="Parcelas" type="text" inputMode="numeric" pattern="[0-9]*" value={installments} onChange={(e) => setInstallments(onlyDigits(e.target.value))} />
      </div>
      <TextField label="Data da compra" type="date" value={date} onChange={(e) => setDate(e.target.value)} hint="opcional" />
      <CategorySelect categories={categories} value={categoryId} onChange={setCategoryId} />
      {parcels > 1 && <p className="text-xs text-slate-500">As próximas parcelas entram nas faturas dos meses seguintes.</p>}
      <Button type="submit" variant="secondary" loading={actions.addPurchase.isPending} className="w-full">
        Adicionar compra
      </Button>
    </form>
  )
}
