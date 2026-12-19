import { useLayoutEffect, useRef, useState, type KeyboardEvent, type MouseEvent, type PointerEvent } from 'react'
import { createPortal } from 'react-dom'
import { haptic } from '@/lib/motion'
import { ActionMenu, type MenuAction } from '@/components/ui/ActionMenu'
import { CheckIcon, PencilIcon, PlusIcon, ReceiptIcon, SearchIcon, HistoryIcon, TrashIcon, MoveIcon } from '@/components/ui/icons'
import { daysBetween, formatCurrency, formatDayMonth, todayIso } from '@/lib/format'
import type { Category, Entry, EntryKind, Group } from '@/models/month'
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

/** Os verbos de cada tipo: despesa se paga, entrada se recebe, reserva se guarda. */
const wordsByKind = {
  Expense: { verb: 'Pagar', done: 'Pago', open: 'a pagar', doing: 'Pagando…', all: 'Pagar todos' },
  Income: { verb: 'Receber', done: 'Recebido', open: 'a receber', doing: 'Recebendo…', all: 'Receber todos' },
  Reserve: { verb: 'Guardar', done: 'Guardado', open: 'a guardar', doing: 'Guardando…', all: 'Guardar todos' },
} as const
const words = (kind: EntryKind | undefined) => wordsByKind[kind ?? 'Expense']

function situation(entry: Entry, today: string): Situation {
  const income = entry.kind === 'Income'
  const w = words(entry.kind)
  if (entry.status === 'Paid') return { label: w.done, tone: 'paid' }
  if (entry.status === 'Overdue') return { label: 'Atrasado', tone: 'overdue' }
  const days = entry.dueDate ? daysBetween(today, entry.dueDate) : null
  const soon = income ? 'Entra' : entry.kind === 'Reserve' ? 'Guardar' : 'Vence'
  if (days === 0) return { label: `${soon} hoje`, tone: 'soon' }
  if (days === 1) return { label: `${soon} amanhã`, tone: 'soon' }
  return { label: w.open.charAt(0).toUpperCase() + w.open.slice(1), tone: 'open' }
}

/** Situação em texto com um ponto de cor: a cor fica só no ponto (e no texto quando é atraso), sem etiqueta pintada. */
const situationText: Record<Situation['tone'], string> = {
  paid: 'text-slate-500',
  overdue: 'font-medium text-red-700',
  soon: 'font-medium text-amber-800',
  open: 'text-slate-600',
}

const situationDot: Record<Situation['tone'], string> = {
  paid: 'bg-emerald-500',
  overdue: 'bg-red-500',
  soon: 'bg-amber-500',
  open: 'bg-slate-300',
}

function SituationLabel({ sit, className = '' }: { sit: Situation; className?: string }) {
  return (
    <span className={`inline-flex items-center gap-1.5 whitespace-nowrap ${situationText[sit.tone]} ${className}`}>
      <span aria-hidden="true" className={`size-1.5 shrink-0 rounded-full ${situationDot[sit.tone]}`} />
      {sit.label}
    </span>
  )
}

/** Etiquetas da linha (parcela, fixo, cartão, categoria): todas neutras, para a lista não virar um arco-íris. */
const tagClass = 'tag shrink-0 rounded px-1.5 text-xs leading-5 font-medium text-slate-600 ring-1 ring-slate-200 ring-inset'

/** Segunda linha da descrição: só o contexto (o vencimento e a situação já têm coluna própria no desktop). */
function context(entry: Entry, groupName: string | null) {
  const parts: string[] = []
  if (groupName) parts.push(groupName)
  if (entry.cardId) parts.push(entry.purchases.length > 0 ? `${entry.purchases.length} compra(s)` : 'sem compras detalhadas')
  if (entry.undetailedAmount) parts.push(`faltam ${formatCurrency(entry.undetailedAmount)}`)
  if (entry.paidOn) parts.push(`${words(entry.kind).done.toLowerCase()} em ${formatDayMonth(entry.paidOn)}`)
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
  const [indicator, setIndicator] = useState<{ left: number; width: number } | null>(null)
  const today = todayIso()

  // Abas: "Tudo" e cada grupo que tem lançamento no mês (ou ainda está ativo, para dar onde lançar).
  const tabGroups = groups.filter((g) => g.active || monthEntries.some((e) => e.groupId === g.id))
  const activeGroup = tabGroups.find((g) => g.id === tab) ?? null
  const entries = activeGroup ? monthEntries.filter((e) => e.groupId === activeGroup.id) : monthEntries
  const tabs: { id: number | null; label: string; group?: Group; count: number }[] = [
    { id: null, label: 'Tudo', count: monthEntries.length },
    ...tabGroups.map((g) => ({ id: g.id, label: g.name, group: g, count: monthEntries.filter((e) => e.groupId === g.id).length })),
  ]

  // O traço da aba escolhida desliza até ela (mede a aba depois de desenhar; acompanha nomes e contagens que mudam).
  const selectedKey = activeGroup?.id ?? 'all'
  const tabSignature = tabs.map((t) => `${t.label}:${t.count}`).join('|')
  useLayoutEffect(() => {
    const el = tabsRef.current?.querySelector<HTMLElement>(`[data-tab="${selectedKey}"]`)
    const list = tabsRef.current
    if (!el || !list) return
    setIndicator({ left: el.offsetLeft, width: el.offsetWidth })
    // Aba lembrada fora da vista (no celular): rola só a faixa das abas, sem mexer na página.
    if (el.offsetLeft + el.offsetWidth > list.scrollLeft + list.clientWidth - 40 || el.offsetLeft < list.scrollLeft) list.scrollLeft = el.offsetLeft - 16
  }, [selectedKey, tabSignature])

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
    <div className="space-y-4">
      {/* Filtros da lista num bloco próprio, no topo. A barra se ajusta à largura da lista (container), não da tela. */}
      <div className="@container rounded-xl bg-white ring-1 ring-slate-200/80">
        <div className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-2 p-2.5 sm:p-3 @3xl:grid-cols-[auto_minmax(0,1fr)_auto]">
          <div role="radiogroup" aria-label="Mostrar lançamentos" className="col-span-2 flex rounded-lg bg-slate-100 p-0.5 text-sm @3xl:col-span-1">
            {filterOptions.map(([value, label]) => (
              <button
                key={value}
                role="radio"
                aria-checked={filter === value}
                onClick={() => setFilter(value)}
                className={`min-h-9 min-w-0 flex-1 rounded-md px-1.5 font-medium whitespace-nowrap transition-[color,background-color,box-shadow] duration-200 @3xl:flex-none @3xl:px-3 ${
                  filter === value ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-900/5' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {label}{' '}
                <span className={`hidden tabular-nums min-[400px]:inline ${value === 'overdue' && counts.overdue > 0 ? 'text-red-600' : 'text-slate-400'}`}>{counts[value]}</span>
              </button>
            ))}
          </div>

          <label className="flex min-h-10 min-w-0 items-center gap-2 rounded-lg bg-white px-2.5 ring-1 ring-slate-200 transition-shadow focus-within:ring-2 focus-within:ring-brand-600 hover:ring-slate-300">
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
                className={`min-h-9 rounded-md px-2.5 font-medium whitespace-nowrap transition-[color,background-color,box-shadow] duration-200 ${
                  groupBy === value ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-900/5' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Abas de grupo logo acima dos blocos, no mesmo verde-claro dos cabeçalhos: dá para ver que escolhem o grupo de baixo. */}
      <div className="space-y-2">
        <div
          ref={tabsRef}
          role="tablist"
          aria-label="Grupo"
          onKeyDown={handleTabKey}
          className="relative -mx-1 flex gap-1 overflow-x-auto px-1 py-1 [mask-image:linear-gradient(to_right,#000_calc(100%-2.5rem),transparent)] [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
        >
          {indicator && (
            <span
              aria-hidden="true"
              className="absolute top-1 bottom-1 left-0 rounded-lg bg-brand-50 shadow-xs ring-1 ring-brand-200 transition-[transform,width] duration-500 ease-(--ease-out-expo)"
              style={{ width: indicator.width, transform: `translateX(${indicator.left}px)` }}
            />
          )}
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
                className={`relative flex min-h-10 shrink-0 items-center gap-2 rounded-lg px-3 text-sm whitespace-nowrap transition-colors duration-200 focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-brand-600 ${
                  selected ? 'font-semibold text-brand-900' : 'font-medium text-slate-600 hover:bg-slate-200/50 hover:text-slate-900'
                }`}
              >
                {t.label}
                <span
                  className={`min-w-5 rounded-full px-1.5 text-center text-xs leading-5 font-medium tabular-nums transition-colors duration-200 ${selected ? 'bg-brand-700 text-white' : 'bg-slate-200/70 text-slate-600'}`}
                >
                  {t.count}
                </span>
              </button>
            )
          })}
          {/* Folga no fim: a última aba não fica colada na borda quando a lista rola. */}
          <span aria-hidden="true" className="w-10 shrink-0" />
        </div>

        {/* Títulos das colunas uma vez só, logo acima dos blocos: eles usam a mesma grade. */}
        <div className={`hidden py-1 pl-4 text-xs font-medium text-slate-500 md:pl-5 ${columns}`} aria-hidden="true">
          <span>Descrição</span>
          <span className="text-center">Vencimento</span>
          <span className="text-center">Situação</span>
          <span className="pr-4 text-right">Valor</span>
          <span className="text-center">Ações</span>
        </div>

        <div
          id="entry-list-panel"
          role="tabpanel"
          aria-label={activeGroup?.name ?? 'Todos os grupos'}
          key={`${selectedKey}-${filter}-${groupBy}`}
          className="animate-fade space-y-3"
        >
          {nothing && (
            <p className="rounded-xl bg-white px-4 py-8 text-center text-sm text-slate-500 ring-1 ring-slate-200/80">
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
      </div>

      {!readOnly &&
        // No celular o botão de lançar fica fixo embaixo, ao alcance do polegar. Vai direto no <body>: a página desliza ao
        // trocar de mês, e um "fixed" dentro dela deslizaria junto.
        createPortal(
          <button
            onClick={() => onAdd(activeGroup?.id)}
            aria-label={activeGroup ? `Novo lançamento em ${activeGroup.name}` : 'Novo lançamento'}
            className="pressable fixed right-4 bottom-[calc(4.75rem+env(safe-area-inset-bottom,0px))] z-20 flex size-14 items-center justify-center rounded-2xl bg-brand-700 text-white shadow-lg shadow-brand-700/30 hover:bg-brand-800 sm:hidden"
          >
            <PlusIcon className="size-6" />
          </button>,
          document.body,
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
  const w = words(group?.kind)
  const open = sum(all.filter((e) => e.status !== 'Paid'))
  const headingId = `section-${section.key}`
  const danger = section.tone === 'danger'
  // Quanto do bloco já foi pago (ou recebido): a linha fina embaixo do cabeçalho.
  const blockTotal = sum(group ? all : items)
  const paidShare = blockTotal > 0 ? Math.min(100, ((blockTotal - open) / blockTotal) * 100) : 0

  return (
    <section aria-labelledby={headingId} className="overflow-hidden rounded-xl bg-white ring-1 ring-slate-200/80">
      {/* Celular: nome e resumo à esquerda, total e "Pagar todos" empilhados à direita. Desktop: o total cai na coluna Valor e o "Pagar todos" na de Ações. */}
      <div className={`relative flex items-start gap-3 py-3 pr-3 pl-4 md:items-center md:gap-0 md:py-2.5 md:pr-0 md:pl-5 ${danger ? 'bg-red-50' : 'bg-brand-50'} ${columns}`}>
        <div className="min-w-0 flex-1 md:col-span-3 md:flex md:items-baseline md:gap-2 md:pr-4">
          <h2 id={headingId} className={`flex items-center gap-2 text-[15px] leading-snug font-semibold md:min-w-0 ${danger ? 'text-red-800' : 'text-brand-900'}`}>
            <span className="min-w-0 break-words md:truncate">{section.title}</span>
          </h2>
          <p className="mt-0.5 shrink-0 text-xs text-slate-600 md:mt-0">
            {items.length === 1 ? '1 lançamento' : `${items.length} lançamentos`}
            {group && all.length > 0 && (
              <span className={open === 0 ? 'font-medium text-brand-700' : ''}>
                {' · '}
                {open === 0 ? (
                  <span className="inline-flex items-center gap-0.5">
                    <CheckIcon className="size-3.5" /> tudo {w.done.toLowerCase()}
                  </span>
                ) : (
                  `${formatCurrency(open)} ${w.open}`
                )}
              </span>
            )}
          </p>
        </div>
        <div className="flex shrink-0 flex-col items-end gap-1.5 md:contents">
          <span className={`text-right font-semibold whitespace-nowrap tabular-nums md:pr-4 ${danger ? 'text-red-800' : 'text-brand-900'}`}>{formatCurrency(blockTotal)}</span>
          {!readOnly && group && openItems.length > 1 && (
            <button
              onClick={async () => {
                setPayingAll(true)
                await onPayAll(openItems)
                setPayingAll(false)
              }}
              disabled={payingAll}
              className="min-h-8 rounded-lg bg-white px-2.5 text-xs font-semibold whitespace-nowrap text-brand-800 shadow-xs ring-1 ring-brand-200 transition-colors hover:bg-brand-700 hover:text-white hover:ring-brand-700 disabled:opacity-60 md:justify-self-center"
            >
              {payingAll ? w.doing : w.all}
            </button>
          )}
        </div>
        {group && (
          <span aria-hidden="true" className={`absolute inset-x-0 bottom-0 h-0.5 ${danger ? 'bg-red-100' : 'bg-brand-100'}`}>
            <span className="block h-full origin-left animate-grow bg-brand-500 transition-[width] duration-700 ease-(--ease-out-expo)" style={{ width: `${paidShare}%` }} />
          </span>
        )}
        {!group && <span aria-hidden="true" className={`absolute inset-x-0 bottom-0 h-px ${danger ? 'bg-red-100' : 'bg-brand-100'}`} />}
      </div>

      {items.length > 0 && (
        <ul className="divide-y divide-slate-100">
          {items.map((entry) => (
            <EntryRow
              key={entry.id}
              entry={entry}
              groupName={showGroup ? (groupName.get(entry.groupId) ?? null) : null}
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
        // Rodapé do bloco: área tracejada com o "+" num círculo verde, que se enche e gira ao passar o mouse.
        <div className={`p-2 ${items.length > 0 ? 'border-t border-slate-100' : ''}`}>
          <button
            onClick={() => onAdd(group.id)}
            className="pressable group/add flex min-h-11 w-full items-center justify-center gap-2.5 rounded-lg border border-dashed border-slate-300 px-3 text-sm font-medium text-slate-600 hover:border-brand-400 hover:bg-brand-50/60 hover:text-brand-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 md:px-3"
          >
            <span
              aria-hidden="true"
              className="flex size-6 shrink-0 items-center justify-center rounded-full bg-brand-50 text-brand-700 ring-1 ring-brand-200 transition-[background-color,color,transform,box-shadow] duration-300 ease-(--ease-out-expo) group-hover/add:rotate-90 group-hover/add:bg-brand-700 group-hover/add:text-white group-hover/add:ring-brand-700"
            >
              <PlusIcon className="size-3.5" />
            </span>
            <span>
              Adicionar em <span className="font-semibold text-slate-800 transition-colors group-hover/add:text-brand-900">{group.name}</span>
            </span>
          </button>
        </div>
      )}
    </section>
  )
}

function EntryRow({
  entry,
  groupName,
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
  const w = words(entry.kind)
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
  const amountClass = isPaid
    ? 'text-slate-400'
    : isIncome
      ? 'font-semibold text-emerald-700'
      : entry.kind === 'Reserve' && entry.status !== 'Overdue'
        ? 'font-semibold text-sky-700'
        : entry.status === 'Overdue'
          ? 'font-semibold text-red-700'
          : 'font-semibold text-slate-900'

  return (
    <li data-swipe-row data-entry-id={entry.id} className="relative overflow-hidden">
      {/* Fica atrás da linha e aparece conforme ela desliza para a esquerda. */}
      {swipe.offset < 0 && (
        <div
          aria-hidden="true"
          className={`absolute inset-0 flex items-center justify-end gap-1.5 pr-5 text-sm font-semibold text-white transition-colors ${
            isPaid ? (swipe.armed ? 'bg-slate-600' : 'bg-slate-400') : swipe.armed ? 'bg-brand-700' : 'bg-brand-500'
          }`}
        >
          {isPaid ? (
            'Desfazer'
          ) : (
            <>
              <CheckIcon className="size-4" /> {w.verb}
            </>
          )}
        </div>
      )}
      <div
        {...swipe.handlers}
        style={{ transform: swipe.offset ? `translateX(${swipe.offset}px)` : undefined }}
        className={`relative flex touch-pan-y items-center gap-2 bg-white pr-3 transition-colors hover:bg-slate-50 md:gap-0 md:pr-0 ${swipe.dragging ? '' : 'transition-transform duration-200'} ${columns}`}
      >
        {/* A linha só mostra os dados; editar e pagar são botões explícitos na coluna de ações. */}
        <div className="flex min-w-0 flex-1 items-center gap-3 py-3 pl-4 md:col-span-4 md:pl-5 md:grid md:min-h-14 md:grid-cols-subgrid md:gap-0 md:py-2">
          <span className="min-w-0 flex-1 md:pr-4">
            {/* Celular: o nome quebra linha e as etiquetas seguem o texto. Desktop: uma linha só, com o nome completo no title. */}
            <span
              className="block min-w-0 [&>.tag]:ml-1.5 [&>.tag]:inline-block [&>.tag]:align-[1px] md:flex md:items-center md:gap-1.5 md:[&>.tag]:ml-0"
              title={entry.description}
            >
              <span className={`text-[15px] leading-snug break-words transition-colors duration-300 md:truncate ${isPaid ? 'text-slate-500' : 'font-medium text-slate-900'}`}>
                {entry.description}
              </span>
              {entry.installmentNumber && entry.installmentTotal && (
                <span className={`${tagClass} tabular-nums`}>
                  {entry.installmentNumber}/{entry.installmentTotal}
                </span>
              )}
              {entry.recurrenceId && <span className={tagClass}>fixo</span>}
              {entry.cardId && <span className={tagClass}>cartão</span>}
              {duplicateOf && (
                <span
                  className="tag shrink-0 rounded bg-amber-50 px-1.5 text-xs leading-5 font-medium text-amber-800 ring-1 ring-amber-200 ring-inset"
                  title={`Parece repetido. Também no mês: ${duplicateOf.label}. Se não for, use "Não é repetido" no menu ⋯.`}
                >
                  repetido?
                  <span className="sr-only">. Também no mês: {duplicateOf.label}</span>
                </span>
              )}
              {categoryName && <span className={`${tagClass} bg-slate-50 ring-0`}>{categoryName}</span>}
            </span>
            {/* No celular valor, situação e vencimento entram aqui (o nome fica com a largura toda); no desktop têm colunas próprias. */}
            <span className="mt-0.5 flex min-w-0 flex-wrap items-center gap-x-1.5 gap-y-0.5 text-xs text-slate-500">
              <span className={`shrink-0 text-sm whitespace-nowrap tabular-nums md:hidden ${amountClass}`}>
                {isIncome && !isPaid ? '+ ' : ''}
                {formatCurrency(entry.amount)}
              </span>
              <SituationLabel sit={sit} className="md:hidden" />
              {due && !isPaid && <span className="shrink-0 md:hidden">{due}</span>}
              {details && (
                <span className="flex min-w-0 items-center gap-1.5">
                  <span className="truncate">{details}</span>
                </span>
              )}
            </span>
          </span>

          <span className="hidden text-center text-sm text-slate-600 tabular-nums md:block">{due ?? '—'}</span>
          <span className="hidden justify-center text-xs md:flex">
            <SituationLabel sit={sit} />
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
      if (next <= -SWIPE_TRIGGER !== offset <= -SWIPE_TRIGGER) haptic(8)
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
  const w = words(entry.kind)
  const { done, verb } = w

  if (isPaid)
    return (
      <button
        onClick={onClick}
        disabled={busy}
        aria-label={`Desfazer: marcar ${entry.description} como não ${done.toLowerCase()}`}
        className="pressable group inline-flex min-h-9 min-w-[4.75rem] items-center justify-center gap-1 rounded-lg px-2.5 text-sm font-medium text-emerald-700 ring-1 ring-transparent hover:bg-white hover:text-slate-600 hover:ring-slate-300 disabled:opacity-60"
      >
        <span className="inline-flex items-center gap-1 group-hover:hidden">
          {/* O visto "salta" ao marcar: a confirmação visível de que o clique pegou. */}
          <CheckIcon className="size-4 animate-pop" /> {done}
        </span>
        <span className="hidden group-hover:inline">Desfazer</span>
      </button>
    )

  return (
    <button
      onClick={onClick}
      disabled={busy}
      aria-label={`${verb} ${entry.description}`}
      className="inline-flex min-h-9 min-w-[4.75rem] items-center justify-center rounded-lg bg-white px-2.5 text-sm font-semibold text-slate-800 ring-1 ring-slate-300 pressable hover:bg-brand-50 hover:text-brand-800 hover:ring-brand-600 disabled:opacity-60"
    >
      {busy ? '…' : verb}
    </button>
  )
}
