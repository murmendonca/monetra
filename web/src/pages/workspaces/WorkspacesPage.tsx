import { useState, type FormEvent } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { CardsSection } from '@/components/cards/CardsSection'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Dialog } from '@/components/ui/Dialog'
import { TextField } from '@/components/ui/TextField'
import { useWorkspace } from '@/hooks/useWorkspace'
import { NotificationsCard } from '@/components/workspaces/NotificationsCard'
import { SharingCard } from '@/components/workspaces/SharingCard'
import { CategoriesCard } from '@/components/groups/CategoriesCard'
import { GroupsCard } from '@/components/groups/GroupsCard'
import { ImportCard } from '@/components/workspaces/ImportCard'
import { ActionMenu } from '@/components/ui/ActionMenu'
import { CalendarIcon, CheckIcon, PencilIcon, TrashIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { WorkspaceMonogram } from '@/components/layout/WorkspaceSwitcher'
import { WorkspaceForm, type WorkspaceAction } from '@/components/workspaces/WorkspaceForm'
import { useCreateWorkspace } from '@/hooks/useWorkspaces'
import { workspaceRoleLabel, type Workspace } from '@/models/workspace'

const workspaceActionTitle: Record<WorkspaceAction, string> = {
  rename: 'Renomear espaço',
  clear: 'Apagar todos os meses',
  delete: 'Excluir espaço',
}

function CreateWorkspaceForm() {
  const { setActiveId } = useWorkspace()
  const createWorkspace = useCreateWorkspace()
  const [name, setName] = useState('')

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    const created = await createWorkspace.mutateAsync(name.trim())
    setName('')
    setActiveId(created.id)
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3 sm:flex-row sm:items-end">
      <TextField
        label="Novo espaço"
        placeholder="Ex.: Casa"
        required
        maxLength={80}
        value={name}
        onChange={(e) => setName(e.target.value)}
        className="flex-1"
      />
      <Button type="submit" loading={createWorkspace.isPending}>
        Criar espaço
      </Button>
      {createWorkspace.error && <Alert>{createWorkspace.error.message}</Alert>}
    </form>
  )
}

const sections = [
  ['todos', 'Todos'],
  ['espacos', 'Espaços'],
  ['grupos', 'Grupos'],
  ['categorias', 'Categorias'],
  ['cartoes', 'Cartões'],
  ['compartilhamento', 'Compartilhamento'],
  ['avisos', 'Avisos'],
  ['importar', 'Importar planilha'],
] as const

type SectionId = (typeof sections)[number][0]

export function WorkspacesPage() {
  const { workspaces, active, setActiveId } = useWorkspace()
  const [editing, setEditing] = useState<{ workspace: Workspace; action: WorkspaceAction } | null>(null)
  // O filtro fica na âncora da URL (ex.: /configuracoes#cartoes): dá para voltar, compartilhar e recarregar sem perder.
  const { hash } = useLocation()
  const navigate = useNavigate()
  const selected: SectionId = sections.find(([id]) => id === hash.slice(1))?.[0] ?? 'todos'
  const shows = (id: SectionId) => selected === 'todos' || selected === id
  const select = (id: SectionId) => navigate({ hash: id === 'todos' ? '' : id }, { replace: true })


  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">Configurações</h1>
        <p className="mt-1 text-sm text-slate-500">Espaços, grupos, categorias, cartões, quem tem acesso, avisos e importação da planilha.</p>
      </div>

      {/* Filtro: "Todos" mostra a página inteira; os demais, só aquele bloco. Quebra em linhas no celular, sem rolagem lateral. */}
      <div
        role="radiogroup"
        aria-label="Mostrar nas configurações"
        className="flex flex-wrap gap-2"
      >
        {sections.map(([id, label]) => (
          <button
            key={id}
            role="radio"
            aria-checked={selected === id}
            onClick={() => select(id)}
            className={`min-h-9 rounded-full px-3.5 text-sm font-medium whitespace-nowrap ring-1 transition-colors ${
              selected === id ? 'bg-brand-700 text-white ring-brand-700' : 'bg-white text-slate-700 ring-slate-200 hover:bg-slate-100 hover:text-slate-900'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      {shows('espacos') && (
        <div className="scroll-mt-20" id="espacos">
          <Card title="Seus espaços">
            <ul className="mb-6 divide-y divide-slate-100">
              {workspaces.map((w) => (
                <li key={w.id} className="flex flex-wrap items-center gap-x-3 gap-y-2 py-3">
                  <WorkspaceMonogram workspace={w} />
                  <div className="min-w-0 flex-1 basis-32">
                    <p className="flex items-center gap-2 font-medium">
                      <span className="truncate">{w.name}</span>
                      {w.id === active.id && (
                        <span className="shrink-0 rounded-full bg-brand-50 px-2 py-0.5 text-[11px] font-semibold text-brand-800 ring-1 ring-brand-200">Ativo</span>
                      )}
                    </p>
                    <p className="text-sm text-slate-500">
                      {workspaceRoleLabel[w.role]} · {w.memberCount} {w.memberCount === 1 ? 'pessoa' : 'pessoas'}
                    </p>
                  </div>
                  <div className="ml-12 flex shrink-0 items-center gap-1.5 sm:ml-0">
                    {w.id !== active.id && (
                      <RowButton icon={CheckIcon} aria-label={`Usar ${w.name}`} onClick={() => setActiveId(w.id)}>
                        Usar
                      </RowButton>
                    )}
                    {w.role === 'Owner' && (
                      <>
                        <RowButton icon={PencilIcon} aria-label={`Renomear ${w.name}`} onClick={() => setEditing({ workspace: w, action: 'rename' })}>
                          Renomear
                        </RowButton>
                        <ActionMenu
                          label={`Mais ações de ${w.name}`}
                          actions={[
                            { label: 'Apagar todos os meses', icon: CalendarIcon, tone: 'danger', onSelect: () => setEditing({ workspace: w, action: 'clear' }) },
                            { label: 'Excluir espaço', icon: TrashIcon, tone: 'danger', onSelect: () => setEditing({ workspace: w, action: 'delete' }) },
                          ]}
                        />
                      </>
                    )}
                  </div>
                </li>
              ))}
            </ul>
            <CreateWorkspaceForm />
          </Card>
        </div>
      )}

      {shows('grupos') && (
        <div className="scroll-mt-20" id="grupos">
          <GroupsCard />
        </div>
      )}

      {shows('categorias') && (
        <div className="scroll-mt-20" id="categorias">
          <CategoriesCard />
        </div>
      )}

      {shows('cartoes') && (
        <div className="scroll-mt-20" id="cartoes">
          <CardsSection />
        </div>
      )}

      {shows('compartilhamento') && (
        <div className="scroll-mt-20" id="compartilhamento">
          <SharingCard />
        </div>
      )}

      {shows('avisos') && (
        <div className="scroll-mt-20" id="avisos">
          <NotificationsCard />
        </div>
      )}

      {shows('importar') && (
        <div className="scroll-mt-20" id="importar">
          <ImportCard />
        </div>
      )}

      <Dialog open={editing !== null} title={editing ? workspaceActionTitle[editing.action] : ''} onClose={() => setEditing(null)}>
        {editing && <WorkspaceForm key={`${editing.workspace.id}-${editing.action}`} {...editing} onDone={() => setEditing(null)} />}
      </Dialog>
    </div>
  )
}
