-- Apply to the SmartGridDb database before testing/deploying the new API.
-- Additive only; does not modify existing assignment or ticket rows.
CREATE TABLE IF NOT EXISTS daily_assignment_publish_receipts (
    request_id VARCHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    request_identity VARCHAR(255) NOT NULL,
    response_json LONGTEXT NOT NULL,
    created_at_utc DATETIME(6) NOT NULL,
    PRIMARY KEY (request_id),
    KEY ix_daily_assignment_publish_receipts_created (created_at_utc)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
