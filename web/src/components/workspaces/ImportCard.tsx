import { useRef, useState, type ChangeEvent } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { useSpreadsheetImport } from '@/hooks/useSpreadsheetImport'
import { useWorkspace } from '@/hooks/useWorkspace'
import { formatCurrency, monthLabel } from '@/lib/format'
import type { SpreadsheetMonthPreview, SpreadsheetMonthStatus } from '@/models/spreadsheetImport'

const statusText: Record<SpreadsheetMonthStatus, string> = {
  new: 'Novo',
  exists: 'Já existe',
  closed: 'Fechado',
  empty: 'Vazio',
}

const statusTone: Record<SpreadsheetMonthStatus, string> = {
  new: 'bg-brand-50 text-brand-800 ring-brand-200',
  exists: 'bg-amber-50 text-amber-900 ring-amber-200',
  closed: 'bg-slate-100 text-slate-600 ring-slate-200',
  empty: 'bg-slate-100 text-slate-500 ring-slate-200',
}

/** Diferença entre o total de gastos lido e o calculado pela própria planilha (fórmulas que deixam linhas de fora). */
function expenseDiff(m: SpreadsheetMonthPreview) {
  if (m.sheetExpense === null || m.entries === 0) return 0
  const diff = m.expense - m.sheetExpense
  return Math.abs(diff) >= 0.01 ? diff : 0
}

/** Importa a planilha de gastos mensais (.xlsx) para o espaço ativo: prévia mês a mês, depois grava. */
export function ImportCard() {
  const { active } = useWorkspace()
  const canEdit = active.role !== 'Viewer'
  const { preview, run } = useSpreadsheetImport(active.id)
  const inputRef = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState<File | null>(null)
  const [replace, setReplace] = useState(false)
  // Padrão ligado: meses futuros ficam para os fixos e parcelas do Monetra, sem lançamento em dobro.
  const [onlyUntilNow, setOnlyUntilNow] = useState(true)
  const [currentMonth] = useState(() => monthLabel(new Date().getFullYear(), new Date().getMonth() + 1))

  function reset() {
    setFile(null)
    setReplace(false)
    setOnlyUntilNow(true)
    preview.reset()
    run.reset()
    if (inputRef.current) inputRef.current.value = ''
  }

  function handleFile(e: ChangeEvent<HTMLInputElement>) {
    const chosen = e.target.files?.[0]
    if (!chosen) return
    run.reset()
    setReplace(false)
    setOnlyUntilNow(true)
    setFile(chosen)
    preview.mutate(chosen)
  }

  const months = preview.data?.months ?? []
  const futureCount = months.filter((m) => m.future).length
  const leavesOut = (m: SpreadsheetMonthPreview) => onlyUntilNow && m.future
  const included = months.filter((m) => !leavesOut(m))
  const count = (status: SpreadsheetMonthStatus) => included.filter((m) => m.status === status).length
  const toImport = count('new') + (replace ? count('exists') : 0)
  const result = run.data
  const lastImported = result?.months.filter((m) => m.status !== 'skipped').at(-1)

  return (
    <Card title="Importar planilha">
      <p className="-mt-2 mb-4 text-sm text-slate-500">
        Traga os meses da sua planilha de gastos (.xlsx) para “{active.name}”. Cada aba mensal vira um mês, com os valores em verde já marcados como pagos.
      </p>

      {!canEdit ? (
        <p className="rounded-lg bg-slate-50 px-3 py-4 text-sm text-slate-500">Só quem pode editar o espaço importa planilhas.</p>
      ) : result ? (
        <div className="space-y-4">
          <Alert tone="success">
            {result.imported + result.replaced === 0
              ? 'Nenhum mês foi importado.'
              : `${result.imported + result.replaced} ${result.imported + result.replaced === 1 ? 'mês importado' : 'meses importados'}`}
            {result.replaced > 0 && ` (${result.replaced} ${result.replaced === 1 ? 'substituído' : 'substituídos'})`}
            {result.skipped > 0 && `, ${result.skipped} ${result.skipped === 1 ? 'pulado' : 'pulados'}`}.
          </Alert>
          <div className="flex flex-wrap gap-2">
            {lastImported && (
              <Link
                to={`/mes/${lastImported.year}/${lastImported.month}`}
                className="inline-flex min-h-11 items-center rounded-lg bg-brand-700 px-4 text-sm font-semibold text-white hover:bg-brand-800"
              >
                Ver o último mês importado
              </Link>
            )}
            <Button variant="secondary" onClick={reset}>
              Importar outra planilha
            </Button>
          </div>
        </div>
      ) : (
        <div className="space-y-4">
          <input ref={inputRef} type="file" accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" onChange={handleFile} className="sr-only" id="import-file" />
          <div className="flex flex-wrap items-center gap-3">
            <Button type="button" variant={file ? 'secondary' : 'primary'} loading={preview.isPending} onClick={() => inputRef.current?.click()}>
              {file ? 'Escolher outra planilha' : 'Escolher planilha'}
            </Button>
            {file && <span className="min-w-0 truncate text-sm text-slate-600">{file.name}</span>}
          </div>

          {preview.error && <Alert>{preview.error.message}</Alert>}

          {preview.data && (
            <>
              {months.length === 0 ? (
                <p className="rounded-lg bg-slate-50 px-3 py-4 text-sm text-slate-500">
                  Nenhuma aba mensal encontrada. As abas precisam ter o nome do mês, como “JANEIRO 2025”.
                </p>
              ) : (
                <>
                  <p className="text-sm text-slate-700">
                    <strong>{months.length}</strong> {months.length === 1 ? 'mês encontrado' : 'meses encontrados'}: {count('new')} {count('new') === 1 ? 'novo' : 'novos'}
                    {count('exists') > 0 && `, ${count('exists')} já ${count('exists') === 1 ? 'existe' : 'existem'} no Monetra`}
                    {count('closed') > 0 && `, ${count('closed')} ${count('closed') === 1 ? 'fechado' : 'fechados'} (não ${count('closed') === 1 ? 'muda' : 'mudam'})`}
                    {count('empty') > 0 && `, ${count('empty')} sem lançamentos`}
                    {onlyUntilNow && futureCount > 0 && `, ${futureCount} ${futureCount === 1 ? 'futuro fica' : 'futuros ficam'} de fora`}.
                  </p>

                  {preview.data.inactiveGroups.length > 0 && <InactiveGroupsNotice names={preview.data.inactiveGroups} />}

                  <ul className="max-h-96 divide-y divide-slate-100 overflow-y-auto rounded-lg ring-1 ring-slate-200">
                    {months.map((m) => {
                      const diff = expenseDiff(m)
                      return (
                        <li key={`${m.year}-${m.month}`} className={`flex items-center gap-3 px-3 py-2.5 ${leavesOut(m) ? 'opacity-50' : ''}`}>
                          <div className="min-w-0 flex-1">
                            <p className="truncate font-medium">{monthLabel(m.year, m.month)}</p>
                            <p className="text-xs text-slate-500">
                              {m.entries} {m.entries === 1 ? 'lançamento' : 'lançamentos'}
                              {m.entries > 0 && ` · gastos ${formatCurrency(m.expense)}`}
                              {diff !== 0 && <span className="text-amber-700"> · planilha soma {formatCurrency(m.sheetExpense!)}</span>}
                            </p>
                          </div>
                          {leavesOut(m) ? (
                            <span className="shrink-0 rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-500 ring-1 ring-slate-200">Fica de fora</span>
                          ) : (
                            <span className={`shrink-0 rounded-full px-2 py-0.5 text-xs font-medium ring-1 ${statusTone[m.status]}`}>{statusText[m.status]}</span>
                          )}
                        </li>
                      )
                    })}
                  </ul>

                  {futureCount > 0 && (
                    <label className="flex items-start gap-3 rounded-lg bg-slate-50 px-3 py-2.5 text-sm text-slate-800">
                      <input type="checkbox" checked={onlyUntilNow} onChange={(e) => setOnlyUntilNow(e.target.checked)} className="mt-0.5 size-4 accent-brand-700" />
                      <span>
                        Importar só até o mês atual ({currentMonth}).{' '}
                        <span className="text-slate-500">
                          {futureCount === 1 ? 'O mês seguinte fica' : `Os ${futureCount} meses seguintes ficam`} de fora: os fixos e parcelas que você cadastrar no Monetra preenchem esses meses, sem lançamento em dobro.
                        </span>
                      </span>
                    </label>
                  )}

                  {count('exists') > 0 && (
                    <label className="flex items-start gap-3 rounded-lg bg-amber-50 px-3 py-2.5 text-sm text-amber-950">
                      <input type="checkbox" checked={replace} onChange={(e) => setReplace(e.target.checked)} className="mt-0.5 size-4 accent-amber-700" />
                      <span>
                        Substituir os meses que já existem. <span className="text-amber-800">O que foi lançado neles no Monetra será apagado.</span>
                      </span>
                    </label>
                  )}

                  {run.error && <Alert>{run.error.message}</Alert>}

                  <Button onClick={() => file && run.mutate({ file, replace, onlyUntilCurrentMonth: onlyUntilNow })} loading={run.isPending} disabled={toImport === 0} className="w-full sm:w-auto">
                    {toImport === 0 ? 'Nada para importar' : `Importar ${toImport} ${toImport === 1 ? 'mês' : 'meses'}`}
                  </Button>
                </>
              )}
            </>
          )}
        </div>
      )}
    </Card>
  )
}

/** Grupos desativados no espaço que recebem lançamentos da planilha. */
function InactiveGroupsNotice({ names }: { names: string[] }) {
  const list = names.map((n) => `“${n}”`).join(', ').replace(/, ([^,]*)$/, ' e $1')
  const one = names.length === 1
  return (
    <Alert tone="info">
      {one ? `O grupo ${list} está desativado` : `Os grupos ${list} estão desativados`}. Os lançamentos da planilha entram mesmo assim e{' '}
      {one ? 'ele continua desativado' : 'eles continuam desativados'}: {one ? 'aparece' : 'aparecem'} só nos meses que têm lançamentos{' '}
      {one ? 'dele' : 'deles'}.
    </Alert>
  )
}
