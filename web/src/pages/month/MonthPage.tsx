import { useEffect, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useToast } from '@/hooks/useToast'
import { useCards } from '@/hooks/useCards'
import { monthService } from '@/services/monthService'
import { Navigate, useLocation, useParams } from 'react-router-dom'
import { useMonthSwipe, type MonthNavState } from '@/hooks/useMonthSwipe'
import { collapseOut, entryRow, expandIn, haptic } from '@/lib/motion'
import { BillDetail } from '@/components/month/BillDetail'
import { EntryForm, type EntrySubmission } from '@/components/month/EntryForm'
import { EntryList } from '@/components/month/EntryList'
import { MoveEntryDialog, type MoveTarget } from '@/components/month/MoveEntryDialog'
import { MonthNavigator } from '@/components/month/MonthNavigator'
import { MonthNotes } from '@/components/month/MonthNotes'
import { OpenMonthCard } from '@/components/month/OpenMonthCard'
import { EntryHistory } from '@/components/month/EntryHistory'
import { SummaryCards } from '@/components/month/SummaryCards'
import { UpcomingDue } from '@/components/month/UpcomingDue'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { PlusIcon, TrashIcon } from '@/components/ui/icons'
import { followingCopiesQuery, useFollowingCopies, useGroupActions, useGroups, useMonth, useMonthActions } from '@/hooks/useMonth'
import { useInstallmentPlans, useRecurrences, useTemplateActions } from '@/hooks/useTemplates'
import { SeriesInfo } from '@/components/month/SeriesInfo'
import { EndForm } from '@/components/templates/EndForm'
import type { InstallmentPlan, Recurrence } from '@/models/templates'
import { useCategories, useCategoryActions } from '@/hooks/useCategories'
import { useWorkspace } from '@/hooks/useWorkspace'
import { currentMonth, monthLabel, shiftMonth } from '@/lib/format'
import { likelyDuplicates, monthItems, type DuplicateOf } from '@/lib/duplicates'
import { useDuplicateDismissalActions, useDuplicateDismissals } from '@/hooks/useDuplicateDismissals'
import type { Entry, EntryInput, FollowingCopy, Group, MonthDetail, MonthSummary } from '@/models/month'

/** Exclusão que precisa perguntar "só este mês ou este e os próximos". */
type DeletingState = { entry: Entry; series: 'fixo' | 'parcelamento' | null; copies: FollowingCopy[] } | null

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
  const swipeProps = useMonthSwipe(year, month)
  // O mês novo entra pelo lado de onde veio (setas ou deslize); aberto de outro jeito, sobe de leve.
  const dir = (useLocation().state as MonthNavState)?.dir
  const enter = dir === 1 ? 'animate-from-right' : dir === -1 ? 'animate-from-left' : 'animate-rise'

  return (
    <div {...swipeProps} className={`${enter} touch-pan-y touch-pinch-zoom space-y-4 sm:space-y-5 ${canEdit ? 'pb-20 sm:pb-0' : ''}`}>
      {/* Com o mês aberto, o cabeçalho vem de OpenedMonth, que tem as ações (fechar, novo lançamento). */}
      {!view?.detail && <MonthHeader year={year} month={month} />}

      {isLoading && <MonthSkeleton />}
      {error && <Alert>{error.message}</Alert>}

      {view && !view.opened && <OpenMonthCard view={view} canEdit={canEdit} actions={actions} />}
      {view?.detail && <OpenedMonth detail={view.detail} groups={groups} canEdit={canEdit} actions={actions} />}
    </div>
  )
}

/** A página já rolou: a barra do mês ganha a linha de baixo para se separar do conteúdo que passa por trás. */
function useScrolled() {
  const [scrolled, setScrolled] = useState(() => typeof window !== 'undefined' && window.scrollY > 4)
  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 4)
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => window.removeEventListener('scroll', onScroll)
  }, [])
  return scrolled
}

/**
 * Barra do mês: troca de mês à esquerda e ações à direita. Acompanha a rolagem (no celular, logo abaixo do cabeçalho do app;
 * no desktop, no alto da tela), com o fundo indo de ponta a ponta e uma linha embaixo quando há conteúdo passando por trás.
 */
function MonthHeader({ year, month, children }: { year: number; month: number; children?: ReactNode }) {
  const scrolled = useScrolled()
  return (
    <div className="sticky top-[calc(3.75rem+1px)] z-[9] -mx-4 flex items-center justify-between gap-2 px-4 py-2 sm:py-2.5 lg:top-0 lg:-mx-8 lg:px-8 lg:py-3">
      {/* Fundo e linha passam das bordas da coluna (até a barra lateral, que fica por cima). */}
      <div aria-hidden="true" className="pointer-events-none absolute inset-y-0 -right-[100vmax] -left-[100vmax] -z-10 bg-slate-50/85 backdrop-blur-md" />
      <div
        aria-hidden="true"
        className={`pointer-events-none absolute -right-[100vmax] bottom-0 -left-[100vmax] h-px bg-slate-200 transition-opacity duration-200 ${scrolled ? 'opacity-100' : 'opacity-0'}`}
      />
      <MonthNavigator year={year} month={month} />
      {children && <div className="flex shrink-0 items-center gap-2">{children}</div>}
    </div>
  )
}

/** Mesma silhueta da tela pronta (resumo + lista), para a página não pular quando os dados chegam. */
function MonthSkeleton() {
  const block = 'animate-pulse rounded bg-slate-200/70'
  return (
    <div aria-busy="true" aria-label="Carregando o mês" className="space-y-4 sm:space-y-5">
      <div className="grid grid-cols-2 gap-2.5 sm:gap-3 lg:grid-cols-4">
        {[0, 1, 2, 3].map((i) => (
          <div key={i} className="space-y-2.5 rounded-xl bg-white p-3.5 ring-1 ring-slate-200/80 sm:p-4">
            <div className={`${block} h-3 w-20`} />
            <div className={`${block} h-6 w-28`} />
            <div className={`${block} h-2.5 w-16`} />
          </div>
        ))}
      </div>
      <div className="overflow-hidden rounded-xl bg-white ring-1 ring-slate-200/80">
        <div className="border-b border-slate-200 p-3">
          <div className={`${block} h-9 w-full lg:w-80`} />
        </div>
        {[0, 1, 2, 3, 4, 5].map((i) => (
          <div key={i} className="flex items-center gap-3 border-b border-slate-100 px-4 py-3.5 last:border-0">
            <div className="flex-1 space-y-2">
              <div className={`${block} h-3.5 w-40 max-w-full`} />
              <div className={`${block} h-2.5 w-24`} />
            </div>
            <div className={`${block} h-8 w-20`} />
          </div>
        ))}
      </div>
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

function OpenedMonth({ detail, groups, canEdit, actions }: { detail: MonthDetail; groups: Group[]; canEdit: boolean; actions: ReturnType<typeof useMonthActions> }) {
  const { active } = useWorkspace()
  const templates = useTemplateActions(active.id)
  const groupActions = useGroupActions(active.id)
  const { data: categories = [] } = useCategories(active.id)
  const { data: dismissals = [] } = useDuplicateDismissals(active.id)
  const dismissalActions = useDuplicateDismissalActions(active.id)
  const categoryActions = useCategoryActions(active.id)
  const [editor, setEditor] = useState<EditorState>(null)
  const toast = useToast()
  const { data: cards = [] } = useCards(active.id)
  const closingDays = new Map(cards.flatMap((c) => (c.closingDay ? [[c.id, c.closingDay] as const] : [])))
  const queryClient = useQueryClient()
  // Excluídos aguardando o "Desfazer": somem da tela na hora e só vão para a API quando o aviso expira.
  const [hidden, setHidden] = useState<ReadonlySet<number>>(new Set())
  const [history, setHistory] = useState<Entry | null>(null)
  const [deleting, setDeleting] = useState<DeletingState>(null)
  const [moving, setMoving] = useState<Entry | null>(null)
  const entries = detail.entries.filter((e) => !hidden.has(e.id))
  // Encerrar a série do lançamento aberto: abre por cima da gaveta de edição.
  const [ending, setEnding] = useState<{ kind: 'recurrence'; item: Recurrence } | { kind: 'plan'; item: InstallmentPlan } | null>(null)
  const recurrences = useRecurrences(active.id)
  const plans = useInstallmentPlans(active.id)
  // Avulso aberto para edição: as cópias dele nos meses seguintes, para perguntar se o novo valor vale para elas.
  const editingStandalone =
    canEdit && detail.closedAt === null && editor?.mode === 'edit' && !editor.entry.recurrenceId && !editor.entry.installmentPlanId && editor.entry.cardId === null
      ? editor.entry.id
      : null
  const followingCopies = useFollowingCopies(active.id, editingStandalone)
  const endMutation = ending?.kind === 'plan' ? templates.endPlan : templates.endRecurrence
  // Muda a cada "Salvar e adicionar outro" para o formulário voltar limpo.
  const [formKey, setFormKey] = useState(0)
  const closed = detail.closedAt !== null
  const readOnly = !canEdit || closed
  const busyEntryId = actions.setPaid.isPending ? (actions.setPaid.variables?.entryId ?? null) : null
  const saving = [actions.createEntry, actions.updateEntry, actions.addPurchase, templates.createRecurrence, templates.createPlan, templates.updateRecurrence, templates.updatePlan]
  const savingNow = saving.some((m) => m.isPending)
  const saveError = saving.find((m) => m.error)?.error?.message ?? actions.deleteEntry.error?.message

  function closeEditor() {
    setEditor(null)
    saving.forEach((m) => m.reset())
  }

  function handleSubmit(submission: EntrySubmission, keepOpen: boolean) {
    const done = {
      onSuccess: () => {
        if (keepOpen) setFormKey((k) => k + 1)
        else setEditor(null)
      },
    }
    const period = { startYear: detail.year, startMonth: detail.month }
    switch (submission.type) {
      case 'entry':
        if (editor?.mode === 'edit' && submission.planAmounts)
          return savePlanAmounts(editor.entry, submission.input, submission.scope, submission.planAmounts, done.onSuccess, submission.planTotal)
        if (editor?.mode === 'edit' && submission.scope === 'following') return saveFollowing(editor.entry, submission.input, done.onSuccess, submission.planTotal)
        if (editor?.mode === 'edit' && submission.planTotal) return saveWithPlanTotal(editor.entry, submission.input, submission.planTotal, done.onSuccess)
        if (editor?.mode === 'edit') return actions.updateEntry.mutate({ entryId: editor.entry.id, input: submission.input }, done)
        return actions.createEntry.mutate({ monthId: detail.id, input: { ...submission.input, paid: submission.paid } }, done)
      case 'recurrence':
        return templates.createRecurrence.mutate({ ...submission.input, ...period }, done)
      case 'plan':
        return templates.createPlan.mutate({ ...submission.input, firstYear: detail.year, firstMonth: detail.month }, done)
      case 'purchase':
        return actions.addPurchase.mutate(
          { entryId: submission.billId, input: submission.input },
          {
            onSuccess: () => {
              done.onSuccess()
              if (submission.input.replacesEntryId) toast({ message: `"${submission.input.description}" agora está na fatura, e o lançamento avulso saiu` })
            },
          },
        )
      case 'update-existing':
        return actions.updateEntry.mutate(
          { entryId: submission.entryId, input: submission.input },
          {
            onSuccess: () => {
              setEditor(null)
              toast({ message: `"${submission.input.description}" atualizado, sem lançar outro` })
            },
          },
        )
    }
  }

  /**
   * "Este e os próximos": salva este mês (mesmo se já pago) e depois o fixo/parcelamento, que atualiza
   * os meses seguintes ainda não pagos e vale para os que forem abertos depois.
   */
  async function saveFollowing(entry: Entry, input: EntryInput, onDone: () => void, totalInstallments?: number) {
    const from = { applyToPendingEntries: true, fromYear: detail.year, fromMonth: detail.month }
    const common = { groupId: input.groupId, description: input.description, dueDay: input.dueDay, notes: input.notes, categoryId: input.categoryId }
    try {
      await actions.updateEntry.mutateAsync({ entryId: entry.id, input })
      if (entry.recurrenceId) await templates.updateRecurrence.mutateAsync({ id: entry.recurrenceId, data: { ...common, amount: input.amount, ...from } })
      else if (entry.installmentPlanId)
        await templates.updatePlan.mutateAsync({ id: entry.installmentPlanId, data: { ...common, installmentAmount: input.amount, totalInstallments, ...from } })
      onDone()
    } catch {
      // O erro aparece no formulário pelo estado da mutation que falhou.
    }
  }

  /**
   * Parcela com "Valores diferentes por parcela": salva este mês e grava no parcelamento o valor de cada parcela (lista vazia
   * volta a ter um valor só, o desta parcela). As parcelas em aberto dos meses seguintes recebem o seu valor. Os outros dados
   * (nome, grupo…) só vão para o parcelamento em "este e os próximos".
   */
  async function savePlanAmounts(entry: Entry, input: EntryInput, scope: 'this' | 'following', installmentAmounts: number[], onDone: () => void, totalInstallments?: number) {
    const plan = plans.data?.find((p) => p.id === entry.installmentPlanId)
    if (!plan) return
    const following = scope === 'following'
    // Em "só este mês", começa no mês seguinte para não desfazer o que mudou neste lançamento.
    const from = following
      ? { fromYear: detail.year, fromMonth: detail.month }
      : (({ year, month }) => ({ fromYear: year, fromMonth: month }))(shiftMonth(detail.year, detail.month, 1))
    const data = following
      ? { groupId: input.groupId, description: input.description, dueDay: input.dueDay, notes: input.notes, categoryId: input.categoryId }
      : { groupId: plan.groupId, description: plan.description, dueDay: plan.dueDay, notes: plan.notes, categoryId: plan.categoryId }
    try {
      await actions.updateEntry.mutateAsync({ entryId: entry.id, input })
      await templates.updatePlan.mutateAsync({
        id: plan.id,
        data: { ...data, installmentAmount: input.amount, installmentAmounts, totalInstallments, applyToPendingEntries: true, ...from },
      })
      onDone()
    } catch {
      // O erro aparece no formulário pelo estado da mutation que falhou.
    }
  }

  /** "Só este mês" com o total de parcelas mudado: salva este mês e muda só o total do parcelamento (o resto dele fica como está). */
  async function saveWithPlanTotal(entry: Entry, input: EntryInput, totalInstallments: number, onDone: () => void) {
    const plan = plans.data?.find((p) => p.id === entry.installmentPlanId)
    if (!plan) return
    try {
      await actions.updateEntry.mutateAsync({ entryId: entry.id, input })
      await templates.updatePlan.mutateAsync({
        id: plan.id,
        data: {
          groupId: plan.groupId,
          description: plan.description,
          installmentAmount: plan.installmentAmount,
          dueDay: plan.dueDay,
          notes: plan.notes,
          categoryId: plan.categoryId,
          applyToPendingEntries: false,
          totalInstallments,
        },
      })
      onDone()
    } catch {
      // O erro aparece no formulário pelo estado da mutation que falhou.
    }
  }

  /** "Mudar de grupo": outro grupo (só este mês ou, num fixo/parcela, também os próximos) ou a fatura de um cartão. */
  function handleMove(entry: Entry, target: MoveTarget) {
    const done = (message: string) => () => {
      setMoving(null)
      toast({ message })
    }
    if (target.type === 'bill') {
      const bill = entries.find((e) => e.id === target.billId)
      return actions.addPurchase.mutate(
        {
          entryId: target.billId,
          input: { description: entry.description, amount: entry.amount, purchaseDate: null, installments: 1, categoryId: entry.categoryId, replacesEntryId: entry.id },
        },
        { onSuccess: done(`"${entry.description}" agora está na fatura ${bill?.description ?? ''}`.trim()) },
      )
    }
    const groupName = groups.find((g) => g.id === target.groupId)?.name ?? ''
    const input: EntryInput = {
      groupId: target.groupId,
      description: entry.description,
      amount: entry.amount,
      dueDay: entry.dueDay,
      notes: entry.notes,
      categoryId: entry.categoryId,
    }
    actions.updateEntry.mutate({ entryId: entry.id, input }, { onSuccess: done(`"${entry.description}" foi para ${groupName} daqui em diante`) })
  }

  /**
   * Fixo, parcela ou avulso que se repete nos próximos meses: pergunta antes até onde excluir.
   * O resto (e faturas de cartão) sai direto, com "Desfazer".
   */
  async function handleDelete(entry: Entry) {
    setEditor(null)
    const series = entry.recurrenceId ? 'fixo' : entry.installmentPlanId ? 'parcelamento' : null
    if (series) return setDeleting({ entry, series, copies: [] })
    if (entry.cardId !== null) return removeEntry(entry, false)
    const copies = await queryClient.fetchQuery(followingCopiesQuery(active.id, entry.id)).catch(() => [])
    if (copies.length > 0) return setDeleting({ entry, series: null, copies })
    removeEntry(entry, false)
  }

  function removeEntry(entry: Entry, includeFollowing: boolean) {
    setDeleting(null)
    const workspaceId = active.id
    const restore = () => {
      setHidden((current) => {
        const next = new Set(current)
        next.delete(entry.id)
        return next
      })
      requestAnimationFrame(() => expandIn(entryRow(entry.id)))
    }
    // A linha encolhe e some antes de sair da lista; o aviso com "Desfazer" aparece na hora.
    void collapseOut(entryRow(entry.id)).then(() => setHidden((current) => new Set(current).add(entry.id)))
    toast({
      message: includeFollowing ? `"${entry.description}" excluído deste mês em diante` : `"${entry.description}" excluído`,
      action: { label: 'Desfazer', onClick: restore },
      // Chama o serviço direto (e não a mutation da tela): precisa funcionar mesmo se a pessoa já saiu do mês.
      onExpire: () =>
        monthService
          .deleteEntry(workspaceId, entry.id, includeFollowing)
          .then(() => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] }))
          .catch((err: Error) => {
            restore()
            toast({ message: `Não deu para excluir "${entry.description}": ${err.message}` })
          }),
    })
  }

  function togglePaid(entry: Entry) {
    const paid = entry.status !== 'Paid'
    const income = entry.kind === 'Income'
    // Um toque curto de vibração ao pagar (Android), como nos apps de banco.
    if (paid) haptic(12)
    actions.setPaid.mutate(
      { entryId: entry.id, paid },
      {
        onSuccess: () =>
          toast({
            message: paid ? `"${entry.description}" ${income ? 'recebido' : 'pago'}` : `"${entry.description}" voltou a ficar em aberto`,
            action: { label: 'Desfazer', onClick: () => actions.setPaid.mutate({ entryId: entry.id, paid: !paid }) },
          }),
      },
    )
  }

  async function payAll(items: Entry[]) {
    const income = items[0]?.kind === 'Income'
    haptic(12)
    try {
      await Promise.all(items.map((e) => actions.setPaid.mutateAsync({ entryId: e.id, paid: true })))
      toast({
        message: `${items.length} ${income ? 'entradas recebidas' : 'contas pagas'}`,
        action: { label: 'Desfazer', onClick: () => items.forEach((e) => actions.setPaid.mutate({ entryId: e.id, paid: false })) },
      })
    } catch {
      // O erro aparece no alerta do topo pelo estado da mutation.
    }
  }

  function openEntry(entry: Entry) {
    if (entry.cardId) setEditor({ mode: 'bill', entryId: entry.id })
    else if (!readOnly) setEditor({ mode: 'edit', entry })
  }

  // Lançamentos e compras das faturas do mês: base do aviso de possível repetição (no formulário e na lista).
  const items = monthItems(entries, (id) => groups.find((g) => g.id === id)?.name ?? 'Sem grupo')
  const duplicates = likelyDuplicates(items, new Set(dismissals.map((d) => d.key)))

  /** "Não é repetido": a etiqueta some dos dois lançamentos, neste e nos próximos meses. */
  function dismissDuplicate(entry: Entry, duplicate: DuplicateOf) {
    dismissalActions.dismiss.mutate(duplicate.key, {
      onSuccess: (saved) =>
        toast({
          message: `"${entry.description}" não é mais marcado como repetido`,
          action: { label: 'Desfazer', onClick: () => dismissalActions.undo.mutate(saved.id) },
        }),
      onError: (err) => toast({ message: `Não deu para marcar: ${err.message}` }),
    })
  }

  const actionError = actions.setPaid.error ?? actions.deleteEntry.error ?? actions.setClosed.error

  function openCreate(groupId?: number) {
    saving.forEach((m) => m.reset())
    setEditor({ mode: 'create', groupId })
  }

  return (
    <>
      <MonthHeader year={detail.year} month={detail.month}>
        {canEdit && <CloseMonthButton detail={detail} actions={actions} />}
        {/* No celular quem lança é o botão flutuante, ao alcance do polegar. */}
        {!readOnly && (
          <span className="hidden sm:contents">
            <Button onClick={() => openCreate()}>
              <PlusIcon className="size-4" /> Novo lançamento
            </Button>
          </span>
        )}
      </MonthHeader>

      {closed && <Alert tone="info">Mês fechado: reabra para fazer alterações.</Alert>}
      {actionError && <Alert>{actionError.message}</Alert>}

      <SummaryCards
        summary={withoutHidden(
          detail.summary,
          detail.entries.filter((e) => hidden.has(e.id)),
        )}
      />

      {/* A coluna lateral só aparece em telas bem largas: antes disso a tabela precisa de toda a largura. */}
      <div className="grid grid-cols-1 items-start gap-5 xl:grid-cols-[minmax(0,1fr)_18rem]">
        <EntryList
          groups={groups}
          categories={categories}
          entries={entries}
          readOnly={readOnly}
          busyEntryId={busyEntryId}
          onTogglePaid={togglePaid}
          onPayAll={payAll}
          onEdit={openEntry}
          onMove={
            readOnly
              ? undefined
              : (entry) => {
                  saving.forEach((m) => m.reset())
                  setMoving(entry)
                }
          }
          duplicates={duplicates}
          onDismissDuplicate={readOnly ? undefined : dismissDuplicate}
          onDelete={handleDelete}
          onHistory={setHistory}
          onAdd={openCreate}
        />

        <div className="grid gap-5 md:grid-cols-2 xl:sticky xl:top-[5.5rem] xl:grid-cols-1">
          <UpcomingDue entries={entries} readOnly={readOnly} onOpen={openEntry} />
          <MonthNotes monthId={detail.id} notes={detail.notes} readOnly={readOnly} actions={actions} />
        </div>
      </div>

      <Dialog
        variant="drawer"
        open={editor?.mode === 'bill'}
        title={`Fatura ${detail.entries.find((e) => editor?.mode === 'bill' && e.id === editor.entryId)?.description ?? ''}`}
        onClose={() => setEditor(null)}
      >
        {editor?.mode === 'bill' &&
          (() => {
            const bill = detail.entries.find((e) => e.id === editor.entryId)
            return bill ? (
              <BillDetail
                bill={bill}
                categories={categories}
                readOnly={readOnly}
                actions={actions}
                onDelete={() => handleDelete(bill)}
                monthItems={items}
                onOpenExisting={(existing) => {
                  actions.addPurchase.reset()
                  openEntry(existing)
                }}
              />
            ) : null
          })()}
      </Dialog>

      <Dialog
        variant="drawer"
        open={editor?.mode === 'create' || editor?.mode === 'edit'}
        title={editor?.mode === 'edit' ? 'Editar lançamento' : 'Novo lançamento'}
        onClose={closeEditor}
        footer={
          <>
            {editor?.mode === 'edit' && (
              <Button
                type="button"
                variant="danger-ghost"
                loading={actions.deleteEntry.isPending}
                onClick={() => handleDelete(editor.entry)}
                aria-label={`Excluir ${editor.entry.description}`}
              >
                <TrashIcon className="size-4" /> Excluir
              </Button>
            )}
            {editor?.mode === 'create' && (
              <Button type="submit" form="entry-form" data-keep="true" variant="secondary" disabled={savingNow} className="flex-1">
                Salvar e adicionar outro
              </Button>
            )}
            <Button type="submit" form="entry-form" loading={savingNow} className="flex-1">
              {editor?.mode === 'edit' ? 'Salvar alterações' : 'Salvar'}
            </Button>
          </>
        }
      >
        <EntryForm
          key={`${editor?.mode === 'edit' ? editor.entry.id : 'new'}-${formKey}`}
          formId="entry-form"
          year={detail.year}
          month={detail.month}
          groups={groups}
          bills={entries.filter((e) => e.cardId !== null)}
          closingDays={closingDays}
          suggestions={[...new Set(detail.entries.map((e) => e.description))]}
          entry={editor?.mode === 'edit' ? editor.entry : undefined}
          defaultGroupId={editor?.mode === 'create' ? editor.groupId : undefined}
          error={saveError}
          onSubmit={handleSubmit}
          onCreateGroup={(name, kind) => groupActions.create.mutateAsync({ name, kind })}
          categories={categories}
          onCreateCategory={(name) => categoryActions.create.mutateAsync(name)}
          followingCopies={followingCopies.data}
          plan={editor?.mode === 'edit' && editor.entry.installmentPlanId ? plans.data?.find((p) => p.id === editor.entry.installmentPlanId) : undefined}
          monthItems={items}
          onOpenExisting={(existing) => {
            saving.forEach((m) => m.reset())
            openEntry(existing)
          }}
          series={
            editor?.mode === 'edit' && (editor.entry.recurrenceId || editor.entry.installmentPlanId) ? (
              <SeriesInfo
                entry={editor.entry}
                recurrences={recurrences.data}
                plans={plans.data}
                readOnly={readOnly}
                onEndRecurrence={(item) => {
                  templates.endRecurrence.reset()
                  setEnding({ kind: 'recurrence', item })
                }}
                onEndPlan={(item) => {
                  templates.endPlan.reset()
                  setEnding({ kind: 'plan', item })
                }}
              />
            ) : undefined
          }
        />
      </Dialog>

      <Dialog open={moving !== null} title="Mudar de grupo" onClose={() => setMoving(null)}>
        {moving && (
          <MoveEntryDialog
            entry={moving}
            groups={groups}
            bills={entries.filter((e) => e.cardId !== null)}
            busy={savingNow}
            error={saveError}
            onMove={(target) => handleMove(moving, target)}
          />
        )}
      </Dialog>

      <Dialog open={deleting !== null} title={deleting ? `Excluir “${deleting.entry.description}”` : ''} onClose={() => setDeleting(null)}>
        {deleting && (
          <div className="space-y-4">
            <p className="text-sm text-slate-600">
              {deleting.series
                ? `Este lançamento é um ${deleting.series}. Excluir só ${monthLabel(detail.year, detail.month).toLowerCase()} ou também os próximos meses?`
                : `“${deleting.entry.description}” também está em ${deleting.copies.length === 1 ? 'mais 1 mês' : `mais ${deleting.copies.length} meses`} em aberto. Excluir só deste mês ou também dos próximos?`}
            </p>
            <p className="text-xs text-slate-500">
              {deleting.series
                ? `“Este e os próximos” encerra o ${deleting.series} e tira dos meses seguintes o que ainda não foi pago.`
                : '“Este e os próximos” tira dos meses seguintes o que ainda não foi pago.'}{' '}
              Meses anteriores e fechados não mudam.
            </p>
            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
              <Button variant="secondary" onClick={() => removeEntry(deleting.entry, false)}>
                Só este mês
              </Button>
              <Button variant="danger" onClick={() => removeEntry(deleting.entry, true)}>
                <TrashIcon className="size-4" /> Este e os próximos
              </Button>
            </div>
          </div>
        )}
      </Dialog>

      <Dialog open={ending !== null} title={ending?.kind === 'plan' ? 'Quitar parcelamento antes' : 'Encerrar fixo mensal'} onClose={() => setEnding(null)}>
        {ending && (
          <EndForm
            description={ending.item.description}
            explanation={
              ending.kind === 'plan'
                ? 'as parcelas param depois do mês escolhido. Parcelas não pagas dos meses seguintes já abertos são removidas.'
                : 'deixa de ser lançado depois do mês escolhido. Lançamentos não pagos dos meses seguintes já abertos são removidos.'
            }
            defaultMonth={{ year: detail.year, month: detail.month }}
            submitting={endMutation.isPending}
            error={endMutation.error?.message}
            onSubmit={(year, month) =>
              endMutation.mutate(
                { id: ending.item.id, year, month },
                {
                  onSuccess: () => {
                    setEnding(null)
                    setEditor(null)
                  },
                },
              )
            }
          />
        )}
      </Dialog>

      <EntryHistory workspaceId={active.id} entry={history} onClose={() => setHistory(null)} />
    </>
  )
}

/** Tira do resumo os lançamentos excluídos que ainda estão no prazo do "Desfazer", para os números já baterem com a lista. */
function withoutHidden(summary: MonthSummary, removed: Entry[]): MonthSummary {
  if (removed.length === 0) return summary
  const next = { ...summary }
  for (const e of removed) {
    const paid = e.status === 'Paid'
    if (e.kind === 'Income') {
      next.totalIncome -= e.amount
      if (paid) next.receivedIncome -= e.amount
    } else if (e.kind === 'Reserve') {
      next.totalReserve -= e.amount
      if (paid) next.savedReserve -= e.amount
    } else {
      next.totalExpense -= e.amount
      if (paid) next.paidExpense -= e.amount
      else next.pendingExpense -= e.amount
      if (e.status === 'Overdue') {
        next.overdueExpense -= e.amount
        next.overdueCount -= 1
      }
    }
  }
  next.balance = next.totalIncome - next.totalExpense - next.totalReserve
  return next
}
