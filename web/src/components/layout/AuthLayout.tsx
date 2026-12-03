import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { CheckIcon } from '@/components/ui/icons'
import { Logo } from '@/components/ui/Logo'

const YEAR = new Date().getFullYear()

const highlights = [
  'Veja num relance o que vence, o que está atrasado e o que já foi pago.',
  'Fixos, parcelas e faturas de cartão entram sozinhos em cada mês.',
  'Divida o controle com a família, cada um com o seu acesso.',
]

/** Versão curta dos destaques para o topo no celular, onde o espaço é do formulário. */
const shortHighlights = ['O que vence e o que atrasou', 'Fixos e parcelas automáticos', 'Compartilhe com a família']

/**
 * Telas de entrar, criar conta, senha e convite: painel da marca à esquerda (desktop) e o formulário à direita.
 * No celular a marca vira uma faixa verde no topo e o formulário sobe por cima dela, num cartão branco.
 */
export function AuthLayout({ title, subtitle, children, footer }: { title: string; subtitle?: ReactNode; children: ReactNode; footer?: ReactNode }) {
  return (
    <div className="flex min-h-dvh flex-col bg-brand-800 lg:flex-row lg:bg-white">
      <aside className="relative hidden w-[44%] max-w-xl flex-col justify-between overflow-hidden bg-brand-800 p-10 text-white lg:flex xl:p-14">
        {/* Fundo: degradê e círculos suaves, sem imagens externas. */}
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(120%_80%_at_0%_0%,var(--color-brand-600)_0%,transparent_60%)]" />
        <div aria-hidden="true" className="pointer-events-none absolute -right-24 -bottom-24 size-96 rounded-full border-[48px] border-white/5" />
        <div aria-hidden="true" className="pointer-events-none absolute top-1/3 -right-10 size-40 rounded-full border-[24px] border-white/5" />

        <Link to="/" className="relative w-fit rounded-lg focus-visible:outline-white">
          <Logo tone="light" size="md" />
        </Link>

        <div className="relative">
          <h2 className="max-w-md text-3xl leading-tight font-bold tracking-tight xl:text-4xl">Suas contas do mês, organizadas e sem surpresa.</h2>
          <ul className="mt-8 space-y-4">
            {highlights.map((text) => (
              <li key={text} className="flex gap-3 text-[15px] leading-relaxed text-brand-50/90">
                <span className="mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full bg-white/15">
                  <CheckIcon className="size-3.5" />
                </span>
                {text}
              </li>
            ))}
          </ul>

          {/* Prévia ilustrativa do resumo do mês. */}
          <div aria-hidden="true" className="mt-10 max-w-sm rounded-2xl bg-white/10 p-5 ring-1 ring-white/15 backdrop-blur-sm">
            <p className="text-xs font-medium text-brand-100">A pagar este mês</p>
            <p className="mt-1 text-2xl font-bold tabular-nums">R$ 2.480,00</p>
            <div className="mt-3 flex h-1.5 overflow-hidden rounded-full bg-white/15">
              <div className="w-[62%] bg-emerald-300" />
            </div>
            <p className="mt-2 text-xs text-brand-100">62% pago · nada atrasado</p>
          </div>
        </div>

        <p className="relative text-xs text-brand-100/70">© {YEAR} Monetra</p>
      </aside>

      <header className="relative overflow-hidden px-5 pt-6 pb-12 text-white sm:px-10 lg:hidden">
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(120%_90%_at_0%_0%,var(--color-brand-600)_0%,transparent_65%)]" />
        <div aria-hidden="true" className="pointer-events-none absolute -top-16 -right-16 size-56 rounded-full border-[32px] border-white/5" />
        <Link to="/" className="relative block w-fit rounded-lg focus-visible:outline-white">
          <Logo tone="light" size="sm" />
        </Link>
        <p className="relative mt-6 max-w-sm text-xl leading-snug font-bold tracking-tight">Suas contas do mês, organizadas e sem surpresa.</p>
        <ul className="relative mt-4 flex flex-wrap gap-2">
          {shortHighlights.map((text) => (
            <li key={text} className="flex items-center gap-1.5 rounded-full bg-white/10 py-1 pr-3 pl-1.5 text-xs font-medium text-brand-50 ring-1 ring-white/15">
              <span className="flex size-4 items-center justify-center rounded-full bg-white/20">
                <CheckIcon className="size-2.5" />
              </span>
              {text}
            </li>
          ))}
        </ul>
      </header>

      <main className="relative -mt-6 flex flex-1 flex-col rounded-t-3xl bg-white px-5 pt-8 pb-8 sm:px-10 lg:mt-0 lg:rounded-none lg:py-8">
        <div className="flex flex-1 justify-center pb-10 sm:items-center sm:py-10 lg:pt-12">
          <div className="w-full max-w-sm">
            <h1 className="text-2xl font-bold tracking-tight text-slate-900">{title}</h1>
            {subtitle && <p className="mt-1.5 text-[15px] text-slate-500">{subtitle}</p>}
            <div className="mt-8">{children}</div>
            {footer && <div className="mt-8 border-t border-slate-100 pt-6 text-center text-sm text-slate-600">{footer}</div>}
          </div>
        </div>
      </main>
    </div>
  )
}
