-- Read-only schema inventory. No row contents or role passwords are printed.
BEGIN TRANSACTION ISOLATION LEVEL REPEATABLE READ READ ONLY;

SELECT current_database() AS database, current_user AS inspected_by, version();
SELECT extname, extversion FROM pg_extension ORDER BY extname;

SELECT n.nspname AS schema, c.relname AS object, c.relkind AS kind,
       pg_get_userbyid(c.relowner) AS owner, c.relrowsecurity AS rls, c.relforcerowsecurity AS forced
FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname IN ('public','enterprise') AND c.relkind IN ('r','p','v','S','m')
ORDER BY 1,2;

SELECT a.attrelid::regclass AS relation, a.attnum AS position, a.attname AS column_name,
       format_type(a.atttypid,a.atttypmod) AS type, NOT a.attnotnull AS nullable,
       a.attidentity AS identity_kind, pg_get_expr(d.adbin,d.adrelid) AS default_value
FROM pg_attribute a JOIN pg_class c ON c.oid = a.attrelid
JOIN pg_namespace n ON n.oid = c.relnamespace
LEFT JOIN pg_attrdef d ON d.adrelid = c.oid AND d.adnum = a.attnum
WHERE n.nspname IN ('public','enterprise') AND c.relkind IN ('r','p','v','m')
  AND a.attnum > 0 AND NOT a.attisdropped
ORDER BY 1,2;

SELECT conrelid::regclass AS relation, conname, pg_get_constraintdef(oid) AS definition
FROM pg_constraint WHERE connamespace IN ('public'::regnamespace,'enterprise'::regnamespace)
ORDER BY 1,2;
SELECT schemaname, tablename, indexdef FROM pg_indexes
WHERE schemaname IN ('public','enterprise') ORDER BY 1,2,indexname;
SELECT schemaname, viewname, definition FROM pg_views
WHERE schemaname IN ('public','enterprise') ORDER BY 1,2;
SELECT tgrelid::regclass AS relation, pg_get_triggerdef(t.oid) AS trigger
FROM pg_trigger t JOIN pg_class c ON c.oid = t.tgrelid
WHERE NOT t.tgisinternal AND c.relnamespace IN ('public'::regnamespace,'enterprise'::regnamespace)
ORDER BY 1,2;
SELECT pg_get_functiondef(p.oid) FROM pg_proc p
WHERE p.pronamespace IN ('public'::regnamespace,'enterprise'::regnamespace)
  AND p.prokind IN ('f','p') AND NOT EXISTS (
    SELECT 1 FROM pg_depend d WHERE d.classid = 'pg_proc'::regclass
    AND d.objid = p.oid AND d.deptype = 'e')
ORDER BY p.proname;

SELECT tablename, policyname, roles, cmd, qual, with_check
FROM pg_policies WHERE schemaname = 'enterprise' ORDER BY 1,2;
SELECT grantee, table_name, privilege_type, string_agg(column_name, ', ' ORDER BY column_name) AS columns
FROM information_schema.column_privileges
WHERE table_schema = 'enterprise' AND grantee IN ('enterprise_api','enterprise_jobs')
GROUP BY 1,2,3 ORDER BY 1,2,3;
COMMIT;
