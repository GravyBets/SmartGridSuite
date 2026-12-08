namespace SmartGridSuite.Client.Views.Dispatcher.Panes.SiteDashboard
{
    public sealed class SiteDashboardHistoryRowViewModel
    {
        public SiteDashboardHistoryRowViewModel(
            string dateText,
            string tech1Text,
            string tech2Text,
            string issueText,
            string narrativeText)
        {
            DateText = dateText;
            HistoryDate = DateTime.TryParseExact(dateText, "MM-dd-yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var date) ? date : null;
            Tech1Text = tech1Text;
            Tech2Text = tech2Text;
            IssueText = issueText;
            NarrativeText = narrativeText;
        }

        public string DateText { get; }

        // Sort by the chronological value, not the month-first display text.
        public DateTime? HistoryDate { get; init; }

        public string Tech1Text { get; }

        public string Tech2Text { get; }

        public string IssueText { get; }

        public string NarrativeText { get; }

        public long? SiteHistoryId { get; init; }

        public long? SubmissionId { get; init; }

        public string SourceType { get; init; } = "";

        public string EditedBy { get; init; } = "";

        public DateTime? EditedAt { get; init; }

        public bool CanEditWriteUp =>
            SubmissionId.HasValue &&
            SubmissionId.Value > 0 &&
            SourceType.Equals("SmartGridSuite", StringComparison.OrdinalIgnoreCase);

        public string EditedText =>
            EditedAt.HasValue && !string.IsNullOrWhiteSpace(EditedBy)
                ? $"Edited by {EditedBy} on {EditedAt.Value:MM/dd/yyyy HH:mm}"
                : "";
    }
}