namespace SmartGridSuite.Contracts.SiteDashboard
{
    public sealed class SupplementalEquipmentTypeDto
    {
        public long Id { get; set; }
        public string DisplayName { get; set; } = "";
        public bool IsActive { get; set; }
        public int InstalledCount { get; set; }
        public bool HasBeenUsed { get; set; }
    }

    public sealed class SaveSupplementalEquipmentTypeRequest
    {
        public string DisplayName { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }

    public sealed class SupplementalSiteEquipmentDto
    {
        public long Id { get; set; }
        public long DeviceTypeId { get; set; }
        public string DeviceName { get; set; } = "";
        public string SerialNumber { get; set; } = "";
        public int Version { get; set; }
        public System.DateTime? CreatedAtUtc { get; set; }
    }

    public sealed class AddSupplementalSiteEquipmentRequest
    {
        public System.Guid ClientRequestId { get; set; }
        public long DeviceTypeId { get; set; }
        public string SerialNumber { get; set; } = "";
        public string FoundSerial { get; set; } = "";
        public string UpdatedBy { get; set; } = "";
    }

    public sealed class RemoveSupplementalSiteEquipmentRequest
    {
        public int ExpectedVersion { get; set; }
        public string UpdatedBy { get; set; } = "";
    }
}
