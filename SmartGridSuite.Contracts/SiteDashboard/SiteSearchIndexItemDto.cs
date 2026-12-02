namespace SmartGridSuite.Contracts.SiteDashboard
{
    // Only fields required for the autocomplete list; not a full dashboard.
    public sealed class SiteSearchIndexItemDto
    {
        public string SiteId { get; set; } = "";
        public string SiteType { get; set; } = "";
        public string Address { get; set; } = "";
        public string TowerFormalName { get; set; } = "";
        public int? TowerId { get; set; }
    }
}
