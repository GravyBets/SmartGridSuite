namespace SmartGridSuite.Api.Data.Entities
{
    public sealed class SupplementalEquipmentTypeEntity
    {
        public long Id { get; set; }
        public string DisplayName { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class SupplementalSiteEquipmentEntity
    {
        public long Id { get; set; }
        public string SiteId { get; set; } = "";
        public string ClientRequestId { get; set; } = "";
        public long DeviceTypeId { get; set; }
        public SupplementalEquipmentTypeEntity DeviceType { get; set; } = null!;
        public string SerialNumber { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public int Version { get; set; } = 1;
        public DateTime CreatedAtUtc { get; set; }
        public string CreatedBy { get; set; } = "";
        public DateTime UpdatedAtUtc { get; set; }
        public string UpdatedBy { get; set; } = "";
    }

    public sealed class SupplementalEquipmentHistoryEntity
    {
        public long Id { get; set; }
        public long DeviceId { get; set; }
        public SupplementalSiteEquipmentEntity Device { get; set; } = null!;
        public string EventType { get; set; } = "";
        public string DeviceNameSnapshot { get; set; } = "";
        public string? OldSerialNumber { get; set; }
        public string? NewSerialNumber { get; set; }
        public long? TicketId { get; set; }
        public long? WriteUpId { get; set; }
        public DateTime ChangedAtUtc { get; set; }
        public string ChangedBy { get; set; } = "";
    }
}
