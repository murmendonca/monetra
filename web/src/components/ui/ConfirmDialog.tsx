import type { ReactNode } from 'react'
import { Alert } from './Alert'
import { Button } from './Button'
import { Dialog } from './Dialog'

interface ConfirmDialogProps {
  open: boolean
  title: string
  /** O que acontece ao confirmar, em uma ou duas frases. */
  children: ReactNode
  confirmLabel: string
  /** "danger": a confirmação apaga ou tira algo (botão vermelho). */
  tone?: 'danger' | 'default'
  busy?: boolean
  error?: string
  onConfirm: () => void
  onClose: () => void
}

/** Confirmação no lugar do window.confirm: mesmo visual dos outros modais, folha inferior no celular. */
export function ConfirmDialog({ open, title, children, confirmLabel, tone = 'danger', busy, error, onConfirm, onClose }: ConfirmDialogProps) {
  return (
    <Dialog
      open={open}
      title={title}
      onClose={onClose}
      footer={
        <>
          <Button type="button" variant="secondary" onClick={onClose} disabled={busy} className="flex-1">
            Cancelar
          </Button>
          <Button type="button" variant={tone === 'danger' ? 'danger' : 'primary'} loading={busy} onClick={onConfirm} className="flex-1">
            {confirmLabel}
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm leading-relaxed text-slate-600">
        {error && <Alert>{error}</Alert>}
        <div>{children}</div>
      </div>
    </Dialog>
  )
}
