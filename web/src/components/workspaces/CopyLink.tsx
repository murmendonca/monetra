import { useState } from 'react'
import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import type { InvitationLink } from '@/models/invitation'

/** Resultado de um convite: status do e-mail e o link para copiar e mandar por outro meio. */
export function CopyLink({ invitation }: { invitation: InvitationLink }) {
  const [copied, setCopied] = useState(false)

  async function copy() {
    try {
      await navigator.clipboard.writeText(invitation.link)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {
      setCopied(false)
    }
  }

  return (
    <div className="space-y-2">
      <Alert tone={invitation.emailSent ? 'success' : 'info'}>
        {invitation.emailSent
          ? `Convite enviado para ${invitation.email}.`
          : `Não foi possível enviar o e-mail para ${invitation.email}. Copie o link abaixo e envie por outro meio.`}
      </Alert>
      <div className="flex items-center gap-2">
        <label htmlFor={`invite-link-${invitation.id}`} className="sr-only">
          Link do convite
        </label>
        <input
          id={`invite-link-${invitation.id}`}
          readOnly
          value={invitation.link}
          onFocus={(e) => e.target.select()}
          className="min-h-11 min-w-0 flex-1 rounded-lg border border-slate-300 bg-slate-50 px-3 text-sm text-slate-700"
        />
        <Button variant="secondary" onClick={copy}>
          {copied ? 'Copiado!' : 'Copiar link'}
        </Button>
      </div>
    </div>
  )
}
