CREATE OR REPLACE VIEW schools_by_region AS SELECT region,count(*) AS school_count FROM schools GROUP BY region;
