-- For databases that ran the original CHAR(36) receipt schema.
-- Preserve existing request IDs and primary key; change only column storage type.
ALTER TABLE daily_assignment_publish_receipts
    MODIFY COLUMN request_id VARCHAR(36)
        CHARACTER SET ascii COLLATE ascii_bin NOT NULL;
