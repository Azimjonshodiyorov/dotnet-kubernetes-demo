BEGIN;
-- Run with migration administrator, during a reviewed migration window.
LOCK TABLE enterprise.quota,enterprise.stored_file IN SHARE ROW EXCLUSIVE MODE;
ALTER TABLE enterprise.quota ADD COLUMN IF NOT EXISTS file_limit_bytes bigint NOT NULL DEFAULT 104857600 CHECK(file_limit_bytes BETWEEN 1 AND 1099511627776);
ALTER TABLE enterprise.quota ADD COLUMN IF NOT EXISTS file_used_bytes bigint NOT NULL DEFAULT 0 CHECK(file_used_bytes>=0);
UPDATE enterprise.quota q SET file_used_bytes=coalesce((SELECT sum(octet_length(f.data)) FROM enterprise.stored_file f WHERE f.tenant_id=q.tenant_id),0);
CREATE TABLE IF NOT EXISTS enterprise.document_history (
 tenant_id uuid NOT NULL, document_id uuid NOT NULL, version integer NOT NULL,
 status varchar(20) NOT NULL CHECK(status IN ('draft','submitted','approved','rejected')),
 actor varchar(200) NOT NULL, created_at timestamptz NOT NULL DEFAULT now(),
 PRIMARY KEY(tenant_id,document_id,version),
 FOREIGN KEY(tenant_id,document_id) REFERENCES enterprise.document(tenant_id,id),
 FOREIGN KEY(tenant_id,actor) REFERENCES enterprise.member(tenant_id,subject)
);
ALTER TABLE enterprise.document_history ENABLE ROW LEVEL SECURITY;
ALTER TABLE enterprise.document_history FORCE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS tenant_scope ON enterprise.document_history;
CREATE POLICY tenant_scope ON enterprise.document_history TO enterprise_api
 USING(tenant_id=nullif(current_setting('enterprise.tenant_id',true),'')::uuid)
 WITH CHECK(tenant_id=nullif(current_setting('enterprise.tenant_id',true),'')::uuid);
GRANT SELECT,INSERT ON enterprise.document_history TO enterprise_api;
GRANT DELETE ON enterprise.stored_file TO enterprise_api;
CREATE INDEX IF NOT EXISTS ix_enterprise_document_status ON enterprise.document(tenant_id,status,id);
CREATE INDEX IF NOT EXISTS ix_enterprise_notification_unread ON enterprise.notification(tenant_id,recipient,id) WHERE read_at IS NULL;
-- Capture the current state of existing documents, not invented historical events.
INSERT INTO enterprise.document_history(tenant_id,document_id,version,status,actor)
 SELECT tenant_id,id,version,status,coalesce(decided_by,created_by) FROM enterprise.document ON CONFLICT DO NOTHING;
CREATE OR REPLACE FUNCTION enterprise.record_document_history() RETURNS trigger
LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,enterprise AS $$
BEGIN
 INSERT INTO enterprise.document_history(tenant_id,document_id,version,status,actor)
 VALUES(NEW.tenant_id,NEW.id,NEW.version,NEW.status,coalesce(NEW.decided_by,NEW.created_by));
 RETURN NEW;
END $$;
DROP TRIGGER IF EXISTS document_history ON enterprise.document;
CREATE TRIGGER document_history AFTER INSERT OR UPDATE OF status ON enterprise.document
 FOR EACH ROW EXECUTE FUNCTION enterprise.record_document_history();
COMMIT;
