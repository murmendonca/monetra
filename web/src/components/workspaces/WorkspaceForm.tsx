import { useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import { useClearWorkspaceMonths, useDeleteWorkspace, useRenameWorkspace } from '@/hooks/useWorkspaces'
import type { Workspace } from '@/models/workspace'

/** O que o dono escolheu no menu "⋯" do espaço. */
export type WorkspaceAction = 'rename' | 'clear' | 'delete'

interface Props {
  workspace: Workspace
  action: WorkspaceAction
  onDone: () => void
}

/** Ação do dono sobre um espaço: renomear, apagar todos os meses ou excluir (as duas últimas com confirmação pelo nome). */
export function WorkspaceForm({ workspace, action, onDone }: Props) {
  if (action === 'rename') return <RenameForm workspace={workspace} onDone={onDone} />
  if (action === 'clear') return <ClearMonthsForm workspace={workspace} onDone={onDone} />
  return <DeleteForm workspace={workspace} onDone={onDone} />
}

type FormProps = Omit<Props, 'action'>

function RenameForm({ workspace, onDone }: FormProps) {
  const renameWorkspace = useRenameWorkspace()
  const [name, setName] = useState(workspace.name)

  async function handleRename(e: FormEvent) {
    e.preventDefault()
    await renameWorkspace.mutateAsync({ id: workspace.id, name: name.trim() })
    onDone()
  }

  return (
    <form onSubmit={handleRename} className="space-y-4">
      {renameWorkspace.error && <Alert>{renameWorkspace.error.message}</Alert>}
      <TextField label="Nome do espaço" required maxLength={80} value={name} onChange={(e) => setName(e.target.value)} />
      <Button type="submit" loading={renameWorkspace.isPending} disabled={name.trim() === workspace.name} className="w-full">
        Salvar nome
      </Button>
    </form>
  )
}

/** Apaga todos os meses do espaço, mantendo o espaço, os grupos, as categorias, os cartões e quem participa. */
function ClearMonthsForm({ workspace, onDone }: FormProps) {
  const clearMonths = useClearWorkspaceMonths()
  const [confirmation, setConfirmation] = useState('')
  const [includeTemplates, setIncludeTemplates] = useState(true)

  async function handleClear(e: FormEvent) {
    e.preventDefault()
    await clearMonths.mutateAsync({ id: workspace.id, includeTemplates })
  }

  const done = clearMonths.data
  if (done)
    return (
      <div className="space-y-4">
        <Alert tone="success">
          {done.months === 0
            ? 'Não havia meses para apagar'
            : `${done.months} ${done.months === 1 ? 'mês apagado' : 'meses apagados'}, com ${done.entries} ${done.entries === 1 ? 'lançamento' : 'lançamentos'}`}
          {done.recurrences + done.installmentPlans > 0 &&
            `; ${done.recurrences} ${done.recurrences === 1 ? 'fixo' : 'fixos'} e ${done.installmentPlans} ${done.installmentPlans === 1 ? 'parcelamento' : 'parcelamentos'} também`}
          .
        </Alert>
        <Button type="button" onClick={onDone} className="w-full">
          Fechar
        </Button>
      </div>
    )

  return (
    <form onSubmit={handleClear} className="space-y-4">
      <p className="text-sm text-slate-700">
        Isso apaga <strong>todos os meses</strong> de “{workspace.name}”, com lançamentos, pagamentos, compras de cartão e anotações. O espaço, os grupos, as
        categorias, os cartões e quem participa continuam. <strong className="text-red-700">Não dá para desfazer.</strong>
      </p>
      <label className="flex items-start gap-3 rounded-xl bg-slate-50 p-3 text-sm text-slate-800 ring-1 ring-slate-200">
        <input type="checkbox" checked={includeTemplates} onChange={(e) => setIncludeTemplates(e.target.checked)} className="mt-0.5 size-4 accent-red-700" />
        <span>
          Apagar também os fixos e parcelamentos cadastrados.{' '}
          <span className="text-slate-500">Se ficarem, eles voltam a ser lançados nos meses que você abrir.</span>
        </span>
      </label>
      {clearMonths.error && <Alert>{clearMonths.error.message}</Alert>}
      <TextField label={`Digite “${workspace.name}” para confirmar`} autoComplete="off" value={confirmation} onChange={(e) => setConfirmation(e.target.value)} />
      <ConfirmButtons label="Apagar todos os meses" loading={clearMonths.isPending} disabled={confirmation.trim() !== workspace.name} onCancel={onDone} />
    </form>
  )
}

function DeleteForm({ workspace, onDone }: FormProps) {
  const deleteWorkspace = useDeleteWorkspace()
  const [confirmation, setConfirmation] = useState('')

  async function handleDelete(e: FormEvent) {
    e.preventDefault()
    await deleteWorkspace.mutateAsync(workspace.id)
    onDone()
  }

  return (
    <form onSubmit={handleDelete} className="space-y-4">
      <p className="text-sm text-slate-700">
        Isso apaga <strong>todos os dados</strong> de “{workspace.name}”: meses, lançamentos, cartões, fixos, parcelamentos, convites e o acesso de quem participa.{' '}
        <strong className="text-red-700">Não dá para desfazer.</strong>
      </p>
      {deleteWorkspace.error && <Alert>{deleteWorkspace.error.message}</Alert>}
      <TextField label={`Digite “${workspace.name}” para confirmar`} autoComplete="off" value={confirmation} onChange={(e) => setConfirmation(e.target.value)} />
      <ConfirmButtons label="Excluir definitivamente" loading={deleteWorkspace.isPending} disabled={confirmation.trim() !== workspace.name} onCancel={onDone} />
    </form>
  )
}

function ConfirmButtons({ label, loading, disabled, onCancel }: { label: string; loading: boolean; disabled: boolean; onCancel: () => void }) {
  return (
    <div className="flex flex-col gap-2 sm:flex-row-reverse">
      <Button type="submit" variant="danger" loading={loading} disabled={disabled} className="w-full sm:flex-1">
        {label}
      </Button>
      <Button type="button" variant="secondary" onClick={onCancel} className="w-full sm:flex-1">
        Cancelar
      </Button>
    </div>
  )
}
