import { RowButton } from '@/components/ui/RowButton'
import { CardIcon, PencilIcon, ReceiptIcon } from '@/components/ui/icons'
import { formatCurrency } from '@/lib/format'
import { visibleMatches, type Match, type MatchReason } from '@/lib/duplicates'

const reasonLabel: Record<MatchReason, string> = { name: 'mesmo nome', similar: 'nome parecido', amount: 'mesmo valor' }

export type DuplicateAction = 'open' | 'update' | 'replace'

interface Props {
  matches: Match[]
  /** Na edição só informa; no lançamento novo oferece trocar, atualizar e pede confirmação para lançar outro. */
  creating: boolean
  /** Compra no cartão: um avulso em aberto pode ser trocado pela compra (sai o avulso, entra a compra). */
  card: boolean
  acknowledged: boolean
  missing: boolean
  onAcknowledge: () => void
  onAction: (action: DuplicateAction, match: Match) => void
}

/** "Parece que já está lançado": o que já existe no mês parecido com o que está sendo lançado. */
export function DuplicateWarning({ matches, creating, card, acknowledged, missing, onAcknowledge, onAction }: Props) {
  const shown = visibleMatches(matches, creating)
  if (shown.length === 0) return null
  const strong = shown[0].reason !== 'amount'

  return (
    <div role="status" className={`space-y-2.5 rounded-xl bg-amber-50 p-3 ring-1 ${missing ? 'ring-2 ring-red-300' : 'ring-amber-200'}`}>
      <p className="text-sm font-medium text-amber-950">
        {!strong
          ? 'Já tem algo com o mesmo valor neste mês. Confira se não é o mesmo:'
          : creating
            ? 'Parece que isto já está lançado neste mês:'
            : 'Tem outro lançamento parecido neste mês:'}
      </p>
      <ul className="space-y-2">
        {shown.map((match) => {
          const { item } = match
          const inBill = item.purchase !== undefined || item.bill === true
          const standaloneOpen =
            !inBill && item.entry.recurrenceId === null && item.entry.installmentPlanId === null && item.entry.status !== 'Paid'
          return (
            <li key={item.key} className="rounded-lg bg-white p-2.5 ring-1 ring-amber-200/70">
              <div className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <p className="truncate text-sm font-semibold text-slate-900">{item.description}</p>
                  <p className="text-xs text-slate-600">
                    {item.where}
                    {item.entry.status === 'Paid' && !item.purchase && ' · pago'}
                    {item.bill && item.entry.purchases.length === 0 && ' · valor cheio'}
                    <span className="text-amber-800"> · {reasonLabel[match.reason]}</span>
                  </p>
                </div>
                <span className="shrink-0 text-sm font-semibold text-slate-900 tabular-nums">{formatCurrency(item.amount)}</span>
              </div>
              <div className="mt-2 flex flex-wrap gap-1.5">
                {creating && card && standaloneOpen && (
                  <RowButton icon={CardIcon} onClick={() => onAction('replace', match)}>
                    Trocar por esta compra
                  </RowButton>
                )}
                {creating && !card && !inBill && (
                  <RowButton icon={PencilIcon} onClick={() => onAction('update', match)}>
                    Atualizar este
                  </RowButton>
                )}
                <RowButton icon={inBill ? ReceiptIcon : PencilIcon} onClick={() => onAction('open', match)}>
                  {inBill ? 'Ver fatura' : 'Abrir'}
                </RowButton>
              </div>
            </li>
          )
        })}
      </ul>
      {creating && strong && (
        <div className="flex flex-wrap items-center gap-2 border-t border-amber-200/70 pt-2.5">
          {acknowledged ? (
            <p className="text-xs font-medium text-amber-900">Certo: vai ser lançado como outro lançamento.</p>
          ) : (
            <>
              <RowButton onClick={onAcknowledge}>É outro, lançar mesmo assim</RowButton>
              {missing && <p className="text-xs font-medium text-red-700">Escolha uma opção acima para salvar.</p>}
            </>
          )}
        </div>
      )}
    </div>
  )
}
