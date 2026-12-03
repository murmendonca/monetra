import { Dialog } from '@/components/ui/Dialog'
import { useMe } from '@/hooks/useMe'
import { useWorkspaceMembers } from '@/hooks/useWorkspaces'
import { formatDate } from '@/lib/format'
import type { Entry } from '@/models/month'

const dateTime = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })

/** Quem criou, quem alterou por último e quem pagou o lançamento (e quem lançou cada compra, nas faturas). Aberto pelo menu ⋯. */
export function EntryHistory({ workspaceId, entry, onClose }: { workspaceId: number; entry: Entry | null; onClose: () => void }) {
  const { data: members = [] } = useWorkspaceMembers(entry ? workspaceId : undefined)
  const { data: me } = useMe()

  function who(userId: string | null) {
    if (!userId) return 'não registrado'
    if (userId === me?.userId) return 'você'
    return members.find((m) => m.userId === userId)?.displayName ?? 'alguém que saiu do espaço'
  }

  const when = (iso: string) => dateTime.format(new Date(iso)).replace(',', ' às')

  return (
    <Dialog open={entry !== null} title="Histórico" onClose={onClose}>
      {entry && (
        <div className="space-y-4">
          <p className="font-medium text-slate-900">{entry.description}</p>
          <dl className="divide-y divide-slate-100 rounded-lg text-sm ring-1 ring-slate-200">
            <Row label="Criado por" value={who(entry.audit.createdBy)} detail={when(entry.audit.createdAt)} />
            <Row label="Última alteração" value={who(entry.audit.updatedBy)} detail={when(entry.audit.updatedAt)} />
            {entry.paidOn && <Row label={entry.kind === 'Income' ? 'Recebido por' : 'Pago por'} value={who(entry.paidBy)} detail={`em ${formatDate(entry.paidOn)}`} />}
          </dl>

          {entry.purchases.length > 0 && (
            <div>
              <h3 className="mb-2 text-sm font-semibold text-slate-700">Compras da fatura</h3>
              <ul className="divide-y divide-slate-100 rounded-lg text-sm ring-1 ring-slate-200">
                {entry.purchases.map((p) => (
                  <li key={p.id} className="flex items-baseline justify-between gap-3 px-3 py-2">
                    <span className="min-w-0 truncate text-slate-800">{p.description}</span>
                    <span className="shrink-0 text-xs text-slate-500">
                      {who(p.audit.createdBy)}
                      {p.audit.updatedBy && p.audit.updatedBy !== p.audit.createdBy ? ` · alterada por ${who(p.audit.updatedBy)}` : ''}
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </Dialog>
  )
}

function Row({ label, value, detail }: { label: string; value: string; detail: string }) {
  return (
    <div className="flex items-baseline justify-between gap-3 px-3 py-2.5">
      <dt className="text-slate-500">{label}</dt>
      <dd className="text-right">
        <span className="font-medium text-slate-900">{value}</span>
        <span className="block text-xs text-slate-500">{detail}</span>
      </dd>
    </div>
  )
}
