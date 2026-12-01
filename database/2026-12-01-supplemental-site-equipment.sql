-- Supplemental equipment is owned by SmartGridSuite, never by Parent synchronization.
-- Additive only. No seed data, no edits to existing communication-device types.
CREATE TABLE IF NOT EXISTS supplemental_equipment_types (
    id BIGINT NOT NULL AUTO_INCREMENT,
    display_name VARCHAR(100) COLLATE utf8mb4_unicode_ci NOT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at_utc DATETIME(6) NOT NULL,
    updated_at_utc DATETIME(6) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY ux_supplemental_equipment_type_name (display_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS supplemental_site_equipment (
    id BIGINT NOT NULL AUTO_INCREMENT,
    site_id VARCHAR(50) NOT NULL,
    client_request_id VARCHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    device_type_id BIGINT NOT NULL,
    serial_number VARCHAR(255) NOT NULL,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    version INT NOT NULL DEFAULT 1,
    created_at_utc DATETIME(6) NOT NULL,
    created_by VARCHAR(100) NOT NULL,
    updated_at_utc DATETIME(6) NOT NULL,
    updated_by VARCHAR(100) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY ux_supplemental_site_equipment_request (client_request_id),
    KEY ix_supplemental_site_equipment_site_active (site_id, is_active),
    KEY ix_supplemental_site_equipment_type (device_type_id),
    CONSTRAINT fk_supplemental_equipment_type FOREIGN KEY (device_type_id)
        REFERENCES supplemental_equipment_types(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS supplemental_equipment_history (
    id BIGINT NOT NULL AUTO_INCREMENT,
    device_id BIGINT NOT NULL,
    event_type VARCHAR(20) NOT NULL,
    device_name_snapshot VARCHAR(100) NOT NULL,
    old_serial_number VARCHAR(255) NULL,
    new_serial_number VARCHAR(255) NULL,
    ticket_id BIGINT NULL,
    writeup_id BIGINT NULL,
    changed_at_utc DATETIME(6) NOT NULL,
    changed_by VARCHAR(100) NOT NULL,
    PRIMARY KEY (id),
    KEY ix_supplemental_equipment_history_device (device_id, changed_at_utc),
    CONSTRAINT fk_supplemental_equipment_history_device FOREIGN KEY (device_id)
        REFERENCES supplemental_site_equipment(id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
