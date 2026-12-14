BEGIN;
SET LOCAL search_path = pg_catalog;
DO $grants$
DECLARE
    s text;
BEGIN
    IF current_database() <> 'ghaylgeo-db' OR current_user <> 'geo_migrator' THEN
        RAISE EXCEPTION 'Unexpected grant identity or database';
    END IF;
    FOREACH s IN ARRAY ARRAY['audit','billing','catalog','chat','files','framework','geo',
      'hangfire','identity','notifications','organizations','tenant','tickets','webhooks','workflows']
    LOOP
        EXECUTE format('GRANT USAGE ON SCHEMA %I TO geo_app',s);
        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO geo_app',s);
        EXECUTE format('GRANT USAGE ON ALL SEQUENCES IN SCHEMA %I TO geo_app',s);
    END LOOP;
END
$grants$;
GRANT SELECT ON public."__EFMigrationsHistory" TO geo_app;
REVOKE DELETE ON geo."Workspaces" FROM geo_app;
-- Block direct edits to the domain journals. Existing foreign-key cascades are unchanged.
REVOKE UPDATE, DELETE ON organizations."History", workflows."Decisions",
  billing."WalletTransactions", tickets."SlaHistory" FROM geo_app;
-- The retention job deletes expired records but never changes an existing audit record.
REVOKE UPDATE ON audit."AuditRecords" FROM geo_app;
REVOKE INSERT, UPDATE, DELETE ON hangfire.schema FROM geo_app;
\ir verify.sql
COMMIT;
