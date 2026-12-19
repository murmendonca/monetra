import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Dialog } from '@/components/ui/Dialog'
import { ArrowDownIcon, ArrowUpIcon, EyeIcon, EyeOffIcon, PencilIcon, PiggyIcon, TrashIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { useGroupActions, useGroups } from '@/hooks/useMonth'
import { useWorkspace } from '@/hooks/useWorkspace'
import type { EntryKind, Group } from '@/models/month'

const kindLabel: Record<EntryKind, string> = { Income: 'entrada', Expense: 'despesa', Reserve: 'reserva · não conta como gasto' }
const kindPlural: Record<EntryKind, string> = { Income: 'entradas', Expense: 'despesas', Reserve: 'reserva' }

/** Grupos do espaço ativo (Entradas, Contas de casa…): criar, renomear, mudar a ordem, desativar e excluir. */
export function GroupsCard() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: groups = [], isLoading } = useGroups(active.id)
  const actions = useGroupActions(active.id)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [deleting, setDeleting] = useState<Group | null>(null)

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
        Os blocos da tela do mês, nesta ordem. Desativar só tira o grupo das opções de novos lançamentos; o que já foi lançado continua nele. Excluir passa o que estiver nele para
        outro grupo.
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
                  <div className="flex max-w-full flex-wrap items-center gap-1.5">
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
                      <span className="max-sm:sr-only">Renomear</span>
                    </RowButton>
                    {group.kind !== 'Income' && (
                      <RowButton
                        icon={PiggyIcon}
                        aria-label={group.kind === 'Reserve' ? `Transformar ${group.name} em despesa` : `Transformar ${group.name} em reserva`}
                        title={group.kind === 'Reserve' ? 'Voltar a contar como gasto' : 'Dinheiro guardado: sai das saídas e soma na reserva'}
                        onClick={() =>
                          actions.update.mutate({ groupId: group.id, input: { name: group.name, active: group.active, kind: group.kind === 'Reserve' ? 'Expense' : 'Reserve' } })
                        }
                        disabled={actions.update.isPending}
                      >
                        <span className="max-sm:sr-only">{group.kind === 'Reserve' ? 'Virar despesa' : 'Virar reserva'}</span>
                      </RowButton>
                    )}
                    <RowButton
                      icon={group.active ? EyeOffIcon : EyeIcon}
                      className="sm:min-w-27"
                      aria-label={`${group.active ? 'Desativar' : 'Ativar'} ${group.name}`}
                      onClick={() => actions.update.mutate({ groupId: group.id, input: { name: group.name, active: !group.active } })}
                      disabled={actions.update.isPending}
                    >
                      <span className="max-sm:sr-only">{group.active ? 'Desativar' : 'Ativar'}</span>
                    </RowButton>
                    <RowButton
                      icon={TrashIcon}
                      tone="danger"
                      aria-label={`Excluir ${group.name}`}
                      onClick={() => {
                        actions.remove.reset()
                        setDeleting(group)
                      }}
                    >
                      <span className="max-sm:sr-only">Excluir</span>
                    </RowButton>
                  </div>
                )}
              </>
            )}
          </li>
        ))}
      </ul>

      {canEdit && <NewGroupForm />}

      <DeleteGroupDialog group={deleting} groups={groups} onClose={() => setDeleting(null)} />
    </Card>
  )
}

/** Excluir grupo: o que estiver nele vai para outro grupo do mesmo tipo (se estiver vazio, só é excluído). */
function DeleteGroupDialog({ group, groups, onClose }: { group: Group | null; groups: Group[]; onClose: () => void }) {
  const { active } = useWorkspace()
  const { remove } = useGroupActions(active.id)
  const targets = group ? groups.filter((g) => g.id !== group.id && g.kind === group.kind && g.active) : []
  const [targetId, setTargetId] = useState<number | null>(null)
  const chosen = targets.find((t) => t.id === targetId) ?? targets[0]
  const sameKind = group ? groups.filter((g) => g.id !== group.id && g.kind === group.kind) : []

  function close() {
    setTargetId(null)
    onClose()
  }

  return (
    <Dialog
      open={group !== null}
      title={group ? `Excluir “${group.name}”` : ''}
      onClose={close}
      footer={
        <>
          <Button type="button" variant="ghost" onClick={close} className="flex-1">
            Cancelar
          </Button>
          <Button
            type="button"
            variant="danger"
            className="flex-1"
            loading={remove.isPending}
            disabled={!chosen && group?.kind !== 'Reserve'}
            onClick={() => group && remove.mutate({ groupId: group.id, moveToGroupId: chosen?.id ?? null }, { onSuccess: close })}
          >
            Excluir grupo
          </Button>
        </>
      }
    >
      {group && (
        <div className="space-y-4">
          {sameKind.length === 0 && group.kind === 'Reserve' ? (
            <p className="text-sm text-slate-700">
              {/* A reserva pode ficar sem grupo; os lançamentos guardados precisam ir para algum lugar, então pede outro grupo de reserva. */}
              Este é o único grupo de reserva. Se ele tiver lançamentos, transforme-o em despesa ou crie outro grupo de reserva antes; vazio, ele só é excluído.
            </p>
          ) : sameKind.length === 0 ? (
            <Alert>Este é o único grupo de {kindPlural[group.kind]}. Crie outro antes de excluí-lo.</Alert>
          ) : targets.length === 0 ? (
            <Alert>Os outros grupos de {kindPlural[group.kind]} estão desativados. Ative um deles para receber o que está aqui.</Alert>
          ) : (
            <>
              <p className="text-sm text-slate-700">
                Os lançamentos deste grupo, de todos os meses (inclusive fechados e pagos), e os fixos, parcelamentos e cartões ligados a ele vão para o grupo escolhido. Os valores
                não mudam. Se o grupo estiver vazio, ele só é excluído.
              </p>
              <div>
                <span className="mb-1.5 block text-sm font-medium text-slate-700">Passar para</span>
                <div role="radiogroup" aria-label="Passar para" className="flex flex-wrap gap-2">
                  {targets.map((t) => (
                    <button
                      key={t.id}
                      type="button"
                      role="radio"
                      aria-checked={chosen?.id === t.id}
                      onClick={() => setTargetId(t.id)}
                      className={`min-h-10 rounded-full px-3.5 text-sm font-medium ring-1 ${
                        chosen?.id === t.id ? 'bg-brand-700 text-white ring-brand-700' : 'bg-white text-slate-700 ring-slate-300 hover:bg-slate-50'
                      }`}
                    >
                      {t.name}
                    </button>
                  ))}
                </div>
              </div>
            </>
          )}
          {remove.error && <Alert>{remove.error.message}</Alert>}
        </div>
      )}
    </Dialog>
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
            ['Reserve', 'Reserva'],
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
