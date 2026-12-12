-- Explicit synthetic local lab only. Do not apply to production.
BEGIN;
INSERT INTO enterprise.tenant(id,name) VALUES('10000000-0000-0000-0000-000000000001','Enterprise Lab') ON CONFLICT DO NOTHING;
INSERT INTO enterprise.member(tenant_id,subject,display_name,role) VALUES
 ('10000000-0000-0000-0000-000000000001','lab-admin','Lab administrator','admin'),
 ('10000000-0000-0000-0000-000000000001','10000000-0000-0000-0000-000000000002','OIDC lab administrator','admin'),
 ('10000000-0000-0000-0000-000000000001','lab-editor','Lab editor','editor') ON CONFLICT DO NOTHING;
INSERT INTO enterprise.quota(tenant_id) VALUES('10000000-0000-0000-0000-000000000001') ON CONFLICT DO NOTHING;
COMMIT;
