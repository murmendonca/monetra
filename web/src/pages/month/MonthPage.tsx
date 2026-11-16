import { useState } from 'react'
import { Navigate, useParams } from 'react-router-dom'
import { BillDetail } from '@/components/month/BillDetail'
import { EntryForm } from '@/components/month/EntryForm'
import { EntryList } from '@/components/month/EntryList'
import { MonthNavigator } from '@/components/month/MonthNavigator'
import { NotesCard } from '@/components/month/NotesCard'
import { OpenMonthCard } from '@/components/month/OpenMonthCard'
import { SummaryCards } from '@/components/month/SummaryCards'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { useGroups, useMonth, useMonthActions } from '@/hooks/useMonth'
import { useWorkspace } from '@/hooks/useWorkspace'
import { currentMonth } from '@/lib/format'
import type { Entry, Group, MonthDetail } from '@/models/month'

type EditorState = { mode: 'create'; groupId?: number } | { mode: 'edit'; entry: Entry } | { mode: 'bill'; entryId: number } | null

export function CurrentMonthRedirect() {
  const { year, month } = currentMonth()
  return <Navigate to={`/mes/${year}/${month}`} replace />
}

export function MonthPage() {
  const params = useParams()
  const year = Number(params.year)
  const month = Number(params.month)
  const valid = Number.isInteger(year) && Number.isInteger(month) && month >= 1 && month <= 12 && year >= 2000 && year <= 2100

  if (!valid) return <CurrentMonthRedirect />
  return <MonthContent key={`${year}-${month}`} year={year} month={month} />
}

function MonthContent({ year, month }: { year: number; month: number }) {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { data: view, isLoading, error } = useMonth(active.id, year, month)
  const { data: groups = [] } = useGroups(active.id)
  const actions = useMonthActions(active.id, year, month)

  return (
    <div className="space-y-4 sm:space-y-5">
      <div className="flex items-center justify-between gap-2">
        <MonthNavigator year={year} month={month} />
        {view?.detail && canEdit && <CloseMonthButton detail={view.detail} actions={actions} />}
      </div>

      {isLoading && <p className="text-sm text-slate-500">Carregando…</p>}
      {error && <Alert>{error.message}</Alert>}

      {view && !view.opened && <OpenMonthCard view={view} canEdit={canEdit} actions={actions} />}
      {view?.detail && <OpenedMonth detail={view.detail} groups={groups} canEdit={canEdit} actions={actions} />}
    </div>
  )
}

function CloseMonthButton({ detail, actions }: { detail: MonthDetail; actions: ReturnType<typeof useMonthActions> }) {
  const closed = detail.closedAt !== null
  return (
    <Button
      variant="secondary"
      className="px-3"
      aria-label={closed ? 'Reabrir mês' : 'Fechar mês'}
      loading={actions.setClosed.isPending}
      onClick={() => actions.setClosed.mutate({ monthId: detail.id, closed: !closed })}
    >
      <span className="sm:hidden">{closed ? 'Reabrir' : 'Fechar'}</span>
      <span className="hidden sm:inline">{closed ? 'Reabrir mês' : 'Fechar mês'}</span>
    </Button>
  )
}

function OpenedMonth({
  detail,
  groups,
  canEdit,
  actions,
}: {
  detail: MonthDetail
  groups: Group[]
  canEdit: boolean
  actions: ReturnType<typeof useMonthActions>
}) {
  const [editor, setEditor] = useState<EditorState>(null)
  const closed = detail.closedAt !== null
  const readOnly = !canEdit || closed
  const mutation = editor?.mode === 'edit' ? actions.updateEntry : actions.createEntry
  const busyEntryId = actions.setPaid.isPending ? (actions.setPaid.variables?.entryId ?? null) : null

  function handleSubmit(input: Parameters<typeof actions.updateEntry.mutate>[0]['input'], paid: boolean) {
    const done = { onSuccess: () => setEditor(null) }
    if (editor?.mode === 'edit') actions.updateEntry.mutate({ entryId: editor.entry.id, input }, done)
    else actions.createEntry.mutate({ monthId: detail.id, input: { ...input, paid } }, done)
  }

  function handleDelete(entry: Entry) {
    if (window.confirm(`Excluir "${entry.description}"?`))
      actions.deleteEntry.mutate(entry.id, { onSuccess: () => setEditor(null) })
  }

  const actionError = actions.setPaid.error ?? actions.deleteEntry.error ?? actions.setClosed.error

  return (
    <>
      {closed && <Alert tone="info">Mês fechado: reabra para fazer alterações.</Alert>}
      {actionError && <Alert>{actionError.message}</Alert>}

      <SummaryCards summary={detail.summary} />

      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-[minmax(0,1fr)_20rem]">
        <EntryList
          groups={groups}
          entries={detail.entries}
          readOnly={readOnly}
          busyEntryId={busyEntryId}
          onTogglePaid={(entry) => actions.setPaid.mutate({ entryId: entry.id, paid: entry.status !== 'Paid' })}
          onEdit={(entry) => setEditor(entry.cardId ? { mode: 'bill', entryId: entry.id } : { mode: 'edit', entry })}
          onAdd={(groupId) => {
            actions.createEntry.reset()
            setEditor({ mode: 'create', groupId })
          }}
        />

        <div className="lg:sticky lg:top-28">
          <NotesCard
            key={detail.notes ?? ''}
            notes={detail.notes}
            readOnly={readOnly}
            saving={actions.updateNotes.isPending}
            onSave={(notes) => actions.updateNotes.mutate({ monthId: detail.id, notes })}
          />
        </div>
      </div>

      <Dialog
        open={editor?.mode === 'bill'}
        title={`Fatura ${detail.entries.find((e) => editor?.mode === 'bill' && e.id === editor.entryId)?.description ?? ''}`}
        onClose={() => setEditor(null)}
      >
        {editor?.mode === 'bill' &&
          (() => {
            const bill = detail.entries.find((e) => e.id === editor.entryId)
            return bill ? <BillDetail bill={bill} readOnly={readOnly} actions={actions} onDelete={() => handleDelete(bill)} /> : null
          })()}
      </Dialog>

      <Dialog
        open={editor?.mode === 'create' || editor?.mode === 'edit'}
        title={editor?.mode === 'edit' ? 'Editar lançamento' : 'Novo lançamento'}
        onClose={() => {
          setEditor(null)
          mutation.reset()
        }}
      >
        <EntryForm
          groups={groups}
          entry={editor?.mode === 'edit' ? editor.entry : undefined}
          defaultGroupId={editor?.mode === 'create' ? editor.groupId : undefined}
          submitting={mutation.isPending}
          error={mutation.error?.message ?? actions.deleteEntry.error?.message}
          onSubmit={handleSubmit}
          deleting={actions.deleteEntry.isPending}
          onDelete={editor?.mode === 'edit' ? () => handleDelete(editor.entry) : undefined}
        />
      </Dialog>
    </>
  )
}
