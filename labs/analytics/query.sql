CREATE TEMP TABLE events AS
SELECT i AS event_id, (i % 10) AS region, (i % 1000) AS school
FROM range(100000) t(i);
SELECT region, count(*) AS events, count(DISTINCT school) AS schools
FROM events GROUP BY region ORDER BY region;
