# Monetra — Progresso

> Situação em **2026-11-16**, branch `feat/fundacao` (nada publicado no GitHub ainda).
> Requisitos completos em [requisitos.md](requisitos.md). Atualize este arquivo a cada entrega.

## Resumo

| Área | Situação |
|---|---|
| Back-end (.NET 10, camadas + MediatR) | ✅ Pronto para o MVP |
| Front-end (React, mobile-first) | ✅ Pronto para o MVP |
| Ambiente local (Supabase no Docker) | ✅ `./scripts/dev.sh` (ou `--lan` para o celular) |
| Importador da planilha | ✅ Pronto; falta rodar com a conta real e conferir no site |
| Deploy na VPS | ⏳ Não iniciado (depende do domínio — Q8) |
| Itens fora do MVP / extras | ⏳ Backlog abaixo |

Testes: **86 testes unitários** passando (domínio, aplicação e importador).

---

## ✅ O que já foi feito

### Fundação
- Mono-repo: `src/` (Api, Application, Domain, Infra, Importer, UnitTests) + `web/` + `supabase/`.
- Arquitetura em camadas: Controllers → Requests/Commands/Queries (MediatR 12.5) → Domain → Infra (EF Core, Mappings, Repositories, UnitOfWork).
- Validação com FluentValidation (pipeline behavior); erros via `Result`/`ErrorType` → 400/403/404, e `ExceptionHandler` (validação, domínio, duplicidade → 409, 401).
- Banco no schema `monetra`, roles separadas (`monetra_migrator` para migrations, `monetra_app` para a API).
- Migrations: `InitialWorkspaces`, `MonthsAndEntries`, `RecurrencesAndInstallments`, `Cards`, `MonthNotes`.
- Serilog, `/health`, OpenAPI + Scalar em desenvolvimento.
- `.gitignore` protege planilha, dumps, relatórios de importação, `.env*` e chaves de assinatura (repo público — RNF10).

### Requisitos funcionais

| RF | Descrição | Situação |
|---|---|---|
| RF01 | Autenticação (Supabase Auth, JWT validado via JWKS) | ✅ Cadastro, confirmação por e-mail, login |
| RF01.1 | Espaços compartilháveis, convite por e-mail, papéis dono/editor/leitor | ✅ Convite com token (só o hash é salvo), validade 7 dias, renovar/revogar, gestão de membros |
| RF02 | Competência mensal (abrir, copiar mês anterior, fechar/reabrir) | ✅ |
| RF03 | Entradas | ✅ |
| RF04 | Despesas por grupo, status pago/pendente/atrasado | ✅ Status calculado no fuso de São Paulo |
| RF05 | Cartões — fatura por total ou detalhada | ✅ Fatura zerada criada por mês aberto; compras na fatura detalhada |
| RF06 | Parcelamentos | ✅ Inclusive parcelamento no cartão e início em parcela N |
| — | Fixos (recorrências) | ✅ Com início/fim e aplicação nos meses abertos |
| RF07 | Contas a receber ("outros me devendo") | ❌ Não iniciado — hoje fica na anotação do mês |
| RF08 | Gastos em dinheiro | ✅ Grupo "Dinheiro" |
| RF09 | Anotações do mês | ✅ Várias por mês, com título opcional |
| RF10 | Resumo do mês | 🟡 Entradas, gastos, saldo, a pagar/atrasado, subtotais por grupo e próximos vencimentos (tela inicial). Falta "total a receber" (depende do RF07) |
| RF11 | Histórico e relatórios (gráficos) | ✅ Tela inicial com período (6 meses, 12 meses, ano, tudo): entradas × gastos, saldo mês a mês, gasto por grupo, maiores gastos e parcelas a pagar (total, até quando e quanto cai em cada mês) |
| RF12 | Importação da planilha | ✅ Ver seção abaixo |
| RF13 | Unificação de nomes pós-importação | ❌ Não iniciado |

### Telas (web)
- Login, cadastro, convite (`/convite/:token`).
- Início (`/`): mês atual com próximos vencimentos e análise do período com gráficos.
- Mês (`/mes/:ano/:mes`): navegação entre meses, resumo com barras de pago/recebido, filtro Todos/A pagar/Pagos, grupos recolhíveis, marcar pago, fatura detalhada, várias anotações.
- Fixos e parcelas (`/fixos`), Cartões (`/cartoes`), Espaços e compartilhamento (`/espacos`), com renomear e excluir espaço (só o dono; exclusão confirmada digitando o nome).
- Revisão completa no celular (375px): textos sem corte, ações dentro dos formulários, diálogos com rolagem.

### Importador (`src/Monetra.Importer`)
- Lê todas as abas mensais e grava em um espaço do usuário (`--email`, `--workspace`, `--replace`, `--dry-run`).
- Regras: só verde = pago; aba sem ano = 2023; nas duplicadas vale a sem número; cartões como lançamento pelo valor da fatura; `n//total` vira observação de parcela; anotações soltas viram anotação do mês.
- Gera relatório de conferência em `import-reports/` (fora do git).
- Simulação: **48 meses**, 4 abas ignoradas; **43 meses batem** com os totais da própria planilha. Os 5 restantes têm diferença explicada (fórmulas da planilha que deixam linhas de fora, dinheiro não somado, entradas fora do bloco).

### Ambiente local
- `./scripts/dev.sh`: sobe Supabase (Docker), aplica migrations, inicia API (5100) e site (5173).
- E-mails locais no Mailpit (`http://127.0.0.1:54324`), banco no Studio (`http://127.0.0.1:54323`).

---

## ⏳ O que falta

### Próximo passo imediato
1. Criar a conta local no site e rodar a importação real:
   `dotnet run --project src/Monetra.Importer -- --file "Planilha de gastos mensais.xlsx" --email <seu e-mail>`
2. Conferir os meses importados no site (inclusive no celular) e ajustar o importador se algo vier errado.

### Deploy (bloqueado por Q8 — domínio)
- [ ] Definir domínio/subdomínio e se usa a mesma VPS/Nginx do Baby Chic.
- [ ] Conta e domínio verificado no Resend (remetente dos convites).
- [ ] Aplicar as migrations no Supabase da nuvem.
- [ ] Workflow GitHub Actions: build + testes + publicação via SSH/rsync; segredos em GitHub Environments (`production`) gravados em `/etc/monetra/monetra.env`.
- [ ] Serviço systemd da API, Nginx (site estático + proxy `/api`), HTTPS (RNF05).
- [ ] Ajustar URLs no Supabase Auth (Site URL / Redirect URLs) para o domínio final.
- [ ] Backup periódico com `pg_dump` para a VPS (RNF06).
- [ ] Push da branch `feat/fundacao` e PR para `main`.

### Decisões pendentes (pequenas)
- [ ] Compras adicionadas em fatura já paga: bloquear ou só avisar?
- [ ] Rótulo para entrada atrasada ("A receber"?).
- [ ] Ao alterar um fixo, aplicar nos lançamentos pendentes a partir do mês atual ou do próximo?

### Funcionalidades
- [ ] RF07 — Contas a receber (pessoa, valor, parcela, recebido) e visão por pessoa.
- [ ] RF10 — "Total a receber" (a lista de próximos vencimentos já está na tela inicial).
- [ ] RF13 — Unificar descrições equivalentes após a importação.
- [ ] Importar a aba de parcelamento a receber (hoje ignorada; depende do RF07).
- [ ] Esqueci minha senha.
- [ ] Editar nome de exibição do perfil.

### Open source
- [ ] `CONTRIBUTING.md`.
- [ ] Dependabot.
- [ ] CI de pull request (build, testes, lint do front).
