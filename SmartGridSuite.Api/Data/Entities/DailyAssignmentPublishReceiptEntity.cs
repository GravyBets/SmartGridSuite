namespace SmartGridSuite.Api.Data.Entities
{
    // A committed publication receipt is written in the same transaction as the route.
    public sealed class DailyAssignmentPublishReceiptEntity
    {
        public string RequestId { get; set; } = "";
        public string RequestIdentity { get; set; } = "";
        public string ResponseJson { get; set; } = "";
        public DateTime CreatedAtUtc { get; set; }
    }
}
