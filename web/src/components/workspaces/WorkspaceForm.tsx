import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { useClearWorkspaceMonths, useDeleteWorkspace, useRenameWorkspace } from '@/hooks/useWorkspaces'
import type { Workspace } from '@/models/workspace'

interface Props {
  workspace: Workspace
  onDone: () => void
}

/** Edição de um espaço pelo dono: renomear, apagar todos os meses e excluir (os dois últimos com confirmação pelo nome). */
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

      <ClearMonthsSection workspace={workspace} />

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

/** Apaga todos os meses do espaço, mantendo o espaço, os grupos, as categorias, os cartões e quem participa. */
function ClearMonthsSection({ workspace }: { workspace: Workspace }) {
  const clearMonths = useClearWorkspaceMonths()
  const [confirming, setConfirming] = useState(false)
  const [confirmation, setConfirmation] = useState('')
  const [includeTemplates, setIncludeTemplates] = useState(true)

  function close() {
    setConfirming(false)
    setConfirmation('')
    setIncludeTemplates(true)
  }

  async function handleClear(e: FormEvent) {
    e.preventDefault()
    await clearMonths.mutateAsync({ id: workspace.id, includeTemplates })
    close()
  }

  const done = clearMonths.data

  return (
    <div className="space-y-3 border-t border-slate-100 pt-4">
      {done && !confirming && (
        <Alert tone="success">
          {done.months === 0
            ? 'Não havia meses para apagar.'
            : `${done.months} ${done.months === 1 ? 'mês apagado' : 'meses apagados'}, com ${done.entries} ${done.entries === 1 ? 'lançamento' : 'lançamentos'}`}
          {done.recurrences + done.installmentPlans > 0 &&
            `; ${done.recurrences} ${done.recurrences === 1 ? 'fixo' : 'fixos'} e ${done.installmentPlans} ${done.installmentPlans === 1 ? 'parcelamento' : 'parcelamentos'} também`}
          .
        </Alert>
      )}

      {!confirming ? (
        <Button
          type="button"
          variant="ghost"
          onClick={() => {
            clearMonths.reset()
            setConfirming(true)
          }}
          className="w-full text-red-700 hover:bg-red-50"
        >
          Apagar todos os meses
        </Button>
      ) : (
        <form onSubmit={handleClear} className="space-y-4 rounded-xl bg-red-50 p-4 ring-1 ring-red-200">
          <p className="text-sm text-red-900">
            Isso apaga <strong>todos os meses</strong> de “{workspace.name}”, com lançamentos, pagamentos, compras de cartão e anotações. O espaço, os grupos, as
            categorias, os cartões e quem participa continuam. Não dá para desfazer.
          </p>
          <label className="flex items-start gap-3 text-sm text-red-950">
            <input type="checkbox" checked={includeTemplates} onChange={(e) => setIncludeTemplates(e.target.checked)} className="mt-0.5 size-4 accent-red-700" />
            <span>
              Apagar também os fixos e parcelamentos cadastrados.{' '}
              <span className="text-red-800">Se ficarem, eles voltam a ser lançados nos meses que você abrir.</span>
            </span>
          </label>
          {clearMonths.error && <Alert>{clearMonths.error.message}</Alert>}
          <TextField label={`Digite “${workspace.name}” para confirmar`} autoComplete="off" value={confirmation} onChange={(e) => setConfirmation(e.target.value)} />
          <div className="flex flex-col gap-2 sm:flex-row-reverse">
            <Button type="submit" variant="danger" loading={clearMonths.isPending} disabled={confirmation.trim() !== workspace.name} className="w-full sm:flex-1">
              Apagar todos os meses
            </Button>
            <Button type="button" variant="secondary" onClick={close} className="w-full sm:flex-1">
              Cancelar
            </Button>
          </div>
        </form>
      )}
    </div>
  )
}
