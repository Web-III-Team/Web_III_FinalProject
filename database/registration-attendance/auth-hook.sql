-- Supabase Auth infrastructure only; business tables remain owned by EF Core.
create schema if not exists club_events_auth;
revoke all on schema club_events_auth from public, anon, authenticated;
grant usage on schema club_events_auth to supabase_auth_admin;

create or replace function club_events_auth.custom_access_token_hook(event jsonb)
returns jsonb
language plpgsql
stable
security invoker
set search_path = ''
as $$
declare
  claims jsonb := event->'claims';
  trusted_role text := event->'claims'->'app_metadata'->>'user_role';
begin
  -- Never use user_metadata or preserve an untrusted top-level role.
  claims := claims - 'user_role';
  if trusted_role in ('student', 'organizer', 'staff') then
    claims := jsonb_set(claims, '{user_role}', to_jsonb(trusted_role));
  end if;
  return jsonb_set(event, '{claims}', claims);
end;
$$;
revoke all on function club_events_auth.custom_access_token_hook(jsonb) from public, anon, authenticated;
grant execute on function club_events_auth.custom_access_token_hook(jsonb) to supabase_auth_admin;

