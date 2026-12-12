BEGIN;
CREATE SCHEMA IF NOT EXISTS enterprise;
CREATE TABLE IF NOT EXISTS enterprise.tenant (
 id uuid PRIMARY KEY, name varchar(200) NOT NULL, active boolean NOT NULL DEFAULT true
);
CREATE TABLE IF NOT EXISTS enterprise.member (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id),
 subject varchar(200) NOT NULL, display_name varchar(200) NOT NULL,
 role varchar(20) NOT NULL CHECK(role IN ('admin','editor','viewer')),
 active boolean NOT NULL DEFAULT true, PRIMARY KEY(tenant_id,subject)
);
CREATE TABLE IF NOT EXISTS enterprise.organization (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 name varchar(200) NOT NULL, PRIMARY KEY(tenant_id,id), UNIQUE(tenant_id,name)
);
CREATE TABLE IF NOT EXISTS enterprise.quota (
 tenant_id uuid PRIMARY KEY REFERENCES enterprise.tenant(id),
 document_limit integer NOT NULL DEFAULT 10000 CHECK(document_limit BETWEEN 1 AND 1000000),
 document_count integer NOT NULL DEFAULT 0 CHECK(document_count >= 0)
);
CREATE TABLE IF NOT EXISTS enterprise.document (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 title varchar(200) NOT NULL, created_by varchar(200) NOT NULL,
 status varchar(20) NOT NULL DEFAULT 'draft' CHECK(status IN ('draft','submitted','approved','rejected')),
 version integer NOT NULL DEFAULT 1 CHECK(version>0), decided_by varchar(200),
 created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(tenant_id,id),
 FOREIGN KEY(tenant_id,created_by) REFERENCES enterprise.member(tenant_id,subject),
 FOREIGN KEY(tenant_id,decided_by) REFERENCES enterprise.member(tenant_id,subject)
);
CREATE TABLE IF NOT EXISTS enterprise.notification (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 recipient varchar(200) NOT NULL, message varchar(1000) NOT NULL,
 created_at timestamptz NOT NULL DEFAULT now(), read_at timestamptz,
 PRIMARY KEY(tenant_id,id), FOREIGN KEY(tenant_id,recipient) REFERENCES enterprise.member(tenant_id,subject)
);
CREATE INDEX IF NOT EXISTS ix_enterprise_notification_recipient ON enterprise.notification(tenant_id,recipient,id);
CREATE TABLE IF NOT EXISTS enterprise.setting (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), key varchar(100) NOT NULL, value varchar(100) NOT NULL,
 PRIMARY KEY(tenant_id,key),
 CHECK ((key='locale' AND value IN ('uz','ru','en')) OR (key='reports.enabled' AND value IN ('true','false')))
);
CREATE TABLE IF NOT EXISTS enterprise.audit (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id bigint GENERATED ALWAYS AS IDENTITY,
 actor varchar(200) NOT NULL, action varchar(100) NOT NULL, created_at timestamptz NOT NULL DEFAULT now(),
 PRIMARY KEY(tenant_id,id)
);
CREATE TABLE IF NOT EXISTS enterprise.integration_event (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 event_key varchar(128) NOT NULL, payload jsonb NOT NULL CHECK(jsonb_typeof(payload)='object'),
 created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(tenant_id,id), UNIQUE(tenant_id,event_key)
);
CREATE TABLE IF NOT EXISTS enterprise.job (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 kind varchar(50) NOT NULL CHECK(kind='summary'), status varchar(20) NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','completed')),
 created_at timestamptz NOT NULL DEFAULT now(), completed_at timestamptz, result jsonb, PRIMARY KEY(tenant_id,id)
);
CREATE INDEX IF NOT EXISTS ix_enterprise_job_pending ON enterprise.job(created_at,tenant_id,id) WHERE status='pending';
CREATE TABLE IF NOT EXISTS enterprise.stored_file (
 tenant_id uuid NOT NULL REFERENCES enterprise.tenant(id), id uuid NOT NULL,
 name varchar(200) NOT NULL, data bytea NOT NULL CHECK(octet_length(data) BETWEEN 1 AND 1048576),
 created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(tenant_id,id)
);
COMMIT;
