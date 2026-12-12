-- Reference model, NOT an automatic migration for existing API.
BEGIN;
CREATE SCHEMA IF NOT EXISTS demo_ref;
SET LOCAL search_path=demo_ref,public;
CREATE TABLE IF NOT EXISTS region(
 id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 code text NOT NULL UNIQUE,
 name text NOT NULL
);
CREATE TABLE IF NOT EXISTS organization(
 id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 region_id bigint NOT NULL REFERENCES region(id),
 name text NOT NULL,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_organization_region ON organization(region_id);
CREATE TABLE IF NOT EXISTS person(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 full_name text NOT NULL
);
CREATE TABLE IF NOT EXISTS student(
 id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 person_id uuid NOT NULL REFERENCES person(id),
 organization_id bigint NOT NULL REFERENCES organization(id),
 enrolled_at date NOT NULL DEFAULT CURRENT_DATE,
 UNIQUE(person_id,organization_id)
);
CREATE INDEX IF NOT EXISTS ix_student_org ON student(organization_id);
CREATE TABLE IF NOT EXISTS employee(
 id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 person_id uuid NOT NULL REFERENCES person(id),
 organization_id bigint NOT NULL REFERENCES organization(id),
 hired_at date NOT NULL,
 UNIQUE(person_id,organization_id)
);
CREATE INDEX IF NOT EXISTS ix_employee_org ON employee(organization_id);
-- IdP subject: password/refresh token bu modelda saqlanmaydi.
CREATE TABLE IF NOT EXISTS app_user(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 issuer text NOT NULL,
 subject text NOT NULL,
 UNIQUE(issuer,subject)
);
CREATE TABLE IF NOT EXISTS role(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,code text NOT NULL UNIQUE);
CREATE TABLE IF NOT EXISTS permission(id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,code text NOT NULL UNIQUE);
CREATE TABLE IF NOT EXISTS user_role(
 user_id uuid REFERENCES app_user(id),
 role_id bigint REFERENCES role(id),
 PRIMARY KEY(user_id,role_id)
);
CREATE TABLE IF NOT EXISTS role_permission(
 role_id bigint REFERENCES role(id),
 permission_id bigint REFERENCES permission(id),
 PRIMARY KEY(role_id,permission_id)
);
CREATE TABLE IF NOT EXISTS audit_log(
 id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
 actor_id uuid REFERENCES app_user(id),
 organization_id bigint REFERENCES organization(id),
 action text NOT NULL,
 entity_type text NOT NULL,
 entity_id text NOT NULL,
 trace_id text,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_audit_org_date ON audit_log(organization_id,created_at DESC);
CREATE INDEX IF NOT EXISTS ix_audit_actor ON audit_log(actor_id,created_at DESC);
COMMIT;
