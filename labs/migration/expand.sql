-- Run in a disposable database only.
BEGIN;
CREATE SCHEMA enterprise_migration;
CREATE TABLE enterprise_migration.people(id bigint PRIMARY KEY, name text NOT NULL);
INSERT INTO enterprise_migration.people VALUES (1,'Example');
ALTER TABLE enterprise_migration.people ADD COLUMN display_name text;
UPDATE enterprise_migration.people SET display_name=name WHERE display_name IS NULL;
ALTER TABLE enterprise_migration.people ADD CONSTRAINT display_name_present CHECK (display_name IS NOT NULL) NOT VALID;
ALTER TABLE enterprise_migration.people VALIDATE CONSTRAINT display_name_present;
SELECT * FROM enterprise_migration.people;
ROLLBACK;
