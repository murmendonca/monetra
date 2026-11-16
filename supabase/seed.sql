-- =====================================================================
-- SOMENTE AMBIENTE LOCAL (supabase start / supabase db reset).
-- O seed não é enviado ao projeto na nuvem. Em produção as roles são
-- criadas manualmente com senhas fortes (veja o README).
-- =====================================================================

do $$
begin
  if not exists (select 1 from pg_roles where rolname = 'monetra_migrator') then
    create role monetra_migrator login password 'monetra_migrator_local';
  end if;
  if not exists (select 1 from pg_roles where rolname = 'monetra_app') then
    create role monetra_app login password 'monetra_app_local';
  end if;
end $$;

grant monetra_migrator to postgres;

create schema if not exists monetra authorization monetra_migrator;
grant usage on schema monetra to monetra_app;

alter default privileges for role monetra_migrator in schema monetra
  grant select, insert, update, delete on tables to monetra_app;
alter default privileges for role monetra_migrator in schema monetra
  grant usage, select on sequences to monetra_app;
