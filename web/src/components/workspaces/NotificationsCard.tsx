import { Alert } from '@/components/ui/Alert'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { isIosBrowser, usePushNotifications } from '@/hooks/usePushNotifications'

/** Liga ou desliga, neste aparelho, o aviso diário das contas que vencem hoje e amanhã. */
export function NotificationsCard() {
  const { state, busy, error, enable, disable } = usePushNotifications()

  const message: Record<typeof state, string> = {
    loading: 'Verificando…',
    unsupported: isIosBrowser()
      ? 'No iPhone, os avisos só funcionam com o Monetra instalado: toque em Compartilhar › Adicionar à Tela de Início e abra por lá.'
      : 'Este navegador não permite avisos. Tente pelo Chrome, Edge, Firefox ou Safari atualizados.',
    unavailable: 'Os avisos ainda não estão disponíveis no servidor.',
    denied: 'As notificações estão bloqueadas para o Monetra. Libere nas configurações do navegador (ícone ao lado do endereço) e volte aqui.',
    off: 'Desligado neste aparelho.',
    on: 'Ligado neste aparelho.',
  }

  return (
    <Card title="Avisos de vencimento">
      <p className="-mt-2 mb-4 text-sm text-slate-500">
        Uma notificação por dia, a partir das 9h, com as contas em aberto que vencem hoje e amanhã. Vale para cada aparelho separadamente.
      </p>
      {error && <Alert>{error}</Alert>}
      <div className="flex flex-col gap-3 rounded-lg bg-slate-50 px-3 py-3 sm:flex-row sm:items-center sm:justify-between">
        <p className={`text-sm ${state === 'on' ? 'font-semibold text-emerald-700' : 'text-slate-600'}`}>{message[state]}</p>
        {state === 'off' && (
          <Button onClick={enable} loading={busy} className="shrink-0">
            Ligar avisos
          </Button>
        )}
        {state === 'on' && (
          <Button variant="secondary" onClick={disable} loading={busy} className="shrink-0">
            Desligar
          </Button>
        )}
      </div>
    </Card>
  )
}
