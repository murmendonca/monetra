import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'

interface NotesCardProps {
  notes: string | null
  readOnly: boolean
  saving: boolean
  onSave: (notes: string | null) => void
}

export function NotesCard({ notes, readOnly, saving, onSave }: NotesCardProps) {
  const [value, setValue] = useState(notes ?? '')
  const changed = value !== (notes ?? '')

  return (
    <Card title="Anotações do mês">
      <label htmlFor="month-notes" className="sr-only">
        Anotações do mês
      </label>
      <textarea
        id="month-notes"
        value={value}
        readOnly={readOnly}
        onChange={(e) => setValue(e.target.value)}
        maxLength={4000}
        rows={4}
        placeholder={readOnly ? 'Sem anotações.' : 'Lembretes, simulações, combinados…'}
        className="block w-full rounded-lg border border-slate-300 p-3 text-base focus:border-brand-600 focus:outline-none focus:ring-2 focus:ring-brand-600/30"
      />
      {!readOnly && changed && (
        <Button className="mt-3" variant="secondary" loading={saving} onClick={() => onSave(value.trim() || null)}>
          Salvar anotações
        </Button>
      )}
    </Card>
  )
}
