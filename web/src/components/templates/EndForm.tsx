import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { currentMonth } from '@/lib/format'
import { fromMonthInput, toMonthInput } from '@/lib/monthInput'

interface Props {
  description: string
  explanation: string
  submitting: boolean
  error?: string
  onSubmit: (year: number, month: number) => void
  /** Mês sugerido; sem ele, o mês atual. */
  defaultMonth?: { year: number; month: number }
}

export function EndForm({ description, explanation, submitting, error, onSubmit, defaultMonth }: Props) {
  const now = defaultMonth ?? currentMonth()
  const [value, setValue] = useState(toMonthInput(now.year, now.month))

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const parsed = fromMonthInput(value)
    if (parsed) onSubmit(parsed.year, parsed.month)
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {error && <Alert>{error}</Alert>}
      <p className="text-sm text-slate-700">
        <strong>{description}</strong>: {explanation}
      </p>
      <TextField label="Último mês com lançamento" type="month" required value={value} onChange={(e) => setValue(e.target.value)} />
      <Button type="submit" loading={submitting} className="w-full">
        Encerrar
      </Button>
    </form>
  )
}
