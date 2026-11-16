import { Card } from '@/components/ui/Card'
import { useWorkspace } from '@/hooks/useWorkspace'
import { workspaceRoleLabel } from '@/models/workspace'

export function HomePage() {
  const { me, active } = useWorkspace()

  return (
    <div className="space-y-6">
      <div>
        <p className="text-sm text-slate-500">Olá, {me.displayName}</p>
        <h1 className="text-2xl font-bold tracking-tight">{active.name}</h1>
        <p className="text-sm text-slate-600">
          Você é <strong>{workspaceRoleLabel[active.role].toLowerCase()}</strong> neste espaço.
        </p>
      </div>

      <Card title="Resumo do mês">
        <p className="text-sm text-slate-600">
          Os lançamentos de entradas, despesas e cartões chegam nas próximas entregas. Por enquanto, você já pode criar
          espaços e ver quem participa de cada um.
        </p>
      </Card>
    </div>
  )
}
