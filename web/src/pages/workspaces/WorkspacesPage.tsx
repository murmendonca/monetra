import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Dialog } from '@/components/ui/Dialog'
import { TextField } from '@/components/ui/TextField'
import { useWorkspace } from '@/hooks/useWorkspace'
import { SharingCard } from '@/components/workspaces/SharingCard'
import { WorkspaceForm } from '@/components/workspaces/WorkspaceForm'
import { useCreateWorkspace } from '@/hooks/useWorkspaces'
import { workspaceRoleLabel, type Workspace } from '@/models/workspace'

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

export function WorkspacesPage() {
  const { workspaces, active, setActiveId } = useWorkspace()
  const [editing, setEditing] = useState<Workspace | null>(null)

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold tracking-tight">Espaços</h1>

      <Card title="Seus espaços">
        <ul className="mb-6 divide-y divide-slate-100">
          {workspaces.map((w) => (
            <li key={w.id} className="flex items-center justify-between gap-3 py-3">
              <div className="min-w-0">
                <p className="truncate font-medium">{w.name}</p>
                <p className="text-sm text-slate-500">
                  {workspaceRoleLabel[w.role]} · {w.memberCount} {w.memberCount === 1 ? 'pessoa' : 'pessoas'}
                </p>
              </div>
              <div className="flex shrink-0 items-center gap-1">
                {w.role === 'Owner' && (
                  <Button variant="ghost" onClick={() => setEditing(w)} aria-label={`Editar ${w.name}`}>
                    Editar
                  </Button>
                )}
                {w.id === active.id ? (
                  <span className="px-2 text-sm font-semibold text-brand-700">Ativo</span>
                ) : (
                  <Button variant="secondary" onClick={() => setActiveId(w.id)}>
                    Usar
                  </Button>
                )}
              </div>
            </li>
          ))}
        </ul>
        <CreateWorkspaceForm />
      </Card>

      <SharingCard />

      <Dialog open={editing !== null} title="Editar espaço" onClose={() => setEditing(null)}>
        {editing && <WorkspaceForm workspace={editing} onDone={() => setEditing(null)} />}
      </Dialog>
    </div>
  )
}
