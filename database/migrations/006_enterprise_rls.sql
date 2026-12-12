BEGIN;
-- Apply as a migration administrator. API and worker logins must not own these objects.
DO $$
BEGIN
 IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname='enterprise_api') THEN
   CREATE ROLE enterprise_api NOLOGIN NOSUPERUSER NOBYPASSRLS;
 END IF;
 IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname='enterprise_jobs') THEN
   CREATE ROLE enterprise_jobs NOLOGIN NOSUPERUSER NOBYPASSRLS;
 END IF;
END $$;
REVOKE ALL ON SCHEMA enterprise FROM PUBLIC;
GRANT USAGE ON SCHEMA enterprise TO enterprise_api,enterprise_jobs;
DO $$
DECLARE tbl text; col text;
BEGIN
 FOREACH tbl IN ARRAY ARRAY['tenant','member','organization','quota','document','notification','setting','audit','integration_event','job','stored_file']
 LOOP
  col := CASE WHEN tbl='tenant' THEN 'id' ELSE 'tenant_id' END;
  EXECUTE format('ALTER TABLE enterprise.%I ENABLE ROW LEVEL SECURITY',tbl);
  EXECUTE format('ALTER TABLE enterprise.%I FORCE ROW LEVEL SECURITY',tbl);
  EXECUTE format('DROP POLICY IF EXISTS tenant_scope ON enterprise.%I',tbl);
  EXECUTE format('CREATE POLICY tenant_scope ON enterprise.%I TO enterprise_api USING (%I = nullif(current_setting(''enterprise.tenant_id'',true),'''')::uuid) WITH CHECK (%I = nullif(current_setting(''enterprise.tenant_id'',true),'''')::uuid)',tbl,col,col);
 END LOOP;
END $$;
GRANT SELECT ON ALL TABLES IN SCHEMA enterprise TO enterprise_api;
GRANT INSERT,UPDATE ON enterprise.member,enterprise.organization,enterprise.quota,enterprise.document,enterprise.notification,enterprise.setting,enterprise.integration_event,enterprise.job,enterprise.stored_file TO enterprise_api;
GRANT INSERT ON enterprise.audit TO enterprise_api;
GRANT USAGE ON ALL SEQUENCES IN SCHEMA enterprise TO enterprise_api;
DROP POLICY IF EXISTS worker_read ON enterprise.document;
CREATE POLICY worker_read ON enterprise.document FOR SELECT TO enterprise_jobs USING (true);
DROP POLICY IF EXISTS worker_read ON enterprise.organization;
CREATE POLICY worker_read ON enterprise.organization FOR SELECT TO enterprise_jobs USING (true);
DROP POLICY IF EXISTS worker_jobs ON enterprise.job;
CREATE POLICY worker_jobs ON enterprise.job TO enterprise_jobs USING (true) WITH CHECK (true);
GRANT SELECT ON enterprise.document,enterprise.organization,enterprise.job TO enterprise_jobs;
GRANT UPDATE(status,completed_at,result) ON enterprise.job TO enterprise_jobs;
COMMIT;
