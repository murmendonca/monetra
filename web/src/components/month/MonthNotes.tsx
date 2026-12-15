import { useId, useState, type FormEvent } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { Dialog } from '@/components/ui/Dialog'
import { PencilIcon, PlusIcon, TrashIcon } from '@/components/ui/icons'
import { TextField } from '@/components/ui/TextField'
import type { MonthActions } from '@/hooks/useMonth'
import type { MonthNote } from '@/models/month'

interface MonthNotesProps {
  monthId: number
  notes: MonthNote[]
  readOnly: boolean
  actions: MonthActions
}

type Editing = { note?: MonthNote } | null

/** Anotações do mês: várias por mês, cada uma com título opcional, com Editar e Excluir sempre à vista. */
export function MonthNotes({ monthId, notes, readOnly, actions }: MonthNotesProps) {
  const [editing, setEditing] = useState<Editing>(null)
  const [deleting, setDeleting] = useState<MonthNote | null>(null)

  function open(note?: MonthNote) {
    actions.saveNote.reset()
    actions.deleteNote.reset()
    setEditing({ note })
  }

  function askDelete(note: MonthNote) {
    actions.deleteNote.reset()
    setDeleting(note)
  }

  return (
    <section aria-labelledby="month-notes-title" className="overflow-hidden rounded-xl bg-white ring-1 ring-slate-200/80">
      <header className="flex min-h-14 items-center justify-between gap-3 border-b border-slate-100 py-2 pr-2 pl-4">
        <h2 id="month-notes-title" className="font-semibold text-slate-900">
          Anotações {notes.length > 0 && <span className="font-normal text-slate-400 tabular-nums">{notes.length}</span>}
        </h2>
        {!readOnly && (
          <button onClick={() => open()} className="flex min-h-11 shrink-0 items-center gap-1.5 rounded-lg px-3 text-sm font-semibold text-brand-700 hover:bg-brand-50">
            <PlusIcon className="size-4" /> Nova
          </button>
        )}
      </header>

      {notes.length === 0 ? (
        <p className="px-4 py-5 text-sm text-slate-500">{readOnly ? 'Nenhuma anotação neste mês.' : 'Lembretes, simulações, combinados: cada assunto numa anotação.'}</p>
      ) : (
        // Cada anotação como um bilhete amarelo, como um post-it colado no mês.
        <ul className="space-y-2 p-3">
          {notes.map((note) => (
            <li key={note.id} className="rounded-lg border border-amber-200 bg-amber-50">
              <button
                onClick={() => open(note)}
                disabled={readOnly}
                className="block w-full rounded-t-lg px-3 pt-2.5 pb-2 text-left transition-colors enabled:hover:bg-amber-100/60 disabled:cursor-default"
              >
                {note.title && <span className="block truncate text-sm font-semibold text-slate-900">{note.title}</span>}
                <span className={`line-clamp-4 whitespace-pre-line text-sm leading-relaxed ${note.title ? 'mt-0.5 text-slate-700' : 'text-slate-800'}`}>{note.content}</span>
              </button>
              {!readOnly && (
                <div className="flex justify-end gap-1 border-t border-amber-200/70 px-1.5 py-1">
                  <button
                    onClick={() => open(note)}
                    aria-label={`Editar anotação ${note.title ?? ''}`.trim()}
                    className="flex min-h-9 items-center gap-1.5 rounded-md px-2.5 text-xs font-semibold text-amber-900 hover:bg-amber-100"
                  >
                    <PencilIcon className="size-3.5" /> Editar
                  </button>
                  <button
                    onClick={() => askDelete(note)}
                    aria-label={`Excluir anotação ${note.title ?? ''}`.trim()}
                    className="flex min-h-9 items-center gap-1.5 rounded-md px-2.5 text-xs font-semibold text-red-700 hover:bg-red-50"
                  >
                    <TrashIcon className="size-3.5" /> Excluir
                  </button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}

      <Dialog open={editing !== null} title={editing?.note ? 'Editar anotação' : 'Nova anotação'} onClose={() => setEditing(null)}>
        {editing && (
          <NoteForm
            note={editing.note}
            saving={actions.saveNote.isPending}
            deleting={actions.deleteNote.isPending}
            error={actions.saveNote.error?.message ?? actions.deleteNote.error?.message}
            onSave={(input) => actions.saveNote.mutate({ monthId, noteId: editing.note?.id, input }, { onSuccess: () => setEditing(null) })}
            onDelete={
              editing.note
                ? () => {
                    const note = editing.note!
                    setEditing(null)
                    askDelete(note)
                  }
                : undefined
            }
          />
        )}
      </Dialog>

      <ConfirmDialog
        open={deleting !== null}
        title="Excluir anotação"
        confirmLabel="Excluir"
        busy={actions.deleteNote.isPending}
        error={actions.deleteNote.error?.message}
        onClose={() => setDeleting(null)}
        onConfirm={() => deleting && actions.deleteNote.mutate({ monthId, noteId: deleting.id }, { onSuccess: () => setDeleting(null) })}
      >
        {deleting?.title ? (
          <>
            A anotação <strong className="font-semibold text-slate-900">{deleting.title}</strong> sai deste mês. Não dá para desfazer.
          </>
        ) : (
          'Esta anotação sai deste mês. Não dá para desfazer.'
        )}
      </ConfirmDialog>
    </section>
  )
}

function NoteForm({
  note,
  saving,
  deleting,
  error,
  onSave,
  onDelete,
}: {
  note?: MonthNote
  saving: boolean
  deleting: boolean
  error?: string
  onSave: (input: { title: string | null; content: string }) => void
  onDelete?: () => void
}) {
  const contentId = useId()
  const [title, setTitle] = useState(note?.title ?? '')
  const [content, setContent] = useState(note?.content ?? '')

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    onSave({ title: title.trim() || null, content: content.trim() })
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {error && <Alert>{error}</Alert>}
      <TextField label="Título (opcional)" maxLength={120} value={title} onChange={(e) => setTitle(e.target.value)} placeholder="Ex.: Simulação do carro" />
      <div>
        <label htmlFor={contentId} className="mb-1 block text-sm font-medium text-slate-700">
          Anotação
        </label>
        <textarea
          id={contentId}
          required
          autoFocus={!note}
          maxLength={4000}
          rows={6}
          value={content}
          onChange={(e) => setContent(e.target.value)}
          className="block w-full resize-y rounded-lg border border-slate-300 p-3 text-base leading-relaxed placeholder:text-slate-400 focus:border-brand-600 focus:outline-none focus:ring-2 focus:ring-brand-600/30"
        />
      </div>
      <Button type="submit" loading={saving} disabled={content.trim() === ''} className="w-full">
        {note ? 'Salvar anotação' : 'Adicionar anotação'}
      </Button>
      {onDelete && (
        <Button type="button" variant="ghost" loading={deleting} onClick={onDelete} className="w-full text-red-700 hover:bg-red-50">
          Excluir anotação
        </Button>
      )}
    </form>
  )
}
