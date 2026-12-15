import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { EyeIcon, EyeOffIcon, PencilIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { useCategories, useCategoryActions } from '@/hooks/useCategories'
import { useWorkspace } from '@/hooks/useWorkspace'
import type { Category } from '@/models/month'

/** Categorias do espaço ativo (Mercado, Saúde…): criar, renomear e desativar. */
export function CategoriesCard() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: categories = [], isLoading } = useCategories(active.id)
  const actions = useCategoryActions(active.id)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [name, setName] = useState('')

  function handleCreate(e: FormEvent) {
    e.preventDefault()
    actions.create.mutate(name.trim(), { onSuccess: () => setName('') })
  }

  return (
    <Card title={`Categorias de “${active.name}”`}>
      <p className="-mt-2 mb-4 text-sm text-slate-500">
        Opcionais: dizem com o quê o dinheiro foi gasto (uma compra de farmácia no cartão fica no grupo Cartões com a categoria Saúde).
      </p>
      {actions.update.error && <Alert>{actions.update.error.message}</Alert>}
      {isLoading && <p className="text-sm text-slate-500">Carregando…</p>}

      {!isLoading && categories.length === 0 && (
        <p className="rounded-lg bg-slate-50 px-3 py-4 text-sm text-slate-500">Nenhuma categoria ainda. Crie abaixo ou direto ao lançar uma despesa.</p>
      )}

      {categories.length > 0 && (
        <ul className="divide-y divide-slate-100 rounded-lg ring-1 ring-slate-200">
          {categories.map((category) => (
            <li key={category.id} className="flex min-h-12 items-center gap-3 px-3 py-1.5">
              {editingId === category.id ? (
                <RenameForm
                  category={category}
                  saving={actions.update.isPending}
                  onCancel={() => setEditingId(null)}
                  onSave={(newName) => actions.update.mutate({ id: category.id, input: { name: newName, active: category.active } }, { onSuccess: () => setEditingId(null) })}
                />
              ) : (
                <>
                  <span className="min-w-0 flex-1 truncate font-medium">
                    <span className={category.active ? 'text-slate-900' : 'text-slate-400 line-through'}>{category.name}</span>
                    {!category.active && <span className="ml-2 text-xs font-normal text-slate-500">desativada</span>}
                  </span>
                  {canEdit && (
                    <div className="flex shrink-0 items-center gap-1.5">
                      <RowButton
                        compact
                        icon={PencilIcon}
                        aria-label={`Renomear ${category.name}`}
                        onClick={() => {
                          actions.update.reset()
                          setEditingId(category.id)
                        }}
                      >
                        Renomear
                      </RowButton>
                      <RowButton
                        compact
                        icon={category.active ? EyeOffIcon : EyeIcon}
                        className="sm:min-w-27"
                        aria-label={`${category.active ? 'Desativar' : 'Ativar'} ${category.name}`}
                        onClick={() => actions.update.mutate({ id: category.id, input: { name: category.name, active: !category.active } })}
                        disabled={actions.update.isPending}
                      >
                        {category.active ? 'Desativar' : 'Ativar'}
                      </RowButton>
                    </div>
                  )}
                </>
              )}
            </li>
          ))}
        </ul>
      )}

      {canEdit && (
        <form onSubmit={handleCreate} className="mt-4 flex flex-col gap-3 sm:flex-row sm:items-end">
          <div className="min-w-0 flex-1">
            <label htmlFor="new-category-name" className="mb-1 block text-sm font-medium text-slate-700">
              Nova categoria
            </label>
            <input
              id="new-category-name"
              required
              maxLength={60}
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Ex.: Mercado"
              className="block min-h-11 w-full rounded-lg border border-slate-300 bg-white px-3 text-base placeholder:text-slate-400 focus:border-brand-600 focus:ring-2 focus:ring-brand-600/30 focus:outline-none"
            />
          </div>
          <Button type="submit" loading={actions.create.isPending}>
            Criar categoria
          </Button>
          {actions.create.error && <Alert>{actions.create.error.message}</Alert>}
        </form>
      )}
    </Card>
  )
}

function RenameForm({ category, saving, onSave, onCancel }: { category: Category; saving: boolean; onSave: (name: string) => void; onCancel: () => void }) {
  const [name, setName] = useState(category.name)
  return (
    <form
      className="flex min-w-0 flex-1 items-center gap-2"
      onSubmit={(e) => {
        e.preventDefault()
        if (name.trim()) onSave(name.trim())
      }}
    >
      <label className="sr-only" htmlFor={`category-name-${category.id}`}>
        Nome da categoria
      </label>
      <input
        id={`category-name-${category.id}`}
        autoFocus
        maxLength={60}
        value={name}
        onChange={(e) => setName(e.target.value)}
        onKeyDown={(e) => e.key === 'Escape' && onCancel()}
        className="min-h-10 min-w-0 flex-1 rounded-lg border border-slate-300 px-3 text-base focus:border-brand-600 focus:ring-2 focus:ring-brand-600/30 focus:outline-none sm:text-sm"
      />
      <Button type="submit" loading={saving} className="min-h-10">
        Salvar
      </Button>
      <Button type="button" variant="ghost" onClick={onCancel} className="min-h-10 px-3">
        Cancelar
      </Button>
    </form>
  )
}
