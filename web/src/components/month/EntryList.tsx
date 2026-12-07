import { useRef, useState, type KeyboardEvent, type MouseEvent, type PointerEvent } from 'react'
import { ActionMenu, type MenuAction } from '@/components/ui/ActionMenu'
import { CheckIcon, PencilIcon, PlusIcon, ReceiptIcon, SearchIcon, HistoryIcon, TrashIcon, MoveIcon } from '@/components/ui/icons'
import { daysBetween, formatCurrency, formatDayMonth, todayIso } from '@/lib/format'
import { GroupDot } from '@/components/ui/GroupDot'
import type { Category, Entry, Group } from '@/models/month'
import type { DuplicateOf } from '@/lib/duplicates'

type Filter = 'all' | 'open' | 'overdue' | 'paid'
type GroupBy = 'group' | 'due'

interface EntryListProps {
  groups: Group[]
  categories: Category[]
  entries: Entry[]
  readOnly: boolean
  busyEntryId: number | null
  onTogglePaid: (entry: Entry) => void
  /** Marca como pagos/recebidos todos os em aberto de um grupo. */
  onPayAll: (entries: Entry[]) => Promise<void>
  onEdit: (entry: Entry) => void
  onDelete: (entry: Entry) => void
  onHistory: (entry: Entry) => void
  /** "Mudar de grupo": outro grupo ou a fatura de um cartão. */
  onMove?: (entry: Entry) => void
  onAdd: (groupId?: number) => void
  /** Possíveis repetidos no mês: entryId → o outro ("Netflix · Fatura Nubank") e a chave do par. */
  duplicates?: Map<number, DuplicateOf>
  /** "Não é repetido": deixa de marcar o par. */
  onDismissDuplicate?: (entry: Entry, duplicate: DuplicateOf) => void
}

interface Section {
  key: string
  title: string
  tone?: 'danger'
  /** Grupo do cadastro: só nesse modo a seção ganha "Adicionar em …" e o resumo de quanto falta. */
  group?: Group
  all: Entry[]
  items: Entry[]
}

const filterMatches: Record<Filter, (e: Entry) => boolean> = {
  all: () => true,
  open: (e) => e.status !== 'Paid',
  overdue: (e) => e.status === 'Overdue',
  paid: (e) => e.status === 'Paid',
}

const filterOptions: [Filter, string][] = [
  ['all', 'Todos'],
  ['open', 'A pagar'],
  ['overdue', 'Atrasados'],
  ['paid', 'Pagos'],
]

const groupByKey = 'monetra.month.groupBy'

function readGroupBy(): GroupBy {
  try {
    return localStorage.getItem(groupByKey) === 'due' ? 'due' : 'group'
  } catch {
    return 'group'
  }
}

function writeGroupBy(value: GroupBy) {
  try {
    localStorage.setItem(groupByKey, value)
  } catch {
    // Sem armazenamento (aba privada): só não lembra a escolha.
  }
}

const groupTabKey = 'monetra.month.groupTab'

/** Aba de grupo escolhida, lembrada ao trocar de mês (um grupo que não existe mais volta para "Tudo"). */
function readGroupTab(): number | null {
  try {
    const value = Number(localStorage.getItem(groupTabKey))
    return Number.isInteger(value) && value > 0 ? value : null
  } catch {
    return null
  }
}

function writeGroupTab(value: number | null) {
  try {
    if (value === null) localStorage.removeItem(groupTabKey)
    else localStorage.setItem(groupTabKey, String(value))
  } catch {
    // Sem armazenamento (aba privada): só não lembra a escolha.
  }
}

/** Ignora maiúsculas e acentos: "agua" encontra "Água". */
function normalize(text: string) {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase()
}

const sum = (list: Entry[]) => list.reduce((total, e) => total + e.amount, 0)
const byDue = (a: Entry, b: Entry) => (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999') || a.description.localeCompare(b.description)

type Situation = { label: string; tone: 'paid' | 'overdue' | 'soon' | 'open' }

function situation(entry: Entry, today: string): Situation {
  const income = entry.kind === 'Income'
  if (entry.status === 'Paid') return { label: income ? 'Recebido' : 'Pago', tone: 'paid' }
  if (entry.status === 'Overdue') return { label: 'Atrasado', tone: 'overdue' }
  const days = entry.dueDate ? daysBetween(today, entry.dueDate) : null
  if (days === 0) return { label: income ? 'Entra hoje' : 'Vence hoje', tone: 'soon' }
  if (days === 1) return { label: income ? 'Entra amanhã' : 'Vence amanhã', tone: 'soon' }
  return { label: income ? 'A receber' : 'A pagar', tone: 'open' }
}

const situationClass: Record<Situation['tone'], string> = {
  paid: 'bg-emerald-50 text-emerald-700',
  overdue: 'bg-red-50 text-red-700',
  soon: 'bg-amber-50 text-amber-800',
  open: 'bg-slate-100 text-slate-600',
}

/** Segunda linha da descrição: só o contexto (o vencimento e a situação já têm coluna própria no desktop). */
function context(entry: Entry, groupName: string | null) {
  const parts: string[] = []
  if (groupName) parts.push(groupName)
  if (entry.cardId) parts.push(entry.purchases.length > 0 ? `${entry.purchases.length} compra(s)` : 'sem compras detalhadas')
  if (entry.undetailedAmount) parts.push(`faltam ${formatCurrency(entry.undetailedAmount)}`)
  if (entry.paidOn) parts.push(`${entry.kind === 'Income' ? 'recebido' : 'pago'} em ${formatDayMonth(entry.paidOn)}`)
  if (entry.notes) parts.push(entry.notes)
  return parts.join(' · ')
}

// Colunas do desktop: descrição | vencimento | situação | valor | ações. Cabeçalho e linhas usam a mesma grade; os dados ocupam as 4 primeiras via subgrid.
const columns = 'md:grid md:grid-cols-[minmax(0,1fr)_5rem_7.5rem_7.5rem_9.5rem] md:items-center'

export function EntryList({
  groups,
  categories,
  entries: monthEntries,
  readOnly,
  busyEntryId,
  onTogglePaid,
  onPayAll,
  onEdit,
  onDelete,
  onHistory,
  onMove,
  onAdd,
  duplicates,
  onDismissDuplicate,
}: EntryListProps) {
  const [filter, setFilter] = useState<Filter>('all')
  const [groupBy, setGroupByState] = useState<GroupBy>(readGroupBy)
  const [query, setQuery] = useState('')
  const [tab, setTab] = useState<number | null>(readGroupTab)
  const tabsRef = useRef<HTMLDivElement>(null)
  const today = todayIso()

  // Abas: "Tudo" e cada grupo que tem lançamento no mês (ou ainda está ativo, para dar onde lançar).
  const tabGroups = groups.filter((g) => g.active || monthEntries.some((e) => e.groupId === g.id))
  const activeGroup = tabGroups.find((g) => g.id === tab) ?? null
  const entries = activeGroup ? monthEntries.filter((e) => e.groupId === activeGroup.id) : monthEntries
  const tabs: { id: number | null; label: string; group?: Group; count: number }[] = [
    { id: null, label: 'Tudo', count: monthEntries.length },
    ...tabGroups.map((g) => ({ id: g.id, label: g.name, group: g, count: monthEntries.filter((e) => e.groupId === g.id).length })),
  ]

  function selectTab(id: number | null) {
    setTab(id)
    writeGroupTab(id)
    tabsRef.current?.querySelector<HTMLElement>(`[data-tab="${id ?? 'all'}"]`)?.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'smooth' })
  }

  // Setas trocam de aba, como em qualquer lista de abas.
  function handleTabKey(e: KeyboardEvent<HTMLDivElement>) {
    const step = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0
    const index = tabs.findIndex((t) => t.id === (activeGroup?.id ?? null))
    const next = e.key === 'Home' ? 0 : e.key === 'End' ? tabs.length - 1 : step ? (index + step + tabs.length) % tabs.length : -1
    if (next < 0) return
    e.preventDefault()
    selectTab(tabs[next].id)
    tabsRef.current?.querySelector<HTMLElement>(`[data-tab="${tabs[next].id ?? 'all'}"]`)?.focus()
  }

  function setGroupBy(value: GroupBy) {
    setGroupByState(value)
    writeGroupBy(value)
  }

  const search = normalize(query.trim())
  const matches = (e: Entry) =>
    filterMatches[filter](e) && (!search || normalize(`${e.description} ${e.notes ?? ''} ${e.categoryId ? (categoryName.get(e.categoryId) ?? '') : ''}`).includes(search))
  const counts = Object.fromEntries(filterOptions.map(([key]) => [key, entries.filter(filterMatches[key]).length])) as Record<Filter, number>
  const groupName = new Map(groups.map((g) => [g.id, g.name]))
  const categoryName = new Map(categories.map((c) => [c.id, c.name]))

  let sections: Section[]
  if (groupBy === 'group') {
    sections = (activeGroup ? [activeGroup] : tabGroups)
      .map((group) => {
        const all = entries.filter((e) => e.groupId === group.id)
        return { key: `g${group.id}`, title: group.name, group, all, items: all.filter(matches).sort(byDue) }
      })
      // Grupo vazio só aparece na visão completa, para dar onde lançar.
      .filter((s) => s.items.length > 0 || (filter === 'all' && !search && !readOnly))
  } else {
    const isSoon = (e: Entry) => e.dueDate !== null && daysBetween(today, e.dueDate) <= 7
    const buckets: [string, string, (e: Entry) => boolean, Section['tone']?][] = [
      ['overdue', 'Atrasado', (e) => e.status === 'Overdue', 'danger'],
      ['soon', 'Próximos 7 dias', (e) => e.status === 'Pending' && isSoon(e)],
      ['later', 'Mais adiante', (e) => e.status === 'Pending' && !isSoon(e)],
      ['paid', 'Pagos e recebidos', (e) => e.status === 'Paid'],
    ]
    sections = buckets
      .map(([key, title, test, tone]) => {
        const all = entries.filter(test)
        return { key, title, tone, all, items: all.filter(matches).sort(byDue) }
      })
      .filter((s) => s.items.length > 0)
  }

  const nothing = sections.every((s) => s.items.length === 0) && (search || filter !== 'all' || entries.length === 0)

  return (
    <div className="overflow-hidden rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
      {/* Faixa verde das abas (o mesmo verde-escuro da tela de entrada). O fundo fica fora da faixa que rola: o esfumado do fim mostra o verde, não o branco. */}
      <div className="bg-brand-800">
        <div
          ref={tabsRef}
          role="tablist"
          aria-label="Grupo"
          onKeyDown={handleTabKey}
          className="flex overflow-x-auto px-1.5 [mask-image:linear-gradient(to_right,#000_calc(100%-2.5rem),transparent)] [scrollbar-width:none] sm:px-2 [&::-webkit-scrollbar]:hidden"
        >
          {tabs.map((t) => {
            const selected = (activeGroup?.id ?? null) === t.id
            return (
              <button
                key={t.id ?? 'all'}
                type="button"
                role="tab"
                data-tab={t.id ?? 'all'}
                aria-selected={selected}
                aria-controls="entry-list-panel"
                tabIndex={selected ? 0 : -1}
                onClick={() => selectTab(t.id)}
                className={`relative flex min-h-11 shrink-0 items-center gap-2 px-3 text-sm font-medium whitespace-nowrap transition-colors after:absolute after:inset-x-2 after:bottom-0 after:h-[3px] after:rounded-t-full focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-white ${
                  selected ? 'text-white after:bg-white' : 'text-white/85 after:bg-transparent hover:text-white hover:after:bg-white/30'
                }`}
              >
                {t.label}
                <span className={`rounded-full px-1.5 text-xs leading-5 tabular-nums ${selected ? 'bg-white text-brand-800' : 'bg-white/15 text-white'}`}>{t.count}</span>
              </button>
            )
          })}
          {/* Folga no fim: a última aba não fica colada na borda quando a lista rola. */}
          <span aria-hidden="true" className="w-10 shrink-0" />
        </div>
      </div>

      {/* A barra se ajusta à largura da lista (container), não da tela: no desktop a lista divide espaço com a coluna lateral. */}
      <div className="@container border-b border-slate-200 bg-white">
        <div className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-2 p-2.5 sm:p-3 @3xl:grid-cols-[auto_minmax(0,1fr)_auto]">
          <div role="radiogroup" aria-label="Mostrar lançamentos" className="col-span-2 flex rounded-lg bg-slate-100 p-0.5 text-sm @3xl:col-span-1">
            {filterOptions.map(([value, label]) => (
              <button
                key={value}
                role="radio"
                aria-checked={filter === value}
                onClick={() => setFilter(value)}
                className={`min-h-9 min-w-0 flex-1 rounded-md px-1.5 font-medium whitespace-nowrap transition-colors @3xl:flex-none @3xl:px-3 ${
                  filter === value ? 'bg-brand-700 text-white shadow-sm' : 'text-slate-700 hover:bg-white hover:text-slate-900'
                }`}
              >
                {label}{' '}
                <span
                  className={`hidden tabular-nums min-[400px]:inline ${value === 'overdue' && counts.overdue > 0 ? (filter === value ? 'text-red-200' : 'text-red-600') : filter === value ? 'text-brand-100' : 'text-slate-500'}`}
                >
                  {counts[value]}
                </span>
              </button>
            ))}
          </div>

          <label className="flex min-h-10 min-w-0 items-center gap-2 rounded-lg bg-white px-2.5 ring-1 ring-slate-300 focus-within:ring-2 focus-within:ring-brand-600">
            <SearchIcon className="size-4 shrink-0 text-slate-400" />
            <span className="sr-only">Buscar lançamento</span>
            <input
              type="search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Buscar"
              className="min-w-0 flex-1 bg-transparent py-1.5 text-base outline-none placeholder:text-slate-400 sm:text-sm"
            />
          </label>

          <div role="radiogroup" aria-label="Agrupar por" className="flex shrink-0 rounded-lg bg-slate-100 p-0.5 text-sm">
            {(
              [
                ['group', 'Grupo'],
                ['due', 'Vencimento'],
              ] as const
            ).map(([value, label]) => (
              <button
                key={value}
                role="radio"
                aria-checked={groupBy === value}
                aria-label={`Agrupar por ${label.toLowerCase()}`}
                onClick={() => setGroupBy(value)}
                className={`min-h-9 rounded-md px-2.5 font-medium whitespace-nowrap transition-colors ${
                  groupBy === value ? 'bg-brand-700 text-white shadow-sm' : 'text-slate-700 hover:bg-white hover:text-slate-900'
                }`}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </div>

      <div id="entry-list-panel" role="tabpanel" aria-label={activeGroup?.name ?? 'Todos os grupos'}>
        <div className={`hidden border-b border-brand-100 py-2 pl-4 text-xs font-semibold tracking-wide text-brand-800/80 uppercase md:pl-5 ${columns}`} aria-hidden="true">
          <span>Descrição</span>
          <span className="text-center">Vencimento</span>
          <span className="text-center">Situação</span>
          <span className="pr-4 text-right">Valor</span>
          <span className="text-center">Ações</span>
        </div>

        {nothing && (
          <p className="px-4 py-8 text-center text-sm text-slate-500">
            {search
              ? `Nada encontrado para "${query.trim()}".`
              : filter === 'open'
                ? 'Nada a pagar neste mês.'
                : filter === 'overdue'
                  ? 'Nenhuma conta atrasada.'
                  : filter === 'paid'
                    ? 'Nenhum lançamento pago ainda.'
                    : activeGroup
                      ? `Nenhum lançamento em ${activeGroup.name} neste mês.`
                      : 'Nenhum lançamento neste mês.'}
          </p>
        )}

        {sections.map((section) => (
          <SectionBlock
            key={section.key}
            section={section}
            showGroup={groupBy === 'due'}
            groupName={groupName}
            categoryName={categoryName}
            today={today}
            readOnly={readOnly}
            busyEntryId={busyEntryId}
            canAdd={!readOnly && groupBy === 'group' && filter === 'all' && !search}
            onTogglePaid={onTogglePaid}
            onPayAll={onPayAll}
            onEdit={onEdit}
            onDelete={onDelete}
            onHistory={onHistory}
            onMove={onMove}
            onAdd={onAdd}
            duplicates={duplicates}
            onDismissDuplicate={onDismissDuplicate}
          />
        ))}
      </div>

      {!readOnly && (
        // No celular o botão de lançar fica fixo embaixo, ao alcance do polegar.
        <button
          onClick={() => onAdd(activeGroup?.id)}
          aria-label={activeGroup ? `Novo lançamento em ${activeGroup.name}` : 'Novo lançamento'}
          className="fixed right-4 bottom-[calc(4.75rem+env(safe-area-inset-bottom,0px))] z-20 flex size-14 items-center justify-center rounded-2xl bg-brand-700 text-white shadow-lg shadow-brand-700/30 hover:bg-brand-800 sm:hidden"
        >
          <PlusIcon className="size-6" />
        </button>
      )}
    </div>
  )
}

function SectionBlock({
  section,
  showGroup,
  groupName,
  categoryName,
  today,
  readOnly,
  busyEntryId,
  canAdd,
  onTogglePaid,
  onPayAll,
  onEdit,
  onDelete,
  onHistory,
  onMove,
  onAdd,
  duplicates,
  onDismissDuplicate,
}: {
  section: Section
  showGroup: boolean
  groupName: Map<number, string>
  categoryName: Map<number, string>
  today: string
  readOnly: boolean
  busyEntryId: number | null
  canAdd: boolean
  onTogglePaid: (entry: Entry) => void
  onPayAll: (entries: Entry[]) => Promise<void>
  onEdit: (entry: Entry) => void
  onDelete: (entry: Entry) => void
  onHistory: (entry: Entry) => void
  onMove?: (entry: Entry) => void
  onAdd: (groupId?: number) => void
  duplicates?: Map<number, DuplicateOf>
  onDismissDuplicate?: (entry: Entry, duplicate: DuplicateOf) => void
}) {
  const { group, all, items } = section
  const [payingAll, setPayingAll] = useState(false)
  // Só os que estão na tela (respeita filtro e busca) e ainda em aberto.
  const openItems = items.filter((e) => e.status !== 'Paid')
  const isIncome = group?.kind === 'Income'
  const open = sum(all.filter((e) => e.status !== 'Paid'))
  const headingId = `section-${section.key}`

  return (
    <section aria-labelledby={headingId} className="-mt-px">
      {/* Celular: nome e resumo à esquerda, total e "Pagar todos" empilhados à direita. Desktop: o total cai na coluna Valor e o "Pagar todos" na de Ações. */}
      <div
        className={`flex items-start gap-3 border-y border-black/10 py-2.5 text-white ${section.tone === 'danger' ? 'bg-red-700' : 'bg-brand-700'} pr-3 pl-4 md:items-center md:gap-0 md:py-2 md:pr-0 md:pl-5 ${columns}`}
      >
        <div className="min-w-0 flex-1 md:col-span-3 md:flex md:items-baseline md:gap-2 md:pr-4">
          <h2 id={headingId} className={`flex items-center gap-2 text-[15px] leading-snug font-semibold md:min-w-0 text-white`}>
            {group && group.kind !== 'Income' && (
              // Contorno branco: a cor do grupo não some no fundo verde.
              <span className="inline-flex rounded-full ring-2 ring-white/80">
                <GroupDot groupId={group.id} />
              </span>
            )}
            <span className="min-w-0 break-words md:truncate">{section.title}</span>
          </h2>
          <p className="mt-0.5 shrink-0 text-xs text-white/80 md:mt-0">
            {items.length === 1 ? '1 lançamento' : `${items.length} lançamentos`}
            {group && all.length > 0 && (
              <span className={open === 0 ? 'font-semibold text-white' : ''}>
                {' · '}
                {open === 0 ? (
                  <span className="inline-flex items-center gap-0.5">
                    <CheckIcon className="size-3.5" /> tudo {isIncome ? 'recebido' : 'pago'}
                  </span>
                ) : (
                  `${formatCurrency(open)} ${isIncome ? 'a receber' : 'a pagar'}`
                )}
              </span>
            )}
          </p>
        </div>
        <div className="flex shrink-0 flex-col items-end gap-1.5 md:contents">
          <span className="text-right font-semibold whitespace-nowrap text-white tabular-nums md:pr-4">{formatCurrency(sum(group ? all : items))}</span>
          {!readOnly && group && openItems.length > 1 && (
            <button
              onClick={async () => {
                setPayingAll(true)
                await onPayAll(openItems)
                setPayingAll(false)
              }}
              disabled={payingAll}
              className="min-h-8 rounded-lg bg-white px-2.5 text-xs font-semibold whitespace-nowrap text-brand-800 shadow-sm transition-colors hover:bg-brand-50 disabled:opacity-60 md:justify-self-center"
            >
              {payingAll ? (isIncome ? 'Recebendo…' : 'Pagando…') : isIncome ? 'Receber todos' : 'Pagar todos'}
            </button>
          )}
        </div>
      </div>

      {items.length > 0 && (
        <ul className="divide-y divide-slate-100">
          {items.map((entry) => (
            <EntryRow
              key={entry.id}
              entry={entry}
              groupName={showGroup ? (groupName.get(entry.groupId) ?? null) : null}
              groupDot={showGroup && entry.kind !== 'Income'}
              categoryName={entry.categoryId ? (categoryName.get(entry.categoryId) ?? null) : null}
              duplicateOf={duplicates?.get(entry.id) ?? null}
              today={today}
              readOnly={readOnly}
              busy={busyEntryId === entry.id}
              onTogglePaid={onTogglePaid}
              onEdit={onEdit}
              onDelete={onDelete}
              onHistory={onHistory}
              onMove={onMove}
              onDismissDuplicate={onDismissDuplicate}
            />
          ))}
        </ul>
      )}

      {canAdd && group && (
        <button
          onClick={() => onAdd(group.id)}
          className={`flex min-h-11 w-full items-center gap-2 px-4 text-sm font-medium text-brand-700 transition-colors hover:bg-brand-50 md:px-5 ${items.length > 0 ? 'border-t border-slate-100' : ''}`}
        >
          <PlusIcon className="size-4" /> Adicionar em {group.name}
        </button>
      )}
    </section>
  )
}

function EntryRow({
  entry,
  groupName,
  groupDot,
  categoryName,
  duplicateOf,
  today,
  readOnly,
  busy,
  onTogglePaid,
  onEdit,
  onDelete,
  onHistory,
  onMove,
  onDismissDuplicate,
}: {
  entry: Entry
  groupName: string | null
  groupDot: boolean
  categoryName: string | null
  /** Outro lançamento do mês que parece ser o mesmo. */
  duplicateOf: DuplicateOf | null
  today: string
  readOnly: boolean
  busy: boolean
  onTogglePaid: (entry: Entry) => void
  onEdit: (entry: Entry) => void
  onDelete: (entry: Entry) => void
  onHistory: (entry: Entry) => void
  onMove?: (entry: Entry) => void
  onDismissDuplicate?: (entry: Entry, duplicate: DuplicateOf) => void
}) {
  const isPaid = entry.status === 'Paid'
  const isIncome = entry.kind === 'Income'
  const sit = situation(entry, today)
  const menu: MenuAction[] = [
    ...(entry.cardId !== null
      ? [{ label: 'Ver fatura', icon: ReceiptIcon, onSelect: () => onEdit(entry) }]
      : readOnly
        ? []
        : [{ label: 'Editar', icon: PencilIcon, onSelect: () => onEdit(entry) }, ...(onMove ? [{ label: 'Mudar de grupo', icon: MoveIcon, onSelect: () => onMove(entry) }] : [])]),
    ...(duplicateOf && onDismissDuplicate && !readOnly ? [{ label: 'Não é repetido', icon: CheckIcon, onSelect: () => onDismissDuplicate(entry, duplicateOf) }] : []),
    { label: 'Histórico', icon: HistoryIcon, onSelect: () => onHistory(entry) },
    ...(readOnly ? [] : [{ label: entry.cardId !== null ? 'Excluir fatura' : 'Excluir', icon: TrashIcon, tone: 'danger' as const, onSelect: () => onDelete(entry) }]),
  ]
  const details = context(entry, groupName)
  const due = entry.dueDate ? formatDayMonth(entry.dueDate) : null

  const swipe = useSwipeToPay(!readOnly && !busy, () => onTogglePaid(entry))
  const amountClass = isPaid ? 'text-slate-400' : isIncome ? 'font-semibold text-emerald-700' : 'font-semibold text-slate-900'

  return (
    <li className="relative overflow-hidden">
      {/* Fica atrás da linha e aparece conforme ela desliza para a esquerda. */}
      {swipe.offset < 0 && (
        <div
          aria-hidden="true"
          className={`absolute inset-0 flex items-center justify-end gap-1.5 pr-5 text-sm font-semibold text-white transition-colors ${
            isPaid ? (swipe.armed ? 'bg-slate-600' : 'bg-slate-400') : swipe.armed ? 'bg-emerald-600' : 'bg-emerald-400'
          }`}
        >
          {isPaid ? (
            'Desfazer'
          ) : (
            <>
              <CheckIcon className="size-4" /> {isIncome ? 'Receber' : 'Pagar'}
            </>
          )}
        </div>
      )}
      <div
        {...swipe.handlers}
        style={{ transform: swipe.offset ? `translateX(${swipe.offset}px)` : undefined }}
        className={`relative flex touch-pan-y items-center gap-2 bg-white pr-3 transition-colors hover:bg-slate-50/60 md:gap-0 md:pr-0 ${swipe.dragging ? '' : 'transition-transform duration-200'} ${columns}`}
      >
        {/* A linha só mostra os dados; editar e pagar são botões explícitos na coluna de ações. */}
        <div className="flex min-w-0 flex-1 items-center gap-3 py-3 pl-4 md:col-span-4 md:pl-5 md:grid md:min-h-14 md:grid-cols-subgrid md:gap-0 md:py-2">
          <span className="min-w-0 flex-1 md:pr-4">
            {/* Celular: o nome quebra linha e as etiquetas seguem o texto. Desktop: uma linha só, com o nome completo no title. */}
            <span
              className="block min-w-0 [&>.tag]:ml-1.5 [&>.tag]:inline-block [&>.tag]:align-[1px] md:flex md:items-center md:gap-1.5 md:[&>.tag]:ml-0"
              title={entry.description}
            >
              <span className={`text-[15px] leading-snug break-words md:truncate ${isPaid ? 'text-slate-500' : 'font-medium text-slate-900'}`}>{entry.description}</span>
              {entry.installmentNumber && entry.installmentTotal && (
                <span className="tag shrink-0 rounded bg-indigo-50 px-1.5 text-xs leading-5 font-semibold text-indigo-700 tabular-nums">
                  {entry.installmentNumber}/{entry.installmentTotal}
                </span>
              )}
              {entry.recurrenceId && <span className="tag shrink-0 rounded bg-sky-50 px-1.5 text-xs leading-5 font-semibold text-sky-700">fixo</span>}
              {entry.cardId && <span className="tag shrink-0 rounded bg-violet-50 px-1.5 text-xs leading-5 font-semibold text-violet-700">cartão</span>}
              {duplicateOf && (
                <span
                  className="tag shrink-0 rounded bg-amber-50 px-1.5 text-xs leading-5 font-semibold text-amber-800 ring-1 ring-amber-200"
                  title={`Parece repetido. Também no mês: ${duplicateOf.label}. Se não for, use "Não é repetido" no menu ⋯.`}
                >
                  repetido?
                  <span className="sr-only">. Também no mês: {duplicateOf.label}</span>
                </span>
              )}
              {categoryName && <span className="tag shrink-0 rounded bg-teal-50 px-1.5 text-xs leading-5 font-semibold text-teal-800">{categoryName}</span>}
            </span>
            {/* No celular valor, situação e vencimento entram aqui (o nome fica com a largura toda); no desktop têm colunas próprias. */}
            <span className="mt-0.5 flex min-w-0 flex-wrap items-center gap-x-1.5 gap-y-0.5 text-xs text-slate-500">
              <span className={`shrink-0 text-sm whitespace-nowrap tabular-nums md:hidden ${amountClass}`}>
                {isIncome && !isPaid ? '+ ' : ''}
                {formatCurrency(entry.amount)}
              </span>
              <span className={`shrink-0 rounded-full px-1.5 font-semibold md:hidden ${situationClass[sit.tone]}`}>{sit.label}</span>
              {due && !isPaid && <span className="shrink-0 md:hidden">{due}</span>}
              {details && (
                <span className="flex min-w-0 items-center gap-1.5">
                  {groupDot && <GroupDot groupId={entry.groupId} size="sm" />}
                  <span className="truncate">{details}</span>
                </span>
              )}
            </span>
          </span>

          <span className="hidden text-center text-sm text-slate-700 tabular-nums md:block">{due ?? '—'}</span>
          <span className="hidden text-center md:block">
            <span className={`rounded-full px-2.5 py-1 text-xs font-semibold whitespace-nowrap ${situationClass[sit.tone]}`}>{sit.label}</span>
          </span>
          <span className={`hidden shrink-0 text-right whitespace-nowrap tabular-nums md:block md:pr-4 ${amountClass}`}>
            {isIncome && !isPaid ? '+ ' : ''}
            {formatCurrency(entry.amount)}
          </span>
        </div>

        <span className="flex shrink-0 items-center justify-end gap-1 md:justify-center">
          {!readOnly && <PayButton entry={entry} busy={busy} onClick={() => onTogglePaid(entry)} />}
          {menu.length > 0 && <ActionMenu label={`Ações de ${entry.description}`} actions={menu} variant="ghost" />}
        </span>
      </div>
    </li>
  )
}

const SWIPE_TRIGGER = 88
const SWIPE_MAX = 132

/**
 * Deslizar a linha para a esquerda (só no toque) marca ou desmarca como pago ao soltar depois do limite.
 * A rolagem vertical continua com o navegador (touch-action: pan-y); só gestos claramente horizontais viram arraste.
 */
function useSwipeToPay(enabled: boolean, onTrigger: () => void) {
  const [offset, setOffset] = useState(0)
  const [dragging, setDragging] = useState(false)
  const start = useRef<{ x: number; y: number; horizontal: boolean | null } | null>(null)
  // Um arraste termina com um "click" no botão de baixo: ele não pode abrir o lançamento.
  const swallowClick = useRef(false)
  const armed = offset <= -SWIPE_TRIGGER

  function reset() {
    start.current = null
    setDragging(false)
    setOffset(0)
  }

  const handlers = {
    onPointerDown(e: PointerEvent<HTMLDivElement>) {
      swallowClick.current = false
      if (!enabled || e.pointerType !== 'touch') return
      start.current = { x: e.clientX, y: e.clientY, horizontal: null }
    },
    onPointerMove(e: PointerEvent<HTMLDivElement>) {
      const s = start.current
      if (!s) return
      const dx = e.clientX - s.x
      const dy = e.clientY - s.y
      if (s.horizontal === null) {
        if (Math.abs(dx) < 8 && Math.abs(dy) < 8) return
        s.horizontal = Math.abs(dx) > Math.abs(dy) && dx < 0
        if (!s.horizontal) return reset()
        e.currentTarget.setPointerCapture(e.pointerId)
        swallowClick.current = true
        setDragging(true)
      }
      const next = Math.max(-SWIPE_MAX, Math.min(0, dx))
      // Um toque leve no celular ao passar do limite, para sentir que vai soltar.
      if (next <= -SWIPE_TRIGGER !== offset <= -SWIPE_TRIGGER) navigator.vibrate?.(8)
      setOffset(next)
    },
    onPointerUp() {
      if (start.current?.horizontal && armed) onTrigger()
      reset()
    },
    onPointerCancel: reset,
    onClickCapture(e: MouseEvent) {
      if (!swallowClick.current) return
      swallowClick.current = false
      e.preventDefault()
      e.stopPropagation()
    },
  }

  return { offset, dragging, armed, handlers }
}

/** "Pagar" / "Receber" em texto; depois vira "✓ Pago" e, ao passar o mouse, mostra que um clique desfaz. */
function PayButton({ entry, busy, onClick }: { entry: Entry; busy: boolean; onClick: () => void }) {
  const isPaid = entry.status === 'Paid'
  const isIncome = entry.kind === 'Income'
  const done = isIncome ? 'Recebido' : 'Pago'
  const verb = isIncome ? 'Receber' : 'Pagar'

  if (isPaid)
    return (
      <button
        onClick={onClick}
        disabled={busy}
        aria-label={`Desfazer: marcar ${entry.description} como não ${isIncome ? 'recebido' : 'pago'}`}
        className="group inline-flex min-h-9 min-w-[4.75rem] items-center justify-center gap-1 rounded-lg bg-emerald-50 px-2.5 text-sm font-semibold text-emerald-700 ring-1 ring-transparent transition-colors hover:bg-white hover:text-slate-600 hover:ring-slate-300 disabled:opacity-60"
      >
        <span className="inline-flex items-center gap-1 group-hover:hidden">
          <CheckIcon className="size-4" /> {done}
        </span>
        <span className="hidden group-hover:inline">Desfazer</span>
      </button>
    )

  return (
    <button
      onClick={onClick}
      disabled={busy}
      aria-label={`${verb} ${entry.description}`}
      className={`inline-flex min-h-9 min-w-[4.75rem] items-center justify-center rounded-lg px-2.5 text-sm font-semibold transition-colors disabled:opacity-60 ${
        entry.status === 'Overdue' ? 'bg-brand-700 text-white hover:bg-brand-800' : 'bg-white text-brand-700 ring-1 ring-brand-700 hover:bg-brand-50'
      }`}
    >
      {busy ? '…' : verb}
    </button>
  )
}
