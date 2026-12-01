-- Run on the configured SmartGridDb before enabling AssignmentEmailQueue:Enabled.
-- Additive migration. No changes to existing tickets, assignments or email logs.
CREATE TABLE IF NOT EXISTS daily_assignment_email_outbox (
    id BIGINT NOT NULL AUTO_INCREMENT,
    request_id VARCHAR(36) CHARACTER SET ascii COLLATE ascii_bin NULL,
    work_date DATE NOT NULL,
    target_display VARCHAR(255) NOT NULL,
    title_token VARCHAR(64) NOT NULL,
    payload_json LONGTEXT NOT NULL,
    status VARCHAR(24) NOT NULL,
    created_at_utc DATETIME(6) NOT NULL,
    claimed_at_utc DATETIME(6) NULL,
    completed_at_utc DATETIME(6) NULL,
    email_log_id BIGINT NULL,
    result_message TEXT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY ux_assignment_email_outbox_request (request_id),
    KEY ix_assignment_email_outbox_status_id (status, id),
    KEY ix_assignment_email_outbox_status_claimed (status, claimed_at_utc)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
