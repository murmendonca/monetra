import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { Card, CardInput } from '@/models/card'
import { onlyDigits } from '@/lib/format'
import type { Group } from '@/models/month'

interface Props {
  groups: Group[]
  card?: Card
  submitting: boolean
  error?: string
  onSubmit: (input: CardInput) => void
}

export function CardForm({ groups, card, submitting, error, onSubmit }: Props) {
  const expenseGroups = groups.filter((g) => g.kind === 'Expense' && (g.active || g.id === card?.groupId))
  const [groupId, setGroupId] = useState(card?.groupId ?? expenseGroups.find((g) => g.name === 'Cartões')?.id ?? expenseGroups[0]?.id ?? 0)
  const [name, setName] = useState(card?.name ?? '')
  const [holder, setHolder] = useState(card?.holder ?? '')
  const [dueDay, setDueDay] = useState(card?.dueDay.toString() ?? '')
  const [closingDay, setClosingDay] = useState(card?.closingDay?.toString() ?? '')
  const [isThirdParty, setIsThirdParty] = useState(card?.isThirdParty ?? false)

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    onSubmit({ groupId, name: name.trim(), holder: holder.trim() || null, dueDay: Number(dueDay), closingDay: closingDay ? Number(closingDay) : null, isThirdParty })
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {error && <Alert>{error}</Alert>}
      <TextField label="Nome do cartão" required maxLength={60} value={name} onChange={(e) => setName(e.target.value)} placeholder="Ex.: Nubank" />
      <TextField label="Titular" maxLength={60} value={holder} onChange={(e) => setHolder(e.target.value)} placeholder="Ex.: Eu" />
      <div className="grid grid-cols-2 gap-3">
        <TextField label="Fecha dia" type="text" inputMode="numeric" pattern="[0-9]*" value={closingDay} onChange={(e) => setClosingDay(onlyDigits(e.target.value))} placeholder="opcional" />
        <TextField label="Vence dia" type="text" inputMode="numeric" pattern="[0-9]*" required value={dueDay} onChange={(e) => setDueDay(onlyDigits(e.target.value))} />
      </div>
      <p className="-mt-2 text-xs text-slate-500">Com o fechamento, o app avisa quando uma compra já vai para a fatura do mês seguinte.</p>
      <SelectField label="Grupo das faturas" value={groupId} onChange={(e) => setGroupId(Number(e.target.value))}>
        {expenseGroups.map((g) => (
          <option key={g.id} value={g.id}>
            {g.name}
          </option>
        ))}
      </SelectField>
      <label className="flex items-start gap-3 text-sm">
        <input type="checkbox" checked={isThirdParty} onChange={(e) => setIsThirdParty(e.target.checked)} className="mt-0.5 size-5 accent-brand-700" />
        <span>
          Cartão de outra pessoa
          <span className="block text-slate-500">Você usa, mas a fatura é de um terceiro.</span>
        </span>
      </label>
      <Button type="submit" loading={submitting} className="w-full">
        {card ? 'Salvar alterações' : 'Cadastrar cartão'}
      </Button>
    </form>
  )
}
