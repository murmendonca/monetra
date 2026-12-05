import { useState } from 'react'
import { CardForm } from '@/components/cards/CardForm'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card as Panel } from '@/components/ui/Card'
import { Dialog } from '@/components/ui/Dialog'
import { EyeIcon, EyeOffIcon, PencilIcon, PlusIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { useCardActions, useCards } from '@/hooks/useCards'
import { useGroups } from '@/hooks/useMonth'
import { useWorkspace } from '@/hooks/useWorkspace'
import type { Card } from '@/models/card'

/** Cadastro dos cartões (fica em Configurações). A fatura de cada mês é lançada e detalhada dentro do mês. */
export function CardsSection() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: groups = [] } = useGroups(active.id)
  const { data: cards, isLoading, error } = useCards(active.id)
  const actions = useCardActions(active.id)
  const [editing, setEditing] = useState<{ card?: Card } | null>(null)
  const mutation = editing?.card ? actions.update : actions.create

  function open(card?: Card) {
    actions.create.reset()
    actions.update.reset()
    setEditing({ card })
  }

  return (
    <>
      <Panel
        title="Cartões"
        actions={
          canEdit && (
            <Button variant="soft" onClick={() => open()}>
              <PlusIcon className="size-4" /> Novo
            </Button>
          )
        }
      >
        <p className="-mt-2 mb-2 text-sm text-slate-600">Cada cartão ativo ganha uma fatura em todo mês aberto. Informe o total ou detalhe as compras lá no mês.</p>
        {isLoading && <p className="text-sm text-slate-500">Carregando…</p>}
        {error && <Alert>{error.message}</Alert>}
        {cards?.length === 0 && <p className="text-sm text-slate-500">Nenhum cartão cadastrado.</p>}
        <ul className="divide-y divide-slate-100">
          {cards?.map((card) => (
            <li key={card.id} className="flex flex-wrap items-center gap-x-3 gap-y-2 py-3">
              <button
                className={`min-w-0 flex-1 basis-48 text-left disabled:cursor-default ${card.active ? '' : 'opacity-60'}`}
                disabled={!canEdit}
                onClick={() => open(card)}
                tabIndex={-1}
              >
                <span className="flex items-center gap-2 font-medium">
                  <span className="truncate">{card.name}</span>
                  {card.isThirdParty && <span className="shrink-0 rounded bg-amber-50 px-1.5 text-[11px] font-semibold text-amber-800">terceiro</span>}
                  {!card.active && <span className="shrink-0 rounded bg-slate-100 px-1.5 text-[11px] font-semibold text-slate-600">inativo</span>}
                </span>
                <span className="block truncate text-xs text-slate-500">
                  {card.holder ? `${card.holder} · ` : ''}
                  {card.closingDay ? `fecha dia ${card.closingDay} · ` : ''}vence dia {card.dueDay}
                </span>
              </button>
              {canEdit && (
                <div className="flex shrink-0 items-center gap-1.5">
                  <RowButton icon={PencilIcon} aria-label={`Editar ${card.name}`} onClick={() => open(card)}>
                    Editar
                  </RowButton>
                  <RowButton
                    icon={card.active ? EyeOffIcon : EyeIcon}
                      className="min-w-27"
                    aria-label={`${card.active ? 'Desativar' : 'Reativar'} ${card.name}`}
                    loading={actions.setActive.isPending && actions.setActive.variables?.id === card.id}
                    onClick={() => actions.setActive.mutate({ id: card.id, active: !card.active })}
                  >
                    {card.active ? 'Desativar' : 'Reativar'}
                  </RowButton>
                </div>
              )}
            </li>
          ))}
        </ul>
        {actions.setActive.error && <Alert>{actions.setActive.error.message}</Alert>}
      </Panel>

      <Dialog open={editing !== null} title={editing?.card ? 'Editar cartão' : 'Novo cartão'} onClose={() => setEditing(null)}>
        <CardForm
          groups={groups}
          card={editing?.card}
          submitting={mutation.isPending}
          error={mutation.error?.message}
          onSubmit={(input) =>
            editing?.card
              ? actions.update.mutate({ id: editing.card.id, input }, { onSuccess: () => setEditing(null) })
              : actions.create.mutate(input, { onSuccess: () => setEditing(null) })
          }
        />
      </Dialog>
    </>
  )
}
