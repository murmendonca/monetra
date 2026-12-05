import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ArrowDownIcon, ArrowUpIcon, EyeIcon, EyeOffIcon, PencilIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { useGroupActions, useGroups } from '@/hooks/useMonth'
import { useWorkspace } from '@/hooks/useWorkspace'
import type { EntryKind, Group } from '@/models/month'

const kindLabel: Record<EntryKind, string> = { Income: 'entrada', Expense: 'despesa' }

/** Grupos do espaço ativo (Entradas, Fixos Família…): criar, renomear, mudar a ordem e desativar. */
export function GroupsCard() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: groups = [], isLoading } = useGroups(active.id)
  const actions = useGroupActions(active.id)
  const [editingId, setEditingId] = useState<number | null>(null)

  function move(index: number, delta: number) {
    const ids = groups.map((g) => g.id)
    const [id] = ids.splice(index, 1)
    ids.splice(index + delta, 0, id)
    actions.reorder.mutate(ids)
  }

  const error = actions.update.error ?? actions.reorder.error

  return (
    <Card title={`Grupos de “${active.name}”`}>
      <p className="-mt-2 mb-4 text-sm text-slate-500">
        Os blocos da tela do mês, nesta ordem. Desativar só tira o grupo das opções de novos lançamentos; o que já foi lançado continua nele.
      </p>
      {error && <Alert>{error.message}</Alert>}
      {isLoading && <p className="text-sm text-slate-500">Carregando…</p>}

      <ul className="divide-y divide-slate-100 rounded-lg ring-1 ring-slate-200">
        {groups.map((group, index) => (
          <li key={group.id} className="flex min-h-14 flex-wrap items-center gap-x-3 gap-y-2 px-3 py-2.5">
            {editingId === group.id ? (
              <RenameForm
                group={group}
                saving={actions.update.isPending}
                onCancel={() => setEditingId(null)}
                onSave={(name) => actions.update.mutate({ groupId: group.id, input: { name, active: group.active } }, { onSuccess: () => setEditingId(null) })}
              />
            ) : (
              <>
                <div className="min-w-0 flex-1 basis-40">
                  <p className={`truncate font-medium ${group.active ? 'text-slate-900' : 'text-slate-400 line-through'}`}>{group.name}</p>
                  <p className="text-xs text-slate-500">
                    {kindLabel[group.kind]}
                    {!group.active && ' · desativado'}
                  </p>
                </div>
                {canEdit && (
                  <div className="flex shrink-0 items-center gap-1.5">
                    <div className="flex items-center" role="group" aria-label={`Ordem de ${group.name}`}>
                      <button
                        onClick={() => move(index, -1)}
                        disabled={index === 0 || actions.reorder.isPending}
                        aria-label={`Subir ${group.name}`}
                        title="Subir"
                        className="flex size-9 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900 disabled:opacity-30 disabled:hover:bg-transparent"
                      >
                        <ArrowUpIcon className="size-4" />
                      </button>
                      <button
                        onClick={() => move(index, 1)}
                        disabled={index === groups.length - 1 || actions.reorder.isPending}
                        aria-label={`Descer ${group.name}`}
                        title="Descer"
                        className="flex size-9 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900 disabled:opacity-30 disabled:hover:bg-transparent"
                      >
                        <ArrowDownIcon className="size-4" />
                      </button>
                    </div>
                    <RowButton
                      icon={PencilIcon}
                      aria-label={`Renomear ${group.name}`}
                      onClick={() => {
                        actions.update.reset()
                        setEditingId(group.id)
                      }}
                    >
                      Renomear
                    </RowButton>
                    <RowButton
                      icon={group.active ? EyeOffIcon : EyeIcon}
                      className="min-w-27"
                      aria-label={`${group.active ? 'Desativar' : 'Ativar'} ${group.name}`}
                      onClick={() => actions.update.mutate({ groupId: group.id, input: { name: group.name, active: !group.active } })}
                      disabled={actions.update.isPending}
                    >
                      {group.active ? 'Desativar' : 'Ativar'}
                    </RowButton>
                  </div>
                )}
              </>
            )}
          </li>
        ))}
      </ul>

      {canEdit && <NewGroupForm />}
    </Card>
  )
}

function RenameForm({ group, saving, onSave, onCancel }: { group: Group; saving: boolean; onSave: (name: string) => void; onCancel: () => void }) {
  const [name, setName] = useState(group.name)
  return (
    <form
      className="flex min-w-0 flex-1 items-center gap-2"
      onSubmit={(e) => {
        e.preventDefault()
        if (name.trim()) onSave(name.trim())
      }}
    >
      <label className="sr-only" htmlFor={`group-name-${group.id}`}>
        Nome do grupo
      </label>
      <input
        id={`group-name-${group.id}`}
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

function NewGroupForm() {
  const { active } = useWorkspace()
  const { create } = useGroupActions(active.id)
  const [name, setName] = useState('')
  const [kind, setKind] = useState<EntryKind>('Expense')

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    create.mutate({ name: name.trim(), kind }, { onSuccess: () => setName('') })
  }

  return (
    <form onSubmit={handleSubmit} className="mt-4 flex flex-col gap-3 sm:flex-row sm:items-end">
      <div className="min-w-0 flex-1">
        <label htmlFor="new-group-name" className="mb-1 block text-sm font-medium text-slate-700">
          Novo grupo
        </label>
        <input
          id="new-group-name"
          required
          maxLength={60}
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="Ex.: Saúde"
          className="block min-h-11 w-full rounded-lg border border-slate-300 bg-white px-3 text-base placeholder:text-slate-400 focus:border-brand-600 focus:ring-2 focus:ring-brand-600/30 focus:outline-none"
        />
      </div>
      <div role="radiogroup" aria-label="Tipo do grupo" className="flex shrink-0 rounded-lg bg-slate-100 p-0.5 text-sm">
        {(
          [
            ['Expense', 'Despesa'],
            ['Income', 'Entrada'],
          ] as const
        ).map(([value, label]) => (
          <button
            key={value}
            type="button"
            role="radio"
            aria-checked={kind === value}
            onClick={() => setKind(value)}
            className={`min-h-10 flex-1 rounded-md px-3 font-medium ${kind === value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600'}`}
          >
            {label}
          </button>
        ))}
      </div>
      <Button type="submit" loading={create.isPending}>
        Criar grupo
      </Button>
      {create.error && <Alert>{create.error.message}</Alert>}
    </form>
  )
}
