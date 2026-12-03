import { SelectField } from '@/components/ui/SelectField'
import type { Category } from '@/models/month'

/** Categoria opcional num select (formulários menos usados: fixos, parcelas). Inativas só aparecem se já escolhidas. */
export function CategorySelect({ categories, value, onChange }: { categories: Category[]; value: number | null; onChange: (id: number | null) => void }) {
  const options = categories.filter((c) => c.active || c.id === value)
  return (
    <SelectField label="Categoria" value={value ?? ''} onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)}>
      <option value="">Sem categoria</option>
      {options.map((c) => (
        <option key={c.id} value={c.id}>
          {c.name}
        </option>
      ))}
    </SelectField>
  )
}
