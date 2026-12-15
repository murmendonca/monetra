import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { CloseIcon, RepeatIcon, TrashIcon } from '@/components/ui/icons'
import { RowButton } from '@/components/ui/RowButton'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { useInvitations, useSharingActions } from '@/hooks/useInvitations'
import { useWorkspace } from '@/hooks/useWorkspace'
import { useWorkspaceMembers } from '@/hooks/useWorkspaces'
import { formatDate } from '@/lib/format'
import type { InvitationLink } from '@/models/invitation'
import { workspaceRoleLabel, type WorkspaceRole } from '@/models/workspace'
import { CopyLink } from './CopyLink'

const roleHint: Record<'Editor' | 'Viewer', string> = {
  Editor: 'lança, edita e marca como pago',
  Viewer: 'só visualiza',
}

/** Membros do espaço ativo, convites e saída do espaço. */
export function SharingCard() {
  const { me, active, workspaces, setActiveId } = useWorkspace()
  const isOwner = active.role === 'Owner'
  const navigate = useNavigate()
  const members = useWorkspaceMembers(active.id)
  const invitations = useInvitations(active.id, isOwner)
  const actions = useSharingActions(active.id)
  const [lastLink, setLastLink] = useState<InvitationLink | null>(null)
  const [confirming, setConfirming] = useState<{ type: 'leave' } | { type: 'remove'; userId: string; name: string } | null>(null)

  function leave() {
    actions.removeMember.mutate(me.userId, {
      onSuccess: () => {
        setConfirming(null)
        const next = workspaces.find((w) => w.id !== active.id)
        if (next) setActiveId(next.id)
        navigate('/')
      },
    })
  }

  const error = actions.changeRole.error ?? actions.removeMember.error ?? actions.revoke.error ?? actions.resend.error

  return (
    <Card title={`Pessoas em ${active.name}`}>
      {error && (
        <div className="mb-3">
          <Alert>{error.message}</Alert>
        </div>
      )}
      {members.isLoading && <p className="text-sm text-slate-500">Carregando…</p>}
      {members.error && <Alert>{members.error.message}</Alert>}

      <ul className="divide-y divide-slate-100">
        {members.data?.map((m) => {
          const isMe = m.userId === me.userId
          return (
            <li key={m.userId} className="flex flex-wrap items-center justify-between gap-3 py-3">
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">
                  {m.displayName} {isMe && <span className="text-sm font-normal text-slate-500">(você)</span>}
                </p>
                <p className="truncate text-sm text-slate-500">{m.email}</p>
              </div>
              {isOwner && m.role !== 'Owner' ? (
                <div className="flex items-center gap-1.5">
                  <label className="sr-only" htmlFor={`role-${m.userId}`}>
                    Papel de {m.displayName}
                  </label>
                  <select
                    id={`role-${m.userId}`}
                    value={m.role}
                    disabled={actions.changeRole.isPending}
                    onChange={(e) => actions.changeRole.mutate({ userId: m.userId, role: e.target.value as WorkspaceRole })}
                    className="min-h-9 rounded-lg border border-slate-300 bg-white px-2 text-sm"
                  >
                    <option value="Editor">Editor</option>
                    <option value="Viewer">Leitor</option>
                  </select>
                  <RowButton
                    icon={TrashIcon}
                    tone="danger"
                    aria-label={`Remover ${m.displayName} do espaço`}
                    onClick={() => {
                      actions.removeMember.reset()
                      setConfirming({ type: 'remove', userId: m.userId, name: m.displayName })
                    }}
                  >
                    Remover
                  </RowButton>
                </div>
              ) : (
                <span className="shrink-0 rounded-full bg-brand-50 px-2.5 py-1 text-xs font-semibold text-brand-800">{workspaceRoleLabel[m.role]}</span>
              )}
            </li>
          )
        })}
      </ul>

      {isOwner && (
        <div className="mt-5 space-y-4 border-t border-slate-100 pt-5">
          <InviteForm
            pending={actions.invite.isPending}
            error={actions.invite.error?.message}
            onSubmit={(email, role) => actions.invite.mutate({ email, role }, { onSuccess: (result) => setLastLink(result) })}
          />
          {lastLink && <CopyLink invitation={lastLink} />}

          {(invitations.data?.length ?? 0) > 0 && (
            <div>
              <h3 className="mb-1 text-sm font-semibold text-slate-700">Convites pendentes</h3>
              <ul className="divide-y divide-slate-100">
                {invitations.data!.map((inv) => (
                  <li key={inv.id} className="flex flex-wrap items-center justify-between gap-2 py-2">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium">{inv.email}</p>
                      <p className="text-xs text-slate-500">
                        {workspaceRoleLabel[inv.role]} · vale até {formatDate(inv.expiresAt.slice(0, 10))}
                      </p>
                    </div>
                    <div className="flex gap-1.5">
                      <RowButton
                        icon={RepeatIcon}
                        aria-label={`Reenviar convite para ${inv.email}`}
                        loading={actions.resend.isPending && actions.resend.variables === inv.id}
                        onClick={() => actions.resend.mutate(inv.id, { onSuccess: (result) => setLastLink(result) })}
                      >
                        Reenviar
                      </RowButton>
                      <RowButton icon={CloseIcon} tone="danger" aria-label={`Cancelar convite para ${inv.email}`} onClick={() => actions.revoke.mutate(inv.id)}>
                        Cancelar convite
                      </RowButton>
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}

      {!isOwner && (
        <div className="mt-5 border-t border-slate-100 pt-4">
          <Button
            variant="secondary"
            loading={actions.removeMember.isPending}
            onClick={() => {
              actions.removeMember.reset()
              setConfirming({ type: 'leave' })
            }}
          >
            Sair deste espaço
          </Button>
        </div>
      )}

      <ConfirmDialog
        open={confirming !== null}
        title={confirming?.type === 'leave' ? 'Sair do espaço' : 'Remover pessoa'}
        confirmLabel={confirming?.type === 'leave' ? 'Sair do espaço' : 'Remover'}
        busy={actions.removeMember.isPending}
        error={actions.removeMember.error?.message}
        onClose={() => setConfirming(null)}
        onConfirm={() => {
          if (confirming?.type === 'leave') leave()
          else if (confirming) actions.removeMember.mutate(confirming.userId, { onSuccess: () => setConfirming(null) })
        }}
      >
        {confirming?.type === 'leave' ? (
          <>
            Você perde o acesso a <strong className="font-semibold text-slate-900">{active.name}</strong> até ser convidado de novo.
          </>
        ) : confirming ? (
          <>
            <strong className="font-semibold text-slate-900">{confirming.name}</strong> perde o acesso a {active.name} até ser convidado de novo.
          </>
        ) : null}
      </ConfirmDialog>
    </Card>
  )
}

function InviteForm({ pending, error, onSubmit }: { pending: boolean; error?: string; onSubmit: (email: string, role: WorkspaceRole) => void }) {
  const [email, setEmail] = useState('')
  const [role, setRole] = useState<'Editor' | 'Viewer'>('Editor')

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    onSubmit(email.trim(), role)
    setEmail('')
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-3">
      <h3 className="text-sm font-semibold text-slate-700">Convidar pessoa</h3>
      {error && <Alert>{error}</Alert>}
      <div className="grid gap-3 sm:grid-cols-[1fr_auto_auto] sm:items-end">
        <TextField label="E-mail" type="email" required autoComplete="off" value={email} onChange={(e) => setEmail(e.target.value)} placeholder="pessoa@exemplo.com" />
        <SelectField label="Permissão" value={role} onChange={(e) => setRole(e.target.value as 'Editor' | 'Viewer')}>
          <option value="Editor">Editor</option>
          <option value="Viewer">Leitor</option>
        </SelectField>
        <Button type="submit" loading={pending}>
          Convidar
        </Button>
      </div>
      <p className="text-xs text-slate-500">
        Editor {roleHint.Editor}; leitor {roleHint.Viewer}. O link vale 7 dias.
      </p>
    </form>
  )
}
