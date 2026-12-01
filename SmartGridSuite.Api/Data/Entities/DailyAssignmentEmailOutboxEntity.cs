namespace SmartGridSuite.Api.Data.Entities
{
    public sealed class DailyAssignmentEmailOutboxEntity
    {
        public long Id { get; set; }
        public string? RequestId { get; set; }
        public DateTime WorkDate { get; set; }
        public string TargetDisplay { get; set; } = "";
        public string TitleToken { get; set; } = "";
        public string PayloadJson { get; set; } = "";
        public string Status { get; set; } = "Queued";
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? ClaimedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public long? EmailLogId { get; set; }
        public string? ResultMessage { get; set; }
    }
}
