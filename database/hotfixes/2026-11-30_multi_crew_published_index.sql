-- SmartGridSuite 3.6.2.5 - Multi-crew automatic rollover index hotfix
-- INCIDENT: 2026-11-30 06:45, HTTP 500 on GET /api/daily-assignments/board
-- DB error: duplicate entry '2026-11-30-1-1928' for
-- 'ux_daily_published_date_version_ticket'.
--
-- Current unique key (assignment_date, published_version, ticket_id)
-- incorrectly prohibits the SAME ticket from being published to two crews
-- in the SAME snapshot. A publication row represents an assignment lifecycle.
-- Unique identity should be (assignment_date, published_version,
-- source_assignment_id). A nonunique ticket lookup index is retained.
--
-- IMPORTANT: MySQL DDL IMPLICITLY COMMITS. Do NOT run this on production
-- without confirming active schema, backing up, and staging/testing first.
-- The ALTER is commented out until approved. Do not delete or alter rows.
USE smartgrid_test;

-- 1. Read-only schema verification
SHOW INDEX
  FROM daily_ticket_assignment_published
  WHERE Key_name IN (
    'ux_daily_published_date_version_ticket',
    'ux_daily_published_date_version_source',
    'ix_daily_published_date_version_ticket'
  );

-- 2. Read-only: a newly unique source key cannot be created if this returns rows.
--    Multiple NULL source IDs are permitted by MySQL unique indexes;
--    investigate such rows separately if present.
SELECT
    assignment_date,
    published_version,
    source_assignment_id,
    COUNT(*) AS duplicates
FROM daily_ticket_assignment_published
WHERE source_assignment_id IS NOT NULL
GROUP BY assignment_date, published_version, source_assignment_id
HAVING COUNT(*) > 1;

-- 3. Read-only: inspect the affected ticket's historical published snapshots.
SELECT
    id, assignment_date, published_version, ticket_id,
    source_assignment_id, target_type, truck_id, technician_id,
    crew_id
FROM daily_ticket_assignment_published
WHERE ticket_id = 1928
ORDER BY assignment_date DESC, published_version DESC, id DESC
LIMIT 100;

-- 4. Read-only: inspect all current/previous lifecycle assignments for ticket.
SELECT
    id, assignment_date, ticket_id, target_type, truck_id,
    technician_id, assignment_status, is_published
FROM daily_ticket_assignments
WHERE ticket_id = 1928
ORDER BY assignment_date DESC, id DESC
LIMIT 100;

-- 5. DEPLOYMENT SQL - execute separately ONLY after preflight and backup:
--
-- ALTER TABLE smartgrid_test.daily_ticket_assignment_published
--   DROP INDEX ux_daily_published_date_version_ticket,
--   ADD INDEX ix_daily_published_date_version_ticket
--       (assignment_date, published_version, ticket_id),
--   ADD UNIQUE INDEX ux_daily_published_date_version_source
--       (assignment_date, published_version, source_assignment_id);
--
-- 6. Confirm both new indexes with SHOW INDEX (step 1).
-- 7. Retry Daily Assignments for TODAY; rollover should re-attempt.
-- 8. Verify ticket 1928 appears in the correct current-day crews.
-- 9. Verify no previous write-ups or historical participants were modified.
--
-- This schema migration is not automatically applied by pulling GitHub
-- source, deploying the WPF client, or restarting the API.
