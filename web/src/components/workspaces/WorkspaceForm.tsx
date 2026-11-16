import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { useDeleteWorkspace, useRenameWorkspace } from '@/hooks/useWorkspaces'
import type { Workspace } from '@/models/workspace'

interface Props {
  workspace: Workspace
  onDone: () => void
}

/** Edição de um espaço pelo dono: renomear e, mais abaixo, excluir com confirmação pelo nome. */
export function WorkspaceForm({ workspace, onDone }: Props) {
  const renameWorkspace = useRenameWorkspace()
  const deleteWorkspace = useDeleteWorkspace()
  const [name, setName] = useState(workspace.name)
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const [confirmation, setConfirmation] = useState('')

  async function handleRename(e: FormEvent) {
    e.preventDefault()
    await renameWorkspace.mutateAsync({ id: workspace.id, name: name.trim() })
    onDone()
  }

  async function handleDelete(e: FormEvent) {
    e.preventDefault()
    await deleteWorkspace.mutateAsync(workspace.id)
    onDone()
  }

  return (
    <div className="space-y-6">
      <form onSubmit={handleRename} className="space-y-4">
        {renameWorkspace.error && <Alert>{renameWorkspace.error.message}</Alert>}
        <TextField label="Nome do espaço" required maxLength={80} value={name} onChange={(e) => setName(e.target.value)} />
        <Button type="submit" loading={renameWorkspace.isPending} disabled={name.trim() === workspace.name} className="w-full">
          Salvar nome
        </Button>
      </form>

      <div className="border-t border-slate-100 pt-4">
        {!confirmingDelete ? (
          <Button type="button" variant="ghost" onClick={() => setConfirmingDelete(true)} className="w-full text-red-700 hover:bg-red-50">
            Excluir espaço
          </Button>
        ) : (
          <form onSubmit={handleDelete} className="space-y-4 rounded-xl bg-red-50 p-4 ring-1 ring-red-200">
            <p className="text-sm text-red-900">
              Isso apaga <strong>todos os dados</strong> de “{workspace.name}”: meses, lançamentos, cartões, fixos, parcelamentos, convites e o acesso de quem
              participa. Não dá para desfazer.
            </p>
            {deleteWorkspace.error && <Alert>{deleteWorkspace.error.message}</Alert>}
            <TextField
              label={`Digite “${workspace.name}” para confirmar`}
              autoComplete="off"
              value={confirmation}
              onChange={(e) => setConfirmation(e.target.value)}
            />
            <div className="flex flex-col gap-2 sm:flex-row-reverse">
              <Button
                type="submit"
                variant="danger"
                loading={deleteWorkspace.isPending}
                disabled={confirmation.trim() !== workspace.name}
                className="w-full sm:flex-1"
              >
                Excluir definitivamente
              </Button>
              <Button
                type="button"
                variant="secondary"
                onClick={() => {
                  setConfirmingDelete(false)
                  setConfirmation('')
                }}
                className="w-full sm:flex-1"
              >
                Cancelar
              </Button>
            </div>
          </form>
        )}
      </div>
    </div>
  )
}
