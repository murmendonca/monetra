# Monetra

Controle de despesas mensais: entradas, despesas, cartões, parcelamentos e valores a receber, com espaços compartilháveis entre pessoas (ex.: casal). Projeto open source, feito para estudo.

- **API:** .NET 10 (Controllers, MediatR, EF Core, PostgreSQL)
- **Web:** React + TypeScript + Vite + Tailwind
- **Banco e login:** Supabase (PostgreSQL + Supabase Auth)

Requisitos e decisões: [docs/requisitos.md](docs/requisitos.md). O que já foi feito e o que falta: [docs/progresso.md](docs/progresso.md). Publicação na VPS: [docs/deploy.md](docs/deploy.md).

## O que dá para fazer

- **Início:** como está o mês (entradas, gastos, sobra prevista e quanto já foi pago), se os pagamentos estão em dia, próximos pagamentos (atrasados, próximos 7 dias e até o fim do mês) com previsão do mês seguinte, e análise do período em texto (este mês, 6 meses, 12 meses, ano ou tudo), sem gráficos.
- **Mês a mês:** abrir um mês copiando o anterior, entradas e despesas por grupo e categoria, marcar como pago (um a um ou o grupo todo), desfazer, anotações e fechar/reabrir o mês.
- **Fixos e parcelas:** fixos mensais e parcelamentos (inclusive no cartão) lançados sozinhos nos meses abertos; alterar um fixo vale daqui em diante.
- **Cartões:** fatura pelo total ou detalhada, com dia de fechamento.
- **Espaços compartilhados:** convite por e-mail, papéis dono/editor/leitor; cada lançamento guarda quem criou, alterou e pagou (histórico no menu ⋯).
- **No celular:** instala como app (PWA) e manda aviso diário dos vencimentos por notificação (Web Push).
- **Conta:** criar conta com confirmação por e-mail, entrar, mostrar senha e esqueci minha senha.
- **Importar planilha:** em Configurações › Importar planilha, envia a planilha antiga (.xlsx), confere mês a mês na prévia e importa para o espaço ativo.

## Estrutura

```
src/Monetra.Api           controllers, autenticação e configuração
src/Monetra.Application   commands, queries, handlers (MediatR), validators e responses
src/Monetra.Domain        entidades, regras de negócio e contratos (interfaces dos repositórios)
src/Monetra.Infra         DbContext, mapeamentos, migrations, repositórios, e-mail e push
src/Monetra.Importer      importador da planilha antiga
src/Monetra.UnitTests     testes
web/                      front-end (React), com manifesto e service worker em web/public
supabase/                 configuração e seed do Supabase local
scripts/dev.sh            sobe o ambiente local inteiro
```

## Pré-requisitos

- .NET SDK 10 e `dotnet-ef` (`dotnet tool install --global dotnet-ef`)
- Node.js 20+
- Um projeto Supabase (o plano Free basta)

## Rodar tudo com um comando

Com o Docker aberto:

```bash
./scripts/dev.sh          # site em http://localhost:5173
./scripts/dev.sh --lan    # também pelo celular, na mesma rede Wi-Fi (o script mostra o endereço)
```

O script sobe o Supabase local, aplica as migrations e inicia a API e o site. Crie sua conta no site e confirme pelo e-mail que chega no Mailpit (http://127.0.0.1:54324). `Ctrl+C` para a API e o site; `npx supabase stop` desliga o Supabase (os dados ficam).

## Importar a planilha antiga (opcional)

Pelo site: **Configurações › Importar planilha**. Escolha o arquivo, confira a prévia (meses novos, que já existem e fechados) e importe para o espaço ativo. Por padrão a importação vai só até o mês atual: os meses futuros da planilha ficam para os fixos e parcelas cadastrados no Monetra, sem lançamento em dobro (desmarque para trazer todos). Quem só visualiza o espaço não importa.

Pela linha de comando (gera também o relatório de conferência em Markdown), o importador lê a planilha de gastos mensais (uma aba por mês) e cria os meses e lançamentos num espaço seu:

```bash
dotnet run --project src/Monetra.Importer -- --file "Planilha de gastos mensais.xlsx" --email voce@exemplo.com
```

- A conta precisa ter entrado no site pelo menos uma vez. O espaço padrão é "Planilha" (troque com `--workspace "Casa"`); ele é criado se não existir.
- Regras: só células de valor em verde contam como pagas; abas sem ano são de 2023; abas "(2)", "(3)" são ignoradas; anotações soltas e "outros me devendo" viram anotação do mês; "valor gasto em dinheiro" vai para o grupo Dinheiro; cartões entram como lançamentos do grupo Cartões (sem criar cadastro de cartão).
- Meses que já existem são pulados; `--replace` (no site, "Substituir os meses que já existem") substitui. Meses fechados nunca são substituídos pelo site. `--dry-run` só lê e gera o relatório.
- O relatório de conferência (total importado × total da planilha, mês a mês) fica em `import-reports/`, fora do git.
- Por padrão grava no Supabase local; para outro banco use `--connection` ou a variável `MONETRA_DB`.

## Ambiente local com Docker (recomendado para desenvolver)

O [Supabase CLI](https://supabase.com/docs/guides/local-development) sobe banco, login e um servidor de e-mail de teste em containers. Não precisa de conta na nuvem.

Pré-requisito: Docker rodando.

```bash
npx supabase gen signing-key --algorithm ES256 > supabase/signing_keys.json   # só na primeira vez
npx supabase start
```

- O `supabase/seed.sql` cria as roles `monetra_migrator`/`monetra_app` e o schema `monetra` (senhas fixas, **só para uso local**).
- `supabase/signing_keys.json` é a chave que assina os logins locais; fica fora do git.

Aplique as migrations e rode a API (pelo terminal ou pela IDE). Em Development, o `appsettings.Development.json` já aponta para o banco, o login e o Mailpit locais:

```bash
MONETRA_DB_MIGRATOR='Host=127.0.0.1;Port=54322;Database=postgres;Username=monetra_migrator;Password=monetra_migrator_local;SSL Mode=Disable' \
  dotnet ef database update --project src/Monetra.Infra --startup-project src/Monetra.Infra
dotnet run --project src/Monetra.Api
```

No front, crie `web/.env.local` com:

```
VITE_SUPABASE_URL=http://127.0.0.1:54321
VITE_SUPABASE_PUBLISHABLE_KEY=<Publishable key mostrada pelo "npx supabase status">
```

| Serviço | Endereço |
|---|---|
| Site | http://localhost:5173 |
| API / docs | http://localhost:5100 / http://localhost:5100/scalar |
| Supabase Studio (tabelas, usuários) | http://127.0.0.1:54323 |
| Mailpit (e-mails de confirmação) | http://127.0.0.1:54324 |
| Postgres | `127.0.0.1:54322` |

`npx supabase stop` desliga tudo (os dados ficam). `npx supabase db reset` apaga o banco e roda o seed de novo; depois aplique as migrations outra vez.

## Usando o Supabase na nuvem

### 1. Banco (Supabase)

No **SQL Editor** do seu projeto, crie as roles e o schema (troque as senhas):

```sql
create role monetra_migrator login password '<senha-forte-1>';
create role monetra_app      login password '<senha-forte-2>';
grant monetra_migrator to postgres;

create schema monetra authorization monetra_migrator;
grant usage on schema monetra to monetra_app;

alter default privileges for role monetra_migrator in schema monetra
  grant select, insert, update, delete on tables to monetra_app;
alter default privileges for role monetra_migrator in schema monetra
  grant usage, select on sequences to monetra_app;
```

- `monetra_migrator` é dono das tabelas e só é usado para aplicar migrations.
- `monetra_app` é o usuário da API: lê e grava, mas não altera a estrutura.

Connection strings (botão **Connect → Session pooler**), no formato do Npgsql:

```
Host=<host-do-pooler>;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<senha>;SSL Mode=Require
```

Em **Authentication → URL Configuration**, cadastre `http://localhost:5173` como Site URL e `http://localhost:5173/**` em Redirect URLs.

### 2. Migrations

```bash
export MONETRA_DB_MIGRATOR='Host=...;Username=monetra_migrator.<project-ref>;Password=...;SSL Mode=Require'
dotnet ef database update --project src/Monetra.Infra --startup-project src/Monetra.Infra
```

Nova migration (não precisa de conexão):

```bash
dotnet ef migrations add <Nome> --project src/Monetra.Infra --startup-project src/Monetra.Infra --output-dir Migrations
```

### 3. API

Para apontar a API local para o Supabase da nuvem, use *user secrets* (fora do repositório; eles sobrescrevem os valores locais do `appsettings.Development.json`):

```bash
cd src/Monetra.Api
dotnet user-secrets set "ConnectionStrings:Monetra" "Host=...;Username=monetra_app.<project-ref>;Password=...;SSL Mode=Require"
dotnet user-secrets set "Supabase:Url" "https://<project-ref>.supabase.co"
dotnet run
```

- API em `http://localhost:5100`, documentação interativa em `http://localhost:5100/scalar` (só em Development).
- Health check: `GET /health`.
- Em produção, as mesmas chaves vêm de variáveis de ambiente: `ConnectionStrings__Monetra`, `Supabase__Url`, `Cors__AllowedOrigins__0`.

#### E-mail (convites)

A API escolhe o envio pela configuração da seção `Email`:

| Configuração | Envio |
|---|---|
| `Email__Resend__ApiKey` preenchida | API do [Resend](https://resend.com) (produção). O remetente `Email__From` precisa ser de um domínio verificado no Resend. |
| `Email__Smtp__Host` preenchido | SMTP. O `appsettings.Development.json` usa o Mailpit do Supabase local (`127.0.0.1:54325`); os e-mails aparecem em http://127.0.0.1:54324. |
| nenhum | Só registra no log. O link do convite também volta na resposta da API, para copiar. |

`App__BaseUrl` é a URL do site usada nos links dos e-mails (padrão `http://localhost:5173`).

#### Avisos de vencimento (Web Push)

Todo dia, a partir das 9h (horário de São Paulo), a API avisa quem ativou as notificações sobre contas que vencem ou atrasaram. O site pede a permissão em Configurações; ao sair da conta, os avisos daquele aparelho são desligados.

- Em Development a API gera sozinha um par de chaves VAPID em `src/Monetra.Api/push-keys.local.json` (fora do git). Não precisa configurar nada.
- Em produção, gere um par VAPID e configure `Push__PublicKey`, `Push__PrivateKey` e `Push__Subject` (um `mailto:` ou a URL do site). Sem as chaves, os avisos ficam desligados.
- No iPhone, as notificações só funcionam com o site instalado na tela de início (Compartilhar › Adicionar à Tela de Início), e o site precisa estar em HTTPS.

### 4. Web

```bash
cd web
cp .env.example .env.local   # preencha VITE_SUPABASE_URL e VITE_SUPABASE_PUBLISHABLE_KEY
npm install
npm run dev
```

Abra `http://localhost:5173`. Em desenvolvimento, `/api` é encaminhado para a API local pelo proxy do Vite.

## Testes

```bash
dotnet test src/Monetra.sln
cd web && npm run lint && npm run build   # o build também checa os tipos
```

## Dados pessoais

Nunca versione planilhas, dumps ou exports com dados reais: o `.gitignore` bloqueia `*.xlsx`, `*.csv`, `*.dump`, `.env*` e `data/`. Exemplos e testes usam apenas dados fictícios.

## Licença

[MIT](LICENSE)
