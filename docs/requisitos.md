# Monetra — Levantamento de Requisitos

> Versão 0.7 · 2026-11-15 · Status: rascunho para validação

## Sumário executivo

Monetra substitui a planilha `Planilha de gastos mensais.xlsx` por uma aplicação web para lançar e acompanhar receitas, despesas, cartões, parcelamentos e valores a receber mês a mês. A planilha tem **52 abas** (≈49 meses, de abril/2023 a abril/2027, incluindo meses futuros já projetados) e **~2.500 valores lançados**. Hoje o controle de "pago" é feito por **cor de célula** e as parcelas por texto (`2//6`), o que torna o histórico difícil de consultar e propenso a erro.

Stack definida: **React (front) + .NET (API) no mesmo repositório**, banco **Supabase (PostgreSQL)**, publicação na **VPS existente** (Nginx + systemd, mesmos passos do Baby Chic) via **GitHub Actions**.

Decisões já tomadas:
- Produto é **somente site responsivo** — sem app nativo nem PWA.
- Projeto **open source** (MIT), repositório **público** no GitHub, com propósito de estudo/treino. Nenhum dado pessoal real entra no repositório (ver seção 7).

Entregável do MVP: cadastro mensal equivalente à planilha, controle de pago/pendente, parcelamentos automáticos, resumo do mês e **importação de todo o histórico da planilha**.

---

## 1. Diagnóstico da planilha atual

### 1.1 Estrutura de cada aba mensal (layout estável em 46 de 49 meses)

| Bloco | Colunas | Campos | Observação |
|---|---|---|---|
| **Entradas** | A–B (linhas 3–8) | Nome, Valor | Fontes de renda (salários, PJ, HE, parcelas a receber ex.: `<Pessoa> 7//12`) |
| **Resumo** | E–F (linhas 3–7) | Ganhos, Gastos, Saldo Final | Fórmulas (`Ganhos − Gastos`) |
| **Gastos Fixos Família** | A–C (linhas 11–23) | Nome, Valor, Dia de vencimento | Casa, carro, aluguel, luz, água, escola, internet… |
| **Gastos Fixos Impostos** | E–G | Nome, Valor, Dia venc. ou Parcela | Renomeado em 3 meses para "Impostos e Outros" / "Empresa e Pessoais" |
| **Cartões** | I–J | Nome (com vencimento embutido: `<Banco> <Titular> - Venc 06`), Valor da fatura | Inclui cartões de terceiros (ex.: "<Banco> <Terceiro>") |
| **Demais Despesas** | L–N | Nome, Valor, Parcela (`6//10`) | Empréstimos, compras parceladas, lote, condomínio |
| **Outros me devendo** | I–J (rodapé) | Nome + parcela, Valor | Contas a receber de terceiros |
| **Valor gasto em dinheiro** | L–M (rodapé) | Valor, Descrição | Gastos avulsos em espécie |
| **Anotações / Dinheiro para pagar** | A–F (rodapé) | Texto livre, simulações (ex.: "5 vezes", "Saldo depois maquininha") | Não estruturado |

Abas especiais: uma aba de parcelamento (cronograma de 11 parcelas a **receber** de um terceiro, com status PAGO) e `Planilha1` (anotação de 13º/imposto).

### 1.2 Semântica por cor (crítico para a migração)

| Cor | Ocorrências | Significado (legenda da planilha) |
|---|---|---|
| Amarelo `FFFF00` | 1.267 | Legenda antiga dizia "Contas Pagas", mas **não** será tratado como pago — *confirmado: só verde é pago* → **Pendente** |
| Verde `theme9` | 17 | **Conta paga** — *confirmado* |
| Vermelho `FF0000` | 9 (todas em out/2026) | Débito (atrasado) |
| `theme7` (39, quase todas na 1ª aba), Laranja (1) | — | Sem legenda → importar como **Pendente** |

### 1.3 Problemas encontrados

- **A1 sempre "ABRIL"** (cópia de aba): o mês real vem do **nome da aba**; as primeiras 9 abas não têm ano — *confirmado: 2023*.
- **Abas duplicadas**: `JUNHO 2026 (2)`, `JULHO 2026 (3)` — *confirmado: vale a aba sem número*. **SETEMBRO 2026 não existe** — *confirmado, não será criado*.
- **Fórmulas frágeis**: `SUM(B3:B4:B5:B6)`, totais que referenciam células fixas e deixam linhas de fora quando a tabela cresce; fórmulas soltas de conferência (ex.: `I23`, `L24`).
- **Parcela como texto** (`2//48`, `4//5 - 10`) e **vencimento dentro do nome** do cartão.
- **Linhas sem nome** com valor/vencimento e colunas extras fora do layout (O–S) com anotações livres (ex.: lembretes de transferência entre cartões).
- Mesma despesa com nomes diferentes ao longo dos meses (ex.: "Escola", "Escola <nome>", "<nome> Escola").

---

## 2. Escopo

### 2.1 Dentro do MVP
Autenticação (Supabase Auth), cadastro aberto, **espaços financeiros compartilháveis** com convite e permissão, lançamentos mensais, categorias/grupos, cartões (fatura total ou detalhada), parcelamentos, recorrências, status pago/pendente/atrasado, contas a receber, resumo mensal, importação da planilha (funcionalidade opcional).

### 2.2 Fora do MVP (backlog)
Integração bancária/Open Finance, leitura de fatura (OFX/PDF), app mobile (nativo ou PWA — decidido manter só site), multi-moeda, orçamento por categoria com alertas, notificações de vencimento.

---

## 3. Requisitos funcionais

### RF01 — Autenticação (Supabase Auth)
- Cadastro aberto, login por e-mail/senha, confirmação de e-mail e recuperação de senha — tudo pelo **Supabase Auth** (front usa `@supabase/supabase-js` só para autenticação).
- A API .NET valida o **JWT do Supabase** (`JwtBearer` com JWKS/issuer do projeto) e usa o `sub` como id do usuário. Não há tabela de senha na API.
- Tabela `profiles` na API (nome de exibição) vinculada ao id do Supabase.

### RF01.1 — Espaços financeiros e compartilhamento
- Todo dado financeiro pertence a um **espaço** (ex.: "Casa"), não a um usuário. Ao se cadastrar, o usuário ganha um espaço pessoal.
- O dono **convida por e-mail** e escolhe a permissão de cada convidado:
  - **Dono**: tudo + convidar/remover pessoas, alterar permissões, excluir o espaço;
  - **Editor**: lança, edita, exclui e marca como pago;
  - **Leitor**: só visualiza.
- Convite enviado **por e-mail pela API via Resend**, com link de uso único e validade (ex.: 7 dias); o token é guardado só como hash.
- Se o convidado não tiver conta, cadastra-se pelo link (Supabase Auth) e entra no espaço; se já tiver, só faz login e aceita.
- O dono pode reenviar, cancelar ou copiar o link do convite (alternativa caso o e-mail não chegue).
- Remetente em domínio verificado no Resend (depende de Q8); em desenvolvimento, usar o remetente de teste do Resend ou só log do link.
- Um usuário pode participar de vários espaços e alterna entre eles no topo do site.
- Toda requisição da API verifica se o usuário é membro do espaço e se a permissão permite a ação (autorização no backend, não só no front).

### RF02 — Competência mensal
- Navegar entre meses (anterior/próximo, seletor mês/ano).
- **Abrir novo mês** copiando: entradas recorrentes, gastos fixos, faturas de cartão (valor zerado ou do mês anterior — configurável) e a **próxima parcela** de cada parcelamento ativo. Substitui o "duplicar aba" de hoje.
- Permitir lançar em meses futuros (projeção), como já é feito até abril/2027.
- Fechar mês (opcional): bloqueia edição acidental.

### RF03 — Entradas (receitas)
- CRUD de entradas por mês: descrição, valor, fonte (ex.: empresa), recorrente S/N, recebido S/N.
- Entradas parceladas (ex.: venda parcelada de um bem) usam o mesmo mecanismo de parcelamento (RF06).

### RF04 — Despesas
- CRUD de despesas por mês: descrição, valor, **grupo** (Fixos Família, Fixos Impostos/Empresa, Cartões, Demais Despesas — editáveis), categoria (opcional), dia de vencimento, status, observação.
- Status: **Pendente, Pago, Atrasado** (calculado: vencida e não paga). Data de pagamento ao marcar como pago.
- Ação rápida "marcar como pago" na listagem (substitui pintar a célula de verde).

### RF05 — Cartões de crédito
- Cadastro de cartão: nome, titular (você, cônjuge/familiar ou terceiro), dia de vencimento, ativo S/N.
- Fatura mensal por cartão, com status pago/pendente, em **dois modos** (escolhidos por fatura):
  - **Total**: informa só o valor da fatura (como na planilha);
  - **Detalhado**: lança as compras (data, descrição, valor, categoria, parcela `n/total`); o total da fatura passa a ser a soma das compras.
- Se a fatura tiver compras, o total é calculado; se não tiver, vale o valor manual. Ao detalhar uma fatura que já tem total manual, mostrar a diferença (não detalhado).
- Compra parcelada no cartão gera as parcelas nas faturas seguintes (reusa RF06).
- Indicar quando o cartão é **de terceiro** (despesa que outra pessoa reembolsa) — liga com RF07.

### RF06 — Parcelamentos
- Cadastrar compra/empréstimo/imposto parcelado: descrição, valor da parcela, nº total de parcelas, parcela inicial, mês da 1ª parcela, dia de vencimento.
- Sistema gera automaticamente as parcelas nos meses seguintes e mostra `n/total` (substitui `2//6`).
- Permitir alterar valor de uma parcela específica (ex.: cronogramas com parcelas de valores diferentes) e quitar antecipadamente.
- Vale para despesas e entradas.

### RF07 — Contas a receber ("Outros me devendo")
- Registro de valores que terceiros devem: pessoa, descrição, valor, parcela, recebido S/N.
- Visão consolidada por pessoa (quanto cada um ainda deve).

### RF08 — Gastos em dinheiro
- Lançamento avulso: valor, descrição, data. Entra no total de gastos do mês.

### RF09 — Anotações do mês
- Campo de texto livre por mês (equivalente ao bloco "Anotações" e às colunas soltas).

### RF10 — Resumo do mês (dashboard)
- Total de entradas, total de gastos por grupo, **saldo final** (entradas − gastos), total pago vs pendente, total a receber.
- Lista de **próximos vencimentos** do mês ordenada por dia, destacando atrasados.

### RF11 — Histórico e relatórios
- Evolução mensal de entradas, gastos e saldo (gráfico).
- Gasto por grupo/categoria ao longo do tempo.
- Saldo devedor projetado de parcelamentos ativos (quanto falta pagar e até quando).

### RF12 — Importação da planilha (funcionalidade opcional)
- O site funciona sem importação; ela só traz o histórico existente para um espaço escolhido.
- Importar todas as abas mensais para o banco, mapeando:
  - nome da aba → competência (abas sem ano = 2023; nas duplicadas vale a aba **sem** número; setembro/2026 não existe);
  - blocos → grupos (tabela 1.1);
  - verde (`theme9`) → **Pago**; vermelho → **Atrasado**; demais (inclusive amarelo) → **Pendente**;
  - cartões → fatura no modo **Total**;
  - anotações soltas (bloco "Anotações"/"Dinheiro para pagar", simulações, colunas O–S) → **anotação do mês** (RF09), sem entrar nos totais;
  - `n//total` → parcela; "Venc NN" no nome do cartão → dia de vencimento;
  - aba de parcelamento a receber → parcelamento de entrada com 11 parcelas.
- Ignorar linhas de total/fórmula; registrar em relatório as linhas não reconhecidas (ex.: valor sem nome).
- Gerar **relatório de conferência**: para cada mês, total importado × total calculado pela planilha.
- Execução única e idempotente (pode rodar de novo sem duplicar). Formato sugerido: comando/console .NET lendo o `.xlsx` com ClosedXML (já usado no Baby Chic).

### RF13 — Unificação de nomes (pós-importação)
- Tela para mesclar descrições equivalentes ("Escola" / "Escola <nome>") e vincular a um mesmo cartão/recorrência.

---

## 4. Requisitos não funcionais

| ID | Requisito |
|---|---|
| RNF01 | Site responsivo (mobile-first): lançar e marcar pago rápido pelo navegador do celular. Sem app. |
| RNF02 | Valores monetários em `numeric(14,2)` / `decimal` — nunca `float`. Moeda BRL, formatação pt-BR. |
| RNF03 | Datas: competência como `ano+mês` (date dia 1); timestamps em UTC, exibição em America/Sao_Paulo. |
| RNF04 | Segredos fora do repositório. Fonte única: **GitHub Environments** (`production`); o deploy grava na VPS o arquivo de ambiente lido pela API em runtime. |
| RNF05 | HTTPS obrigatório (Nginx + certificado). |
| RNF06 | Backup: usar backups do Supabase + export periódico (`pg_dump`) para a VPS. |
| RNF07 | Auditoria: `created_at`, `updated_at` em todas as tabelas; soft delete opcional. |
| RNF08 | Testes unitários no domínio (cálculo de saldo, geração de parcelas, abertura de mês) e testes do importador. |
| RNF09 | Logs estruturados (Serilog) e health check `/health`. |
| RNF10 | LGPD: a planilha tem nomes de terceiros (devedores, titulares de cartão). Como o repositório é público, **nunca versionar o `.xlsx`**, dumps ou exports — ver seção 7. |

---

## 5. Modelo de dados (proposta inicial)

```
auth.users        (Supabase Auth — fora do controle da API)
profiles          id (= auth.users.id), display_name
workspaces        id, name, owner_id
workspace_members workspace_id, user_id, role (owner|editor|viewer)
invitations       id, workspace_id, email, role, token_hash, expires_at, accepted_at, invited_by

months            id, workspace_id, reference_date (YYYY-MM-01), notes, closed_at
groups            id, workspace_id, name, kind (income|expense), sort_order
categories        id, workspace_id, name, group_id?
cards             id, workspace_id, name, holder, due_day, is_third_party, active
people            id, workspace_id, name                 -- devedores / titulares
installment_plans id, workspace_id, kind (income|expense|card), description, total_installments,
                  start_month, default_amount, due_day, card_id?, person_id?
recurrences       id, workspace_id, kind, description, group_id, default_amount, due_day, card_id?, active
entries           id, workspace_id, month_id, kind (income|expense|card_bill|receivable|cash),
                  group_id, category_id?, card_id?, person_id?,
                  recurrence_id?, installment_plan_id?, installment_number?,
                  description, amount, due_day?, status (pending|paid|overdue),
                  paid_at?, notes, source (manual|import), import_ref,
                  created_by, updated_by
card_purchases    id, workspace_id, entry_id (fatura), purchase_date, description, amount,
                  category_id?, installment_plan_id?, installment_number?
```

- Todas as tabelas de dados têm `workspace_id`; o isolamento é feito pela API (filtro por espaço + checagem de papel). `created_by`/`updated_by` mostram quem lançou o quê no espaço compartilhado.
- Fatura (`entries.kind = card_bill`): se houver `card_purchases`, `amount` = soma das compras; senão, valor manual.

- Uma tabela `entries` única simplifica resumo e relatórios; `kind` + `group_id` reproduzem os blocos da planilha.
- `import_ref` (ex.: `"OUTUBRO 2025!J14"`) garante idempotência e rastreabilidade da migração.
- Status `overdue` pode ser calculado em consulta (não persistido) — decidir na implementação.

---

## 6. Arquitetura e deploy

### 6.1 Estrutura do repositório (mono-repo)

```
monetra/
├── src/
│   ├── Monetra.Api/            # Controllers, Extensions (auth, CORS), Middlewares, Services (usuário logado)
│   ├── Monetra.Application/    # Commands/ e Queries/ por entidade (request + handler + validator), Responses/, Services/
│   ├── Monetra.Domain/         # Entities/, Enums/, Exceptions/, Models/ (Result), Contracts/ (interfaces de repositório)
│   ├── Monetra.Infra/          # Context/, Mappings/, Migrations/, Repositories/, UnitOfWork
│   └── Monetra.UnitTests/
├── supabase/                   # Supabase local (Docker): config.toml e seed.sql
├── web/                        # React + TypeScript + Vite + Tailwind + TanStack Query
├── docs/
└── .github/workflows/          # ci.yml (PRs) e deploy.yml (main → VPS)
```

**Arquitetura em camadas** (Api → Application → Domain ← Infra), no mesmo modelo do Baby Chic, com simplificações:

- Controllers recebem o request, enviam via **MediatR** e convertem o `Result` em resposta (`BaseController`: 404, 403 ou 400 conforme `ErrorType`, sempre em ProblemDetails).
- Cada command/query fica numa pasta por entidade, sem subpasta por ação: `Commands/Workspaces/CreateWorkspaceCommand.cs`, `...Handler.cs`, `...Validator.cs`.
- Validação com FluentValidation via `ValidationBehavior` do MediatR.
- Repositórios por entidade (interface no Domain, implementação na Infra, registro automático via Scrutor por sufixo `Repository`) e `IUnitOfWork` para salvar.
- Autorização por espaço em um único serviço (`WorkspaceAccessService`): não membro → 404, papel insuficiente → 403.
- Cada camada expõe um único ponto de registro: `AddApplication()` e `AddInfra(connectionString)`.

| Simplificação em relação ao Baby Chic | Motivo |
|---|---|
| Sem pastas `v1`/`v2` nem subpasta por ação | Menos níveis de pasta; a versão fica só na rota (`api/v1/...`). |
| MediatR **12.5** | Última versão sem licença comercial (a v13+ exige chave de licença). |
| Leituras com projeção do EF (`AsNoTracking`) em vez de Dapper | Menos código por enquanto; Dapper pode entrar num repositório específico se alguma consulta ficar pesada. |
| Sem `NotificationService` | Handlers retornam `Result` direto. |
| `Result` com `ErrorType` | O controller decide 404/403/400 pelo tipo, não pelo texto da mensagem. |

### 6.2 Supabase
- Usado como **PostgreSQL gerenciado**; a API .NET conecta via Npgsql (connection pooler do Supabase) e é dona do schema via **EF Core migrations**.
- Acesso a dados **somente pela API** (front não fala com o Supabase direto) → RLS pode ficar habilitado sem policies públicas, bloqueando a chave `anon`.
- Autenticação: **Supabase Auth** (RF01). O front usa o SDK só para login/cadastro/sessão e envia o `access_token` à API; a API valida o JWT via JWKS do projeto. A *service role key* nunca vai para o front.

### 6.3 Publicação na VPS

O repositório está no **GitHub** (`github.com/murmendonca/monetra`), diferente do Baby Chic (Azure DevOps). Os **passos** de deploy continuam os mesmos de `babychic_api/azure-pipelines.yml` e `babychic-store/azure-pipelines.yml`; muda o orquestrador.

**Passos (independentes da ferramenta):**
1. **Build** (runner hospedado `ubuntu-latest`): `dotnet publish` da API, `dotnet ef migrations bundle` (linux-x64, self-contained), `npm ci && npm run build` do front; publicar como artefatos.
2. **Deploy** (na VPS):
   - obter secrets (`MonetraDb`, `MonetraDbMigrator`);
   - backup da versão anterior em `/var/www/monetra/api_previous`;
   - cópia para `/var/www/monetra/api` e `rsync --delete` do front para `/var/www/monetra/web`;
   - execução do `efbundle` contra o Supabase;
   - `systemctl restart monetra-api` e `systemctl reload nginx`.
3. Configuração única na VPS: unit systemd `monetra-api.service` (Kestrel em porta local, ex. 5100), server block Nginx (SPA + proxy `/api` → Kestrel), certificado TLS e subdomínio.

**Alternativas de CI/CD:**

| Opção | Como funciona | Prós | Contras |
|---|---|---|---|
| A. GitHub Actions + runner self-hosted na VPS *(descartada: repo público)* | Job de build em `ubuntu-latest`; job de deploy com `runs-on: [self-hosted, monetra]`, igual ao `VPS-Production-Pool` | Mesmo modelo do Baby Chic; VPS só faz conexão de saída (nenhuma porta/chave SSH exposta); tudo no GitHub | Instalar e manter o runner na VPS (serviço systemd). **Se o repo for público**, runner self-hosted é arriscado: restringir deploy a `push` na `main` + `environment` com aprovação, ou manter o repo privado |
| **B. GitHub Actions + SSH/rsync** *(recomendada)* | Runner hospedado faz `rsync`/`ssh` para a VPS | Nada instalado na VPS | Chave SSH privada nos secrets do GitHub; porta 22 aberta para IPs do GitHub (faixa ampla); usuário de deploy com `sudo` restrito |
| C. Azure Pipelines lendo o repo do GitHub | Pipeline no Azure DevOps com service connection para o GitHub | Reaproveita `VPS-Production-Pool` e Key Vault sem infra nova | CI fora do GitHub; dependência do Azure DevOps para um projeto pessoal |

**Decisão sugerida (repo público): opção B**, com:
- workflow `ci.yml` (build + testes) em `pull_request` e `push`, **sem acesso a secrets**;
- workflow `deploy.yml` só em `push` na `main` (e `workflow_dispatch`), job com `environment: production` e aprovação manual — secrets de environment não ficam disponíveis para PRs de fork;
- usuário `deploy` dedicado na VPS, chave SSH exclusiva (ed25519), `sudo` liberado só para `systemctl restart monetra-api`/`reload nginx` e para gravar `/etc/monetra/monetra.env`; login por senha desabilitado e `fail2ban` ativo;
- em *Settings → Actions*: exigir aprovação para workflows de colaboradores externos.

**Secrets — decidido: GitHub Environments.**
- **Fonte única dos segredos:** environment `production` no GitHub:
  - deploy: `DEPLOY_SSH_KEY`, `DEPLOY_HOST`, `DEPLOY_USER`;
  - migrations: `MONETRA_DB_MIGRATOR` (usada só pelo `efbundle`);
  - runtime da API: `MONETRA_DB_APP`, `RESEND_API_KEY`, `SUPABASE_URL`.
- Os secrets do GitHub só existem **durante a execução do workflow**. A API roda o tempo todo na VPS (systemd), então precisa dos valores em runtime: a cada deploy, o workflow grava `/etc/monetra/monetra.env` (`chmod 600`, dono root) via SSH e o systemd injeta como variáveis de ambiente (`EnvironmentFile=`). Trocar um segredo = alterar no GitHub e rodar o deploy.
- Os valores nunca aparecem em log (mascarados pelo Actions) nem no repositório.
- Key Vault via OIDC descartado (mais configuração, sem ganho relevante aqui).

---

## 7. Open source

| Item | Definição |
|---|---|
| Licença | MIT (já presente em `LICENSE`). |
| Dados reais | A planilha original, dumps e relatórios de importação **não** entram no repo: `*.xlsx`, `*.dump`, `*.sql` de backup e pasta `data/` no `.gitignore`. O importador recebe o caminho do arquivo por parâmetro. |
| Planilha de exemplo | `samples/planilha-exemplo.xlsx` com o mesmo layout e **dados sintéticos**, usada nos testes do importador e para quem quiser experimentar. |
| Configuração | `appsettings.json` sem segredos; `.env.example` / `appsettings.Development.example.json` com placeholders; segredos via variáveis de ambiente / GitHub Environments. |
| Rodar localmente | Postgres local via Docker Compose ou Supabase CLI (`supabase start`) — ninguém precisa da sua instância Supabase. |
| Documentação | `README` com objetivo, stack, como rodar, como importar; `CONTRIBUTING` curto e templates de issue/PR. |
| Qualidade no CI | Build, testes e lint em todo PR; Dependabot e secret scanning (gratuitos em repo público). |
| Doc de requisitos | Este documento usa exemplos genéricos (`<Pessoa>`, `<Banco>`) no lugar de nomes reais. |

---

## 8. Decisões e pendências

### 8.1 Decididas (2026-11-15)

| # | Tema | Decisão |
|---|---|---|
| Q1 | Autenticação | **Supabase Auth**; API valida o JWT do Supabase (RF01). |
| Q2 | Usuários | Cadastro aberto; dados por **espaço compartilhável**; o dono convida e escolhe **editor** ou **leitor** por convite (RF01.1). |
| Q3 | Cores | **Só verde** (`theme9`) = **Pago**; vermelho = **Atrasado**; demais (inclusive amarelo) = **Pendente**. |
| Q4 | Abas duplicadas | Vale a aba **sem** número (`JUNHO 2026`, `JULHO 2026`). |
| Q5 | Ano / meses | 9 primeiras abas = **2023**; setembro/2026 não existe e não será criado. |
| Q6 | Anotações soltas | Importadas como **anotação do mês**, fora dos totais. |
| Q7 | Cartões | **Os dois modos**: valor total ou compras detalhadas por fatura (RF05). |
| Q10 | Convite | E-mail enviado pela API via **Resend** (template próprio), com link copiável como alternativa. |
| Q9 | CI/CD e segredos | GitHub (repo público, open source), **GitHub Actions + SSH** (opção B), segredos em **GitHub Environments**. |
| — | Plataforma | Somente **site responsivo**; sem app. |

### 8.2 Pendentes

| # | Pergunta | Impacto |
|---|---|---|
| Q8 | Domínio/subdomínio e se será a mesma VPS/Nginx do Baby Chic — **ainda não definido**. | Deploy (Nginx, TLS) e domínio remetente do Resend; não bloqueia o desenvolvimento |

---

## 9. Próximos passos sugeridos
1. Definir Q8 até a etapa de deploy (necessário também para verificar o domínio no Resend).
2. Definir backlog do MVP. Ordem sugerida: domínio + auth/espaços → API de lançamentos → front de lançamento e resumo → cartões detalhados → importador → deploy.
3. Se for importar, rodar o importador num espaço de teste e conferir os totais mês a mês antes de abandonar a planilha.
