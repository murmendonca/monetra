import { useId, useState, type FormEvent, type ReactNode } from 'react'
import { Alert } from '@/components/ui/Alert'
import { formatAmountInput, formatCurrency, monthLabel, maskAmount, onlyDigits, parseCurrency, shiftMonth } from '@/lib/format'
import type { Category, Entry, EntryInput, EntryKind, FollowingCopy, Group, NewPurchaseInput } from '@/models/month'
import { findSimilar, visibleMatches, type Match, type MonthItem } from '@/lib/duplicates'
import { DuplicateWarning, type DuplicateAction } from './DuplicateWarning'
import type { InstallmentPlan, TemplateData } from '@/models/templates'
import { InstallmentAmountsField } from '@/components/templates/InstallmentAmountsField'
import { amountsToInputs, parseAmounts, resizeAmounts } from '@/lib/installmentAmounts'

type Kind = 'expense' | 'income' | 'reserve' | 'card'
type Repeat = 'once' | 'monthly' | 'installments'

/** O que o formulário pede para salvar; quem chama decide qual endpoint usar. */
export type EntrySubmission =
  /** scope "following": também atualiza o fixo/parcelamento e os meses seguintes ainda não pagos. */
  /** planTotal: num parcelamento, o novo total de parcelas (só quando mudou). */
  /** planAmounts: parcela de parcelamento com "Valores diferentes por parcela": o valor de cada parcela (vazio = volta a ter um valor só). */
  | { type: 'entry'; input: EntryInput; paid: boolean; scope: 'this' | 'following'; planTotal?: number; planAmounts?: number[] }
  /** months: quantos meses lançar (nulo = sem fim). */
  | { type: 'recurrence'; input: TemplateData & { months: number | null } }
  /** firstInstallmentNumber: parcela que cai neste mês (algo já em andamento começa na 3 de 10, por exemplo). */
  | { type: 'plan'; input: Omit<TemplateData, 'amount'> & { installmentAmount: number; installmentAmounts?: number[]; totalInstallments: number; firstInstallmentNumber: number } }
  | { type: 'purchase'; billId: number; input: NewPurchaseInput }
  /** "Atualizar este": em vez de lançar outro, aplica o que foi digitado num lançamento que já existe no mês. */
  | { type: 'update-existing'; entryId: number; input: EntryInput }

interface EntryFormProps {
  /** id do <form>: os botões de salvar ficam no rodapé fixo da gaveta, fora do form. */
  formId: string
  year: number
  month: number
  groups: Group[]
  /** Faturas de cartão deste mês, para "Compra no cartão". */
  bills: Entry[]
  /** Dia de fechamento por cartão (cardId → dia), para avisar quando a compra já vai para a próxima fatura. */
  closingDays?: Map<number, number>
  /** Descrições já usadas no mês, sugeridas enquanto digita. */
  suggestions: string[]
  entry?: Entry
  defaultGroupId?: number
  error?: string
  onSubmit: (submission: EntrySubmission, keepOpen: boolean) => void
  /** Resumo da série (fixo/parcelamento) mostrado no topo da edição. */
  series?: ReactNode
  /** Parcelamento do lançamento em edição (quando é uma parcela), para editar o valor de cada parcela. */
  plan?: InstallmentPlan
  /** Lançamento avulso em edição: as cópias dele nos meses seguintes (para perguntar se o novo valor vale para elas). */
  followingCopies?: FollowingCopy[]
  /** O que já existe no mês (lançamentos e compras das faturas), para avisar de possível repetição. */
  monthItems?: MonthItem[]
  /** "Abrir" um lançamento parecido: troca a gaveta para ele (ou para a fatura, se for compra). */
  onOpenExisting?: (entry: Entry) => void
  /** Cria um grupo sem sair do formulário; sem isso, a opção "+ Novo grupo" não aparece. */
  onCreateGroup?: (name: string, kind: EntryKind) => Promise<Group>
  categories: Category[]
  onCreateCategory?: (name: string) => Promise<Category>
}

const shortMonths = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez']

/** "parcela 6/10" (ou "6//10") anotado na observação, como vem da planilha importada. */
const notedInstallmentPattern = /parcela\s*(\d{1,3})\s*\/{1,2}\s*(\d{1,3})/i

/** O que acontece ao mudar o total de parcelas, a partir da parcela que está sendo editada. */
function planTotalHint(year: number, month: number, current: number, oldTotal: number, newTotal: number) {
  const label = (n: number) => {
    const m = shiftMonth(year, month, n - current)
    return `${shortMonths[m.month - 1]}/${String(m.year).slice(2)}`
  }
  if (newTotal > oldTotal)
    return newTotal - oldTotal === 1
      ? `Entra a parcela ${newTotal} em ${label(newTotal)}. A última passa a ser em ${label(newTotal)}.`
      : `Entram as parcelas ${oldTotal + 1} a ${newTotal}, de ${label(oldTotal + 1)} a ${label(newTotal)}.`
  if (newTotal === current) return `Esta passa a ser a última parcela. As parcelas ${current + 1} a ${oldTotal} saem dos meses seguintes.`
  return oldTotal - newTotal === 1
    ? `A parcela ${oldTotal} (${label(oldTotal)}) sai. A última passa a ser em ${label(newTotal)}.`
    : `As parcelas ${newTotal + 1} a ${oldTotal} saem (${label(newTotal + 1)} a ${label(oldTotal)}). A última passa a ser em ${label(newTotal)}.`
}

/** Valores do parcelamento para os campos, com o desta parcela vindo do lançamento (pode ter sido mudado só neste mês). */
function planAmountInputs(plan: InstallmentPlan, number: number, current: string) {
  const values = plan.installmentAmounts
    ? amountsToInputs(plan.installmentAmounts)
    : Array.from({ length: plan.totalInstallments }, () => formatAmountInput(plan.installmentAmount))
  if (current) values[number - 1] = current
  return values
}

/** Tira o "parcela 6/10" da observação quando o lançamento vira parcelamento (o número passa a aparecer sozinho). */
function withoutNotedInstallment(notes: string) {
  return notes
    .replace(notedInstallmentPattern, '')
    .replace(/^[\s;,·-]+|[\s;,·-]+$/g, '')
    .replace(/\s*[;,]\s*[;,]\s*/g, '; ')
}

function Segmented<T extends string>({ label, value, options, onChange }: { label: string; value: T | null; options: [T, string][]; onChange: (v: T) => void }) {
  return (
    <div role="radiogroup" aria-label={label} className="flex rounded-lg bg-slate-100 p-0.5 text-sm">
      {options.map(([key, text]) => (
        <button
          key={key}
          type="button"
          role="radio"
          aria-checked={value === key}
          onClick={() => onChange(key)}
          className={`pressable min-h-9 min-w-0 flex-1 rounded-md px-2 py-1 leading-tight font-medium ${
            value === key ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
          }`}
        >
          {text}
        </button>
      ))}
    </div>
  )
}

/** "dez/26 e jan/27"; com muitos meses, "dez/26 a mai/27". */
function monthList(copies: FollowingCopy[]) {
  const label = (c: FollowingCopy) => `${shortMonths[c.month - 1]}/${String(c.year).slice(2)}`
  if (copies.length <= 3)
    return copies
      .map(label)
      .join(', ')
      .replace(/, ([^,]*)$/, ' e $1')
  return `${label(copies[0])} a ${label(copies[copies.length - 1])}`
}

/** Pergunta "só este mês ou este e os próximos" ao editar algo que se repete nos meses seguintes. */
function ScopeQuestion({
  title,
  value,
  missing,
  hint,
  onChange,
}: {
  title: string
  value: 'this' | 'following' | null
  missing: boolean
  hint: string | null
  onChange: (v: 'this' | 'following') => void
}) {
  return (
    <div className={`space-y-2 rounded-xl bg-sky-50 p-3 ${missing ? 'ring-2 ring-red-300' : ''}`}>
      <p className="text-sm font-medium text-sky-950">{title}</p>
      {/* Botões com contorno (e não o segmentado cinza): sem nada escolhido ainda, precisam parecer clicáveis. */}
      <div role="radiogroup" aria-label="Aplicar a mudança em" className="grid grid-cols-2 gap-2">
        {(
          [
            ['this', 'Só este mês'],
            ['following', 'Este e os próximos'],
          ] as const
        ).map(([key, text]) => {
          const selected = value === key
          return (
            <button
              key={key}
              type="button"
              role="radio"
              aria-checked={selected}
              onClick={() => onChange(key)}
              className={`pressable flex min-h-11 items-center justify-center rounded-lg px-2 text-sm leading-tight font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 ${
                selected ? 'bg-brand-50 text-brand-800 ring-2 ring-brand-600' : 'bg-white text-slate-800 shadow-sm ring-1 ring-slate-300 hover:bg-slate-50 hover:ring-slate-400'
              }`}
            >
              {text}
            </button>
          )
        })}
      </div>
      {hint && <p className="text-xs text-sky-900">{hint}</p>}
      {missing && <p className="text-xs font-medium text-red-700">Escolha uma das opções para salvar.</p>}
    </div>
  )
}

function Chips({ label, children }: { label: string; children: ReactNode }) {
  return (
    <fieldset>
      <legend className="mb-1.5 text-sm font-medium text-slate-700">{label}</legend>
      <div className="flex flex-wrap gap-1.5">{children}</div>
    </fieldset>
  )
}

function Chip({ selected, onClick, children }: { selected: boolean; onClick: () => void; children: ReactNode }) {
  return (
    <button
      type="button"
      aria-pressed={selected}
      onClick={onClick}
      className={`pressable min-h-9 rounded-full px-3 text-sm font-medium ring-1 ${
        selected ? 'bg-brand-50 text-brand-800 ring-brand-600' : 'bg-white text-slate-700 ring-slate-300 hover:bg-slate-50'
      }`}
    >
      {children}
    </button>
  )
}

const inputClass =
  'block min-h-11 w-full rounded-lg border border-slate-300 bg-white px-3 text-base text-slate-900 placeholder:text-slate-400 focus:border-brand-600 focus:outline-none focus:ring-2 focus:ring-brand-600/30'

export function EntryForm({
  formId,
  year,
  month,
  groups: baseGroups,
  bills,
  closingDays,
  suggestions,
  entry,
  defaultGroupId,
  error,
  onSubmit,
  onCreateGroup,
  categories: baseCategories,
  onCreateCategory,
  series,
  plan,
  followingCopies,
  monthItems,
  onOpenExisting,
}: EntryFormProps) {
  // Grupos criados aqui aparecem na hora, antes de a lista do servidor recarregar.
  const [createdGroups, setCreatedGroups] = useState<Group[]>([])
  const groups = [...baseGroups, ...createdGroups.filter((c) => !baseGroups.some((g) => g.id === c.id))]
  const editing = entry !== undefined
  const defaultGroup = groups.find((g) => g.id === (entry?.groupId ?? defaultGroupId))
  const startKind = entry?.kind ?? defaultGroup?.kind
  const [kind, setKind] = useState<Kind>(startKind === 'Income' ? 'income' : startKind === 'Reserve' ? 'reserve' : 'expense')
  const entryKind: EntryKind = kind === 'income' ? 'Income' : kind === 'reserve' ? 'Reserve' : 'Expense'
  const kindGroups = groups.filter((g) => (g.active || g.id === entry?.groupId) && g.kind === entryKind)

  const [groupId, setGroupId] = useState(defaultGroup?.id ?? 0)
  const [billId, setBillId] = useState(bills[0]?.id ?? 0)
  const [description, setDescription] = useState(entry?.description ?? '')
  const [amount, setAmount] = useState(entry ? formatAmountInput(entry.amount) : '')
  const [dueDay, setDueDay] = useState(entry?.dueDay?.toString() ?? '')
  const [notes, setNotes] = useState(entry?.notes ?? '')
  const [repeat, setRepeat] = useState<Repeat>('once')
  // Na edição, "parcela 6/10" anotada na observação já preenche a parcela atual e o total.
  const notedInstallment = entry?.notes?.match(notedInstallmentPattern)
  const [parcels, setParcels] = useState(notedInstallment?.[2] ?? '2')
  const [currentParcel, setCurrentParcel] = useState(notedInstallment?.[1] ?? '1')
  // "Valores diferentes por parcela": um valor por parcela. Nulo = ainda não mexeu (numa parcela, segue o parcelamento).
  const [variableChoice, setVariable] = useState<boolean | null>(null)
  const [amountValues, setAmountValues] = useState<string[]>([])
  // Parcela de um parcelamento: o total pode mudar (aumentar lança as que faltam, diminuir tira as do fim).
  const [planTotalText, setPlanTotalText] = useState(entry?.installmentTotal?.toString() ?? '')
  const [limited, setLimited] = useState(false)
  const [monthsText, setMonthsText] = useState('3')
  const [paid, setPaid] = useState(false)
  // Nulo = ainda não respondeu. Quando o valor muda, a pessoa precisa escolher antes de salvar.
  const [scope, setScope] = useState<'this' | 'following' | null>(null)
  const [scopeMissing, setScopeMissing] = useState(false)
  const [categoryId, setCategoryId] = useState<number | null>(entry?.categoryId ?? null)
  const [createdCategories, setCreatedCategories] = useState<Category[]>([])
  const categories = [...baseCategories, ...createdCategories.filter((c) => !baseCategories.some((b) => b.id === c.id))].filter((c) => c.active || c.id === entry?.categoryId)
  const linked = entry ? (entry.recurrenceId ? 'fixo' : entry.installmentPlanId ? 'parcelamento' : null) : null
  /** Lançamento avulso sendo editado: pode virar parcelamento ou fixo. */
  const convertible = editing && !linked && entry.cardId === null
  const converting = convertible && repeat === 'installments'
  const makingFixed = convertible && repeat === 'monthly'
  const amountChanged = editing && parseCurrency(amount) !== null && parseCurrency(amount) !== entry.amount
  const installmentNumber = linked === 'parcelamento' ? entry?.installmentNumber : null
  const planTotal = Number(planTotalText) || 0
  const planTotalChanged = installmentNumber != null && entry?.installmentTotal != null && planTotal !== entry.installmentTotal
  const parcelCount = Math.max(2, Math.min(480, Number(parcels) || 2))
  const currentNumber = Math.max(1, Number(currentParcel) || 1)
  // Parcela de um parcelamento (fora do cartão) com o parcelamento já carregado: dá para editar o valor de cada parcela.
  const planParcel = installmentNumber != null && plan !== undefined && plan.cardId === null ? installmentNumber : null
  const planWasVariable = !!plan?.installmentAmounts
  const variable = variableChoice ?? (planParcel !== null && planWasVariable)
  const offersVariable = kind !== 'card' && ((!editing && repeat === 'installments') || converting || planParcel !== null)
  const variableOn = offersVariable && variable
  // Lista mostrada: da parcela atual (ou da 1, num parcelado novo) até o total.
  const amountsTotal = planParcel !== null ? (planTotal >= planParcel && planTotal <= 480 ? planTotal : (entry?.installmentTotal ?? planParcel)) : parcelCount
  const firstShown = planParcel ?? Math.min(currentNumber, parcelCount)
  const shownAmounts = resizeAmounts(amountValues.length ? amountValues : planParcel !== null ? planAmountInputs(plan!, planParcel, amount) : [], amountsTotal, amount)
  const variableAmounts = variableOn ? parseAmounts(shownAmounts) : null
  // Com valores diferentes, o valor "do lançamento" é o da parcela dele (num parcelado novo, a primeira).
  const parsedAmount = variableOn ? (variableAmounts?.[firstShown - 1] ?? null) : parseCurrency(amount)
  /** Parcela com valores diferentes (ou que deixou de ter): os valores vão para o parcelamento. */
  const sendsPlanAmounts = planParcel !== null && (variableOn || planWasVariable)
  const copies = convertible && repeat === 'once' ? (followingCopies ?? []) : []
  const asksCopies = amountChanged && copies.length > 0
  /** Mudou o valor de um fixo/parcelamento ou de um avulso que se repete: precisa dizer até onde vale. */
  // Com valores diferentes por parcela, cada valor já diz onde vale: não precisa perguntar.
  const needsScope = (linked !== null && amountChanged && !variableOn) || asksCopies
  const shownScope = scope ?? (needsScope ? null : 'this')
  const [localError, setLocalError] = useState<string | null>(null)
  // Possível repetição: o que confirmou ser outro (chave dos parecidos), e o avulso que a compra no cartão substitui.
  const [ackKey, setAckKey] = useState('')
  const [duplicateMissing, setDuplicateMissing] = useState(false)
  const [replacing, setReplacing] = useState<MonthItem | null>(null)

  // Ao trocar de tipo, o grupo escolhido pode não valer mais: cai no primeiro do tipo.
  const effectiveGroupId = kindGroups.some((g) => g.id === groupId) ? groupId : (kindGroups[0]?.id ?? 0)
  const monthCount = Math.max(1, Math.min(480, Number(monthsText) || 1))
  const isCard = kind === 'card'
  const allowsPaid = !editing && !isCard && repeat === 'once'

  const matches: Match[] = monthItems
    ? findSimilar(monthItems, { kind: isCard ? 'Expense' : entryKind, description, amount: parsedAmount }, entry ? [`e${entry.id}`] : isCard ? [`e${billId}`] : [])
    : []
  const strongKey = visibleMatches(matches, true)
    .filter((m) => m.reason !== 'amount')
    .map((m) => m.item.key)
    .join(',')
  const replacingNow = isCard && !editing && bills.length > 0 ? replacing : null
  const needsDuplicateAnswer = !editing && strongKey !== '' && ackKey !== strongKey && replacingNow === null

  // Compra feita hoje, depois do fechamento da fatura deste mês: o certo é lançar na fatura do mês seguinte.
  const selectedBill = bills.find((b) => b.id === billId)
  const closingDay = selectedBill?.cardId ? closingDays?.get(selectedBill.cardId) : undefined
  const [today] = useState(() => new Date())
  const viewingCurrentMonth = today.getFullYear() === year && today.getMonth() + 1 === month
  const closedWarning =
    isCard && !editing && closingDay && viewingCurrentMonth && today.getDate() > closingDay
      ? `A fatura ${selectedBill?.description} fechou dia ${closingDay}. Compras feitas a partir de agora entram na fatura de ${monthLabel(shiftMonth(year, month, 1).year, shiftMonth(year, month, 1).month).toLowerCase()}: abra o próximo mês para lançar lá.`
      : null

  function preview() {
    if (parsedAmount === null) return null
    const value = formatCurrency(parsedAmount)
    if (makingFixed) {
      const sameName = followingCopies?.length ? ' Os lançamentos iguais já feitos nos próximos meses passam a fazer parte dele.' : ''
      if (!limited) return `Este lançamento vira fixo: entra todo mês a partir de ${monthLabel(year, month).toLowerCase()}, até você encerrar.${sameName}`
      const last = shiftMonth(year, month, monthCount - 1)
      return monthCount === 1
        ? `Este lançamento vira fixo só em ${monthLabel(year, month).toLowerCase()}.`
        : `Este lançamento vira fixo por ${monthCount} meses, de ${shortMonths[month - 1]}/${String(year).slice(2)} a ${shortMonths[last.month - 1]}/${String(last.year).slice(2)}.${sameName}`
    }
    if (repeat === 'monthly' && limited) {
      const last = shiftMonth(year, month, monthCount - 1)
      return monthCount === 1
        ? `Entra só em ${monthLabel(year, month).toLowerCase()}: ${value}.`
        : `${value} por mês durante ${monthCount} meses, de ${shortMonths[month - 1]}/${String(year).slice(2)} a ${shortMonths[last.month - 1]}/${String(last.year).slice(2)} (total ${formatCurrency(parsedAmount * monthCount)}).`
    }
    if (repeat === 'monthly') return `Entra todo mês a partir de ${monthLabel(year, month).toLowerCase()}, até você encerrar: ${value} por mês.`
    if (converting) {
      if (currentNumber > parcelCount) return null
      if (currentNumber === parcelCount) return `Este lançamento vira a última parcela (${parcelCount}/${parcelCount}). Nada é lançado nos meses seguintes.`
      const next = shiftMonth(year, month, 1)
      const last = shiftMonth(year, month, parcelCount - currentNumber)
      const each = variableOn ? 'com os valores da lista' : `de ${value}`
      return `Este lançamento vira a parcela ${currentNumber}/${parcelCount}. As parcelas ${currentNumber + 1} a ${parcelCount}, ${each}, entram de ${shortMonths[next.month - 1]}/${String(next.year).slice(2)} a ${shortMonths[last.month - 1]}/${String(last.year).slice(2)}; os meses anteriores não mudam.`
    }
    if (repeat === 'installments') {
      if (currentNumber > parcelCount) return null
      // Começando no meio (parcela 3 de 10): só entram as que faltam, a partir deste mês.
      const remaining = parcelCount - currentNumber + 1
      const last = shiftMonth(year, month, remaining - 1)
      const period =
        remaining === 1
          ? `só em ${shortMonths[month - 1]}/${String(year).slice(2)}`
          : `de ${shortMonths[month - 1]}/${String(year).slice(2)} a ${shortMonths[last.month - 1]}/${String(last.year).slice(2)}`
      const which =
        currentNumber === 1 ? `${parcelCount} parcelas` : remaining === 1 ? `Última parcela (${parcelCount}/${parcelCount})` : `Parcelas ${currentNumber} a ${parcelCount}`
      if (variableOn && variableAmounts)
        return `${which} de valores diferentes (${currentNumber === 1 ? 'total' : 'falta'} ${formatCurrency(variableAmounts.slice(currentNumber - 1).reduce((a, b) => a + b, 0))}), ${period}.`
      return `${which} de ${value} (${currentNumber === 1 ? 'total' : 'falta'} ${formatCurrency(parsedAmount * remaining)}), ${period}.`
    }
    return null
  }

  function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const keepOpen = (e.nativeEvent as SubmitEvent).submitter?.dataset.keep === 'true'
    if (variableOn && !variableAmounts) return setLocalError('Informe o valor de cada parcela, por exemplo 1.234,56.')
    if (parsedAmount === null || parsedAmount <= 0) return setLocalError('Informe um valor válido, por exemplo 1.234,56.')
    if (!description.trim()) return setLocalError('Informe uma descrição.')
    if (needsDuplicateAnswer) {
      setDuplicateMissing(true)
      return setLocalError('Parece que isto já está lançado. Escolha uma opção no aviso abaixo da descrição.')
    }
    if (needsScope && scope === null) {
      setScopeMissing(true)
      return setLocalError('Escolha se o novo valor vale só para este mês ou também para os próximos.')
    }
    setLocalError(null)

    const base = { description: description.trim(), notes: notes.trim() || null, categoryId: kind === 'reserve' ? null : categoryId }
    const day = dueDay ? Number(dueDay) : null

    if (!editing && repeat === 'installments' && currentNumber > parcelCount) return setLocalError('A parcela deste mês não pode passar do total de parcelas.')

    if (isCard) {
      if (!billId) return setLocalError('Escolha a fatura do cartão.')
      return onSubmit(
        {
          type: 'purchase',
          billId,
          input: {
            description: base.description,
            amount: parsedAmount,
            purchaseDate: null,
            installments: repeat === 'installments' ? parcelCount : 1,
            currentInstallment: repeat === 'installments' ? currentNumber : 1,
            categoryId,
            replacesEntryId: replacingNow?.entry.id ?? null,
          },
        },
        keepOpen,
      )
    }
    if (!effectiveGroupId) return setLocalError('Escolha um grupo.')
    const common = { ...base, groupId: effectiveGroupId, dueDay: day }
    if (!editing && repeat === 'monthly') return onSubmit({ type: 'recurrence', input: { ...common, amount: parsedAmount, months: limited ? monthCount : null } }, keepOpen)
    if (!editing && repeat === 'installments')
      return onSubmit(
        {
          type: 'plan',
          input: {
            ...common,
            installmentAmount: parsedAmount,
            installmentAmounts: variableAmounts ?? undefined,
            totalInstallments: parcelCount,
            firstInstallmentNumber: currentNumber,
          },
        },
        keepOpen,
      )
    if (makingFixed)
      return onSubmit(
        {
          type: 'entry',
          input: { ...common, amount: parsedAmount, makeRecurring: true, recurringMonths: limited ? monthCount : null },
          paid,
          scope: 'this',
        },
        keepOpen,
      )
    if (converting) {
      if (currentNumber > parcelCount) return setLocalError('A parcela atual não pode passar do total de parcelas.')
      const cleanNotes = withoutNotedInstallment(notes.trim())
      return onSubmit(
        {
          type: 'entry',
          input: {
            ...common,
            notes: cleanNotes || null,
            amount: parsedAmount,
            currentInstallment: currentNumber,
            totalInstallments: parcelCount,
            installmentAmounts: variableAmounts ?? undefined,
          },
          paid,
          scope: 'this',
        },
        keepOpen,
      )
    }
    if (planTotalChanged && installmentNumber != null && (planTotal < installmentNumber || planTotal > 480))
      return setLocalError(
        planTotal < installmentNumber
          ? `Este lançamento é a parcela ${installmentNumber}: o total não pode ser menor que ${installmentNumber}.`
          : 'O total pode ter no máximo 480 parcelas.',
      )
    onSubmit(
      {
        type: 'entry',
        input: { ...common, amount: parsedAmount, applyAmountToFollowing: asksCopies && scope === 'following' },
        paid,
        scope: linked ? (scope ?? 'this') : 'this',
        planTotal: planTotalChanged ? planTotal : undefined,
        planAmounts: sendsPlanAmounts ? (variableAmounts ?? []) : undefined,
      },
      keepOpen,
    )
  }

  function handleDuplicate(action: DuplicateAction, match: Match) {
    if (action === 'open') return onOpenExisting?.(match.item.entry)
    if (action === 'replace') {
      setReplacing(match.item)
      setDuplicateMissing(false)
      return setLocalError(null)
    }
    // "Atualizar este": o que foi digitado vai para o lançamento existente, no lugar de criar outro.
    if (parsedAmount === null || parsedAmount <= 0) return setLocalError('Informe um valor válido, por exemplo 1.234,56.')
    if (!description.trim()) return setLocalError('Informe uma descrição.')
    if (!effectiveGroupId) return setLocalError('Escolha um grupo.')
    const existing = match.item.entry
    onSubmit(
      {
        type: 'update-existing',
        entryId: existing.id,
        input: {
          groupId: effectiveGroupId,
          description: description.trim(),
          amount: parsedAmount,
          dueDay: dueDay ? Number(dueDay) : existing.dueDay,
          notes: notes.trim() || existing.notes,
          categoryId: categoryId ?? existing.categoryId,
        },
      },
      false,
    )
  }

  const text = preview()

  return (
    <form id={formId} onSubmit={handleSubmit} className="space-y-4">
      {(localError || error) && <Alert>{localError ?? error}</Alert>}

      {series}

      {!editing && (
        <Segmented
          label="Tipo de lançamento"
          value={kind}
          onChange={(k) => {
            setKind(k)
            if (k === 'card' && repeat === 'monthly') setRepeat('once')
          }}
          options={[
            ['expense', 'Despesa'],
            ['income', 'Entrada'],
            ['reserve', 'Reserva'],
            ['card', 'Compra no cartão'],
          ]}
        />
      )}

      {/* Repetição vem antes do valor: em "Parcelado" com valores diferentes, o valor vira a lista das parcelas. */}
      {convertible && (
        <div className="min-w-0">
          <span className="mb-1 block text-sm font-medium text-slate-700">Repetição</span>
          <Segmented
            label="Repetição"
            value={repeat}
            onChange={setRepeat}
            options={[
              ['once', 'Só este mês'],
              ['monthly', 'Fixo'],
              ['installments', 'Parcelado'],
            ]}
          />
        </div>
      )}
      {!editing && (
        <div className="min-w-0">
          <span className="mb-1 block text-sm font-medium text-slate-700">Repetição</span>
          <Segmented
            label="Repetição"
            value={repeat}
            onChange={setRepeat}
            options={
              isCard
                ? [
                    ['once', 'À vista'],
                    ['installments', 'Parcelado'],
                  ]
                : [
                    ['once', 'Só este mês'],
                    ['monthly', 'Fixo'],
                    ['installments', 'Parcelado'],
                  ]
            }
          />
        </div>
      )}

      {(makingFixed || (!editing && repeat === 'monthly' && !isCard)) && (
        <div className="space-y-2">
          <span className="block text-sm font-medium text-slate-700">Até quando</span>
          <Segmented
            label="Até quando"
            value={limited ? 'limited' : 'forever'}
            onChange={(v) => setLimited(v === 'limited')}
            options={[
              ['forever', 'Até eu encerrar'],
              ['limited', 'Por alguns meses'],
            ]}
          />
          {limited && (
            <div className="flex items-center gap-2">
              <label htmlFor={`${formId}-months`} className="text-sm text-slate-700">
                Repetir por
              </label>
              <input
                id={`${formId}-months`}
                type="text"
                inputMode="numeric"
                pattern="[0-9]*"
                value={monthsText}
                onChange={(e) => setMonthsText(onlyDigits(e.target.value))}
                className={inputClass.replace('w-full', 'w-20')}
              />
              <span className="text-sm text-slate-700">{monthCount === 1 ? 'mês' : 'meses'}</span>
            </div>
          )}
        </div>
      )}

      {!editing && repeat === 'installments' && (
        <div className="space-y-1.5">
          {/* "Parcela 3 de 10": algo que já vinha sendo pago entra a partir da parcela deste mês. */}
          <div className="flex items-end gap-2">
            <div className="w-24">
              <label htmlFor={`${formId}-first-parcel`} className="mb-1 block text-sm font-medium text-slate-700">
                Parcela
              </label>
              <input
                id={`${formId}-first-parcel`}
                type="text"
                inputMode="numeric"
                pattern="[0-9]*"
                value={currentParcel}
                onChange={(e) => setCurrentParcel(onlyDigits(e.target.value))}
                className={inputClass}
              />
            </div>
            <span className="pb-3 text-sm text-slate-500">de</span>
            <div className="w-24">
              <label htmlFor={`${formId}-parcels`} className="mb-1 block text-sm font-medium text-slate-700">
                Total
              </label>
              <input
                id={`${formId}-parcels`}
                type="text"
                inputMode="numeric"
                pattern="[0-9]*"
                value={parcels}
                onChange={(e) => setParcels(onlyDigits(e.target.value))}
                className={inputClass}
              />
            </div>
          </div>
          <p className="text-xs text-slate-500">
            {currentNumber > 1 ? `Já em andamento: este mês é a parcela ${currentNumber}. ` : ''}
            {isCard ? 'As próximas parcelas entram nas faturas dos meses seguintes.' : 'As próximas parcelas entram nos meses seguintes.'}
          </p>
        </div>
      )}

      {converting && (
        <div className="flex items-end gap-2">
          <div className="w-24">
            <label htmlFor={`${formId}-current-parcel`} className="mb-1 block text-sm font-medium text-slate-700">
              Parcela
            </label>
            <input
              id={`${formId}-current-parcel`}
              type="text"
              inputMode="numeric"
              pattern="[0-9]*"
              value={currentParcel}
              onChange={(e) => setCurrentParcel(onlyDigits(e.target.value))}
              className={inputClass}
            />
          </div>
          <span className="pb-3 text-sm text-slate-500">de</span>
          <div className="w-24">
            <label htmlFor={`${formId}-total-parcels`} className="mb-1 block text-sm font-medium text-slate-700">
              Total
            </label>
            <input
              id={`${formId}-total-parcels`}
              type="text"
              inputMode="numeric"
              pattern="[0-9]*"
              value={parcels}
              onChange={(e) => setParcels(onlyDigits(e.target.value))}
              className={inputClass}
            />
          </div>
        </div>
      )}

      {installmentNumber != null && entry?.installmentTotal != null && (
        <div className="space-y-2">
          <div className="flex items-end gap-2">
            <div className="w-24">
              <span className="mb-1 block text-sm font-medium text-slate-700">Parcela</span>
              <p className="flex min-h-11 items-center rounded-lg bg-slate-100 px-3 text-base text-slate-700 tabular-nums">{installmentNumber}</p>
            </div>
            <span className="pb-3 text-sm text-slate-500">de</span>
            <div className="w-24">
              <label htmlFor={`${formId}-plan-total`} className="mb-1 block text-sm font-medium text-slate-700">
                Total
              </label>
              <input
                id={`${formId}-plan-total`}
                type="text"
                inputMode="numeric"
                pattern="[0-9]*"
                value={planTotalText}
                onChange={(e) => setPlanTotalText(onlyDigits(e.target.value))}
                className={inputClass}
              />
            </div>
          </div>
          {planTotalChanged && planTotal >= installmentNumber && planTotal <= 480 && (
            <p className="rounded-lg bg-slate-50 px-3 py-2.5 text-sm text-slate-600">{planTotalHint(year, month, installmentNumber, entry.installmentTotal, planTotal)}</p>
          )}
        </div>
      )}

      {offersVariable && (
        <InstallmentAmountsField
          enabled={variable}
          onToggle={(on) => {
            setVariable(on)
            if (on) setAmountValues(shownAmounts)
            else if (shownAmounts[firstShown - 1]) setAmount(shownAmounts[firstShown - 1])
          }}
          values={shownAmounts}
          onChange={setAmountValues}
          firstNumber={firstShown}
          firstYear={year}
          firstMonth={month}
        />
      )}

      {planParcel !== null && planWasVariable && !variableOn && parsedAmount !== null && (
        <p className="rounded-lg bg-slate-50 px-3 py-2.5 text-sm text-slate-600">
          Ao salvar, as parcelas voltam a ter um valor só: as próximas passam a ser de {formatCurrency(parsedAmount)}.
        </p>
      )}

      {/* Com valores diferentes por parcela, os valores ficam na lista das parcelas. */}
      <div hidden={variableOn}>
        <label htmlFor={`${formId}-amount`} className="mb-1 block text-sm font-medium text-slate-700">
          {repeat === 'installments' ? 'Valor de cada parcela' : 'Valor'}
        </label>
        <div className="flex items-baseline gap-2 rounded-xl border border-slate-300 px-3 py-2 focus-within:border-brand-600 focus-within:ring-2 focus-within:ring-brand-600/30">
          <span className="text-lg font-semibold text-slate-400">R$</span>
          <input
            id={`${formId}-amount`}
            inputMode="numeric"
            autoComplete="off"
            autoFocus={!editing}
            value={amount}
            onChange={(e) => setAmount(maskAmount(e.target.value))}
            placeholder="0,00"
            className="w-full min-w-0 bg-transparent text-3xl font-bold tracking-tight text-slate-900 tabular-nums outline-none placeholder:text-slate-300"
          />
        </div>
      </div>

      <div>
        <label htmlFor={`${formId}-desc`} className="mb-1 block text-sm font-medium text-slate-700">
          Descrição
        </label>
        <input
          id={`${formId}-desc`}
          required
          maxLength={120}
          list={`${formId}-suggestions`}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder={isCard ? 'Ex.: Mercado' : kind === 'income' ? 'Ex.: Salário' : kind === 'reserve' ? 'Ex.: Reserva de emergência' : 'Ex.: Aluguel'}
          className={inputClass}
        />
        <datalist id={`${formId}-suggestions`}>
          {suggestions.map((s) => (
            <option key={s} value={s} />
          ))}
        </datalist>
      </div>

      {replacingNow ? (
        <div className="flex items-start justify-between gap-3 rounded-xl bg-violet-50 p-3 text-sm text-violet-950 ring-1 ring-violet-200">
          <p>
            Ao salvar, <strong>“{replacingNow.description}”</strong> ({replacingNow.where}, {formatCurrency(replacingNow.amount)}) sai do mês e entra esta compra na fatura{' '}
            {bills.find((b) => b.id === billId)?.description ?? 'escolhida'}.
          </p>
          <button type="button" onClick={() => setReplacing(null)} className="min-h-9 shrink-0 rounded-lg px-2 text-sm font-semibold text-violet-800 hover:bg-violet-100">
            Desfazer
          </button>
        </div>
      ) : (
        <DuplicateWarning
          matches={matches}
          creating={!editing}
          card={isCard && bills.length > 0}
          acknowledged={strongKey !== '' && ackKey === strongKey}
          missing={duplicateMissing && needsDuplicateAnswer}
          onAcknowledge={() => {
            setAckKey(strongKey)
            setDuplicateMissing(false)
            setLocalError(null)
          }}
          onAction={handleDuplicate}
        />
      )}

      {isCard ? (
        bills.length === 0 ? (
          <p className="rounded-lg bg-amber-50 px-3 py-2.5 text-sm text-amber-900">Nenhuma fatura de cartão neste mês. Cadastre um cartão em Configurações › Cartões.</p>
        ) : (
          <>
            <Chips label="Fatura">
              {bills.map((b) => (
                <Chip key={b.id} selected={b.id === billId} onClick={() => setBillId(b.id)}>
                  {b.description}
                </Chip>
              ))}
            </Chips>
            {closedWarning && <p className="rounded-lg bg-amber-50 px-3 py-2.5 text-sm text-amber-900">{closedWarning}</p>}
          </>
        )
      ) : (
        <Chips label="Grupo">
          {kindGroups.map((g) => (
            <Chip key={g.id} selected={g.id === effectiveGroupId} onClick={() => setGroupId(g.id)}>
              {g.name}
            </Chip>
          ))}
          {onCreateGroup && (
            <NewItemChip
              label="+ Novo grupo"
              inputLabel={`Nome do novo grupo de ${kind === 'income' ? 'entradas' : kind === 'reserve' ? 'reserva' : 'despesas'}`}
              placeholder={kind === 'income' ? 'Ex.: Aluguéis recebidos' : kind === 'reserve' ? 'Ex.: Reserva de emergência' : 'Ex.: Moradia'}
              onCreate={async (name) => {
                const created = await onCreateGroup(name, entryKind)
                setCreatedGroups((list) => [...list, created])
                setGroupId(created.id)
              }}
            />
          )}
        </Chips>
      )}

      {(kind === 'expense' || kind === 'card') && (categories.length > 0 || onCreateCategory) && (
        <Chips label="Categoria (opcional)">
          <Chip selected={categoryId === null} onClick={() => setCategoryId(null)}>
            Sem categoria
          </Chip>
          {categories.map((c) => (
            <Chip key={c.id} selected={c.id === categoryId} onClick={() => setCategoryId(c.id)}>
              {c.name}
            </Chip>
          ))}
          {onCreateCategory && (
            <NewItemChip
              label="+ Nova categoria"
              inputLabel="Nome da nova categoria"
              placeholder="Ex.: Saúde"
              onCreate={async (name) => {
                const created = await onCreateCategory(name)
                setCreatedCategories((list) => [...list, created])
                setCategoryId(created.id)
              }}
            />
          )}
        </Chips>
      )}

      {!isCard && (
        <div className="max-w-32">
          <label htmlFor={`${formId}-due`} className="mb-1 block text-sm font-medium text-slate-700">
            {kind === 'income' ? 'Entra dia' : kind === 'reserve' ? 'Guardar dia' : 'Vence dia'}
          </label>
          <input
            id={`${formId}-due`}
            type="text"
            inputMode="numeric"
            pattern="[0-9]*"
            value={dueDay}
            onChange={(e) => setDueDay(onlyDigits(e.target.value))}
            placeholder="—"
            className={inputClass}
          />
        </div>
      )}

      {convertible && !converting && notedInstallment && (
        <p className="rounded-lg bg-sky-50 px-3 py-2.5 text-sm text-sky-900">
          A observação diz parcela {notedInstallment[1]}/{notedInstallment[2]}. Marque <strong>Parcelado</strong> para o Monetra lançar as próximas parcelas sozinho.
        </p>
      )}

      {text && <p className="rounded-lg bg-slate-50 px-3 py-2.5 text-sm text-slate-600">{text}</p>}

      {linked && (
        <ScopeQuestion
          title={amountChanged ? `O valor mudou e este lançamento é um ${linked}. Aplicar a mudança em:` : `Este lançamento é um ${linked}. Aplicar a mudança em:`}
          value={shownScope}
          missing={scopeMissing && scope === null}
          onChange={(v) => {
            setScope(v)
            setScopeMissing(false)
          }}
          hint={
            shownScope === 'this'
              ? variableOn
                ? `Os valores das parcelas valem para o parcelamento. O resto muda só ${monthLabel(year, month).toLowerCase()}.`
                : planTotalChanged
                  ? `Muda só ${monthLabel(year, month).toLowerCase()}, além do total de parcelas. Nos outros meses, só entram ou saem as parcelas do novo total.`
                  : `Muda só ${monthLabel(year, month).toLowerCase()}. Os outros meses continuam como estão.`
              : shownScope === 'following'
                ? `Muda ${monthLabel(year, month).toLowerCase()} e o ${linked} daqui em diante. Meses anteriores e o que já foi pago não mudam.`
                : null
          }
        />
      )}

      {asksCopies && parsedAmount !== null && (
        <ScopeQuestion
          title={`“${entry.description}” também está em ${copies.length === 1 ? 'mais 1 mês' : `mais ${copies.length} meses`} em aberto (${monthList(copies)}). Usar o novo valor em:`}
          value={scope}
          missing={scopeMissing && scope === null}
          onChange={(v) => {
            setScope(v)
            setScopeMissing(false)
          }}
          hint={
            scope === 'this'
              ? `Muda só ${monthLabel(year, month).toLowerCase()}. Os outros meses continuam como estão.`
              : scope === 'following'
                ? `${copies.every((c) => c.amount === copies[0].amount) ? `Os próximos passam de ${formatCurrency(copies[0].amount)} para ${formatCurrency(parsedAmount)}` : `Os próximos passam para ${formatCurrency(parsedAmount)}`}. Só o valor muda; o que já foi pago e os meses fechados ficam como estão.`
                : null
          }
        />
      )}

      {!isCard && (
        <div>
          <label htmlFor={`${formId}-notes`} className="mb-1 block text-sm font-medium text-slate-700">
            Observação <span className="font-normal text-slate-400">(opcional)</span>
          </label>
          <input id={`${formId}-notes`} maxLength={500} value={notes} onChange={(e) => setNotes(e.target.value)} className={inputClass} />
        </div>
      )}

      {allowsPaid && (
        <label className="flex min-h-12 cursor-pointer items-center justify-between gap-3 rounded-xl bg-slate-50 px-3.5 text-sm font-medium text-slate-800">
          {kind === 'income' ? 'Já recebi' : kind === 'reserve' ? 'Já guardei' : 'Já está pago'}
          <input type="checkbox" role="switch" checked={paid} onChange={(e) => setPaid(e.target.checked)} className="peer sr-only" />
          <span
            aria-hidden="true"
            className="relative h-6 w-10 shrink-0 rounded-full bg-slate-300 transition-colors peer-checked:bg-emerald-600 peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-brand-600 after:absolute after:top-0.5 after:left-0.5 after:size-5 after:rounded-full after:bg-white after:shadow after:transition-transform peer-checked:after:translate-x-4"
          />
        </label>
      )}
    </form>
  )
}

/** "+ Novo grupo" / "+ Nova categoria": abre um campo na própria lista; Enter cria sem enviar o lançamento. */
function NewItemChip({ label, inputLabel, placeholder, onCreate }: { label: string; inputLabel: string; placeholder: string; onCreate: (name: string) => Promise<void> }) {
  const [open, setOpen] = useState(false)
  const [name, setName] = useState('')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const inputId = useId()

  async function create() {
    if (!name.trim()) return
    setSaving(true)
    setError(null)
    try {
      await onCreate(name.trim())
      setName('')
      setOpen(false)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Não foi possível criar.')
    } finally {
      setSaving(false)
    }
  }

  if (!open)
    return (
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="pressable min-h-9 rounded-full border border-dashed border-brand-600/50 px-3 text-sm font-medium text-brand-700 hover:bg-brand-50"
      >
        {label}
      </button>
    )

  return (
    <div className="flex w-full flex-col gap-1.5">
      <div className="flex w-full items-center gap-2">
        <label className="sr-only" htmlFor={inputId}>
          {inputLabel}
        </label>
        <input
          id={inputId}
          autoFocus
          maxLength={60}
          value={name}
          onChange={(e) => setName(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault()
              void create()
            }
            if (e.key === 'Escape') {
              e.preventDefault()
              setOpen(false)
            }
          }}
          placeholder={placeholder}
          className="min-h-9 min-w-0 flex-1 rounded-lg border border-slate-300 px-3 text-base focus:border-brand-600 focus:ring-2 focus:ring-brand-600/30 focus:outline-none sm:text-sm"
        />
        <button
          type="button"
          onClick={() => void create()}
          disabled={saving}
          className="min-h-9 shrink-0 rounded-lg bg-brand-700 px-3 text-sm font-semibold text-white hover:bg-brand-800 disabled:opacity-60"
        >
          {saving ? '…' : 'Criar'}
        </button>
        <button type="button" onClick={() => setOpen(false)} className="min-h-9 shrink-0 rounded-lg px-2 text-sm text-slate-600 hover:bg-slate-100">
          Cancelar
        </button>
      </div>
      {error && <p className="text-xs font-medium text-red-700">{error}</p>}
    </div>
  )
}
