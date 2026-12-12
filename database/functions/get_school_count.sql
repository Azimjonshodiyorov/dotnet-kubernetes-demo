CREATE OR REPLACE FUNCTION get_school_count() RETURNS bigint LANGUAGE sql STABLE AS $$ SELECT count(*) FROM schools $$;
