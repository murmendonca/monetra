import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { formatAmountInput, parseCurrency } from '@/lib/format'
import type { Entry, EntryInput, Group } from '@/models/month'

interface EntryFormProps {
  groups: Group[]
  entry?: Entry
  defaultGroupId?: number
  submitting: boolean
  error?: string
  onSubmit: (input: EntryInput, paid: boolean) => void
  onDelete?: () => void
  deleting?: boolean
}

export function EntryForm({ groups, entry, defaultGroupId, submitting, error, onSubmit, onDelete, deleting }: EntryFormProps) {
  const activeGroups = groups.filter((g) => g.active || g.id === entry?.groupId)
  const [groupId, setGroupId] = useState(entry?.groupId ?? defaultGroupId ?? activeGroups[0]?.id ?? 0)
  const [description, setDescription] = useState(entry?.description ?? '')
  const [amount, setAmount] = useState(entry ? formatAmountInput(entry.amount) : '')
  const [dueDay, setDueDay] = useState(entry?.dueDay?.toString() ?? '')
  const [notes, setNotes] = useState(entry?.notes ?? '')
  const [paid, setPaid] = useState(false)
  const [localError, setLocalError] = useState<string | null>(null)

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const parsedAmount = parseCurrency(amount)
    if (parsedAmount === null) {
      setLocalError('Informe um valor válido, por exemplo 1.234,56.')
      return
    }
    setLocalError(null)
    onSubmit(
      {
        groupId,
        description: description.trim(),
        amount: parsedAmount,
        dueDay: dueDay ? Number(dueDay) : null,
        notes: notes.trim() || null,
      },
      paid,
    )
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {(localError || error) && <Alert>{localError ?? error}</Alert>}

      <div>
        <label htmlFor="entry-group" className="mb-1 block text-sm font-medium text-slate-700">
          Grupo
        </label>
        <select
          id="entry-group"
          value={groupId}
          onChange={(e) => setGroupId(Number(e.target.value))}
          className="block min-h-11 w-full rounded-lg border border-slate-300 bg-white px-3 text-base"
        >
          {activeGroups.map((g) => (
            <option key={g.id} value={g.id}>
              {g.name} {g.kind === 'Income' ? '(entrada)' : ''}
            </option>
          ))}
        </select>
      </div>

      <TextField label="Descrição" required maxLength={120} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Ex.: Aluguel" />

      <div className="grid grid-cols-2 gap-3">
        <TextField label="Valor (R$)" required inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} placeholder="0,00" />
        <TextField label="Vence dia" type="number" min={1} max={31} inputMode="numeric" value={dueDay} onChange={(e) => setDueDay(e.target.value)} placeholder="opcional" />
      </div>

      <TextField label="Observação" maxLength={500} value={notes} onChange={(e) => setNotes(e.target.value)} placeholder="opcional" />

      {!entry && (
        <label className="flex items-center gap-3 text-sm">
          <input type="checkbox" checked={paid} onChange={(e) => setPaid(e.target.checked)} className="size-5 accent-brand-700" />
          Já está pago / recebido
        </label>
      )}

      <Button type="submit" loading={submitting} className="w-full">
        {entry ? 'Salvar alterações' : 'Adicionar lançamento'}
      </Button>
      {entry && onDelete && (
        <Button type="button" variant="ghost" loading={deleting} onClick={onDelete} className="w-full text-red-700 hover:bg-red-50">
          Excluir lançamento
        </Button>
      )}
    </form>
  )
}
