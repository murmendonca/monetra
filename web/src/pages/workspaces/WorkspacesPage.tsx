import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { TextField } from '@/components/ui/TextField'
import { useWorkspace } from '@/hooks/useWorkspace'
import { useCreateWorkspace, useWorkspaceMembers } from '@/hooks/useWorkspaces'
import { workspaceRoleLabel } from '@/models/workspace'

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

function MembersList() {
  const { active } = useWorkspace()
  const { data: members, isLoading, error } = useWorkspaceMembers(active.id)

  if (isLoading) return <p className="text-sm text-slate-500">Carregando membros…</p>
  if (error) return <Alert>{error.message}</Alert>

  return (
    <ul className="divide-y divide-slate-100">
      {members?.map((m) => (
        <li key={m.userId} className="flex items-center justify-between gap-3 py-3">
          <div className="min-w-0">
            <p className="truncate font-medium">{m.displayName}</p>
            <p className="truncate text-sm text-slate-500">{m.email}</p>
          </div>
          <span className="shrink-0 rounded-full bg-brand-50 px-2.5 py-1 text-xs font-semibold text-brand-800">
            {workspaceRoleLabel[m.role]}
          </span>
        </li>
      ))}
    </ul>
  )
}

export function WorkspacesPage() {
  const { workspaces, active, setActiveId } = useWorkspace()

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
              {w.id === active.id ? (
                <span className="text-sm font-semibold text-brand-700">Ativo</span>
              ) : (
                <Button variant="secondary" onClick={() => setActiveId(w.id)}>
                  Usar
                </Button>
              )}
            </li>
          ))}
        </ul>
        <CreateWorkspaceForm />
      </Card>

      <Card title={`Membros de ${active.name}`}>
        <MembersList />
        <p className="mt-4 text-xs text-slate-500">O convite de novas pessoas por e-mail chega na próxima entrega.</p>
      </Card>
    </div>
  )
}
